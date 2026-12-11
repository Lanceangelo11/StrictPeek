using Microsoft.Maui.Controls;
using StrictPeek.Models;
using StrictPeek.Services;
using Supabase.Realtime.PostgresChanges;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Supabase.Realtime.PostgresChanges.PostgresChangesOptions;
#if ANDROID
using Android.App;
using Android.Content;
#endif

namespace StrictPeek;

public partial class LiveClassPage : ContentPage
{
    public string SessionCode { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;

    public ObservableCollection<LiveStudentUI> Students { get; } = new();
    private Guid _currentRoomId;
    private IDispatcherTimer? _timer;
    private EventHandler? _timerTickHandler;
    private IDispatcherTimer? _alertTimer;
    private EventHandler? _alertTimerTickHandler;
    private Supabase.Realtime.RealtimeChannel? _realtimeChannel;
    private Task _realtimeCleanupTask = Task.CompletedTask;
    private int _secondsElapsed;
    private int _studentDrainScheduled;
    private volatile bool _isPageVisible;
#if ANDROID
    private static int _notificationId;
    private static readonly SemaphoreSlim NotificationPermissionLock = new(1, 1);
#endif
    private readonly Dictionary<string, (IDispatcherTimer Timer, EventHandler TickHandler)> _timeoutTimers = new();
    private readonly object _pendingUpdatesLock = new();
    private readonly Queue<Guid> _pendingStudentUpdateIds = new();
    private readonly Dictionary<Guid, StrictPeek.Models.Student> _pendingStudentUpdates = new();

    public LiveClassPage()
    {
        InitializeComponent();
        StudentsCollection.ItemsSource = Students;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _isPageVisible = true;

        HeaderSubjectLabel.Text = $"{Subject} - {Section}";
        HeaderCodeLabel.Text = $"Code {SessionCode}";

        StartTimer();

        try
        {
            var roomService = new RoomService();
            var room = await roomService.GetRoomByCodeAsync(SessionCode);
            if (room is null)
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                    DisplayAlertAsync("Room unavailable", "Room not found in the database.", "OK"));
                return;
            }

            _currentRoomId = room.Id;
            await LoadStudentsAsync();
            await SubscribeToRealtimeAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error opening live class: {ex}");
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Connection error", "Could not load the live class. Check your connection and try again.", "OK"));
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timer?.Stop();
        if (_timer is not null && _timerTickHandler is not null)
        {
            _timer.Tick -= _timerTickHandler;
        }
        _timer = null;
        _timerTickHandler = null;

        _alertTimer?.Stop();
        if (_alertTimer is not null && _alertTimerTickHandler is not null)
        {
            _alertTimer.Tick -= _alertTimerTickHandler;
        }
        _alertTimer = null;
        _alertTimerTickHandler = null;

        _isPageVisible = false;
        lock (_pendingUpdatesLock)
        {
            _pendingStudentUpdates.Clear();
            _pendingStudentUpdateIds.Clear();
        }

        foreach (var timeout in _timeoutTimers.Values)
        {
            timeout.Timer.Stop();
            timeout.Timer.Tick -= timeout.TickHandler;
        }
        _timeoutTimers.Clear();

        var channel = _realtimeChannel;
        _realtimeChannel = null;
        if (channel is not null)
        {
            _realtimeCleanupTask = Task.Run(() => UnsubscribeRealtime(channel));
        }
    }

    private void UnsubscribeRealtime(Supabase.Realtime.RealtimeChannel channel)
    {
        try
        {
            channel.Unsubscribe();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error unsubscribing from live-class realtime channel: {ex}");
        }

        try
        {
            SupabaseService.Instance.Client.Realtime.Remove(channel);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error removing live-class realtime channel: {ex}");
        }
    }

    private void StartTimer()
    {
        if (_timer is not null) return;

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timerTickHandler = (_, _) =>
        {
            _secondsElapsed++;
            TimerLabel.Text = TimeSpan.FromSeconds(_secondsElapsed).ToString(@"hh\:mm\:ss");
        };
        _timer.Tick += _timerTickHandler;
        _timer.Start();
    }

    private async Task LoadStudentsAsync()
    {
        var studentService = new StudentService();
        var dbStudents = await studentService.GetStudentsInRoomAsync(_currentRoomId);

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            Students.Clear();
            foreach (var s in dbStudents) Students.Add(MapToUI(s));
            UpdateCounters();
        });
    }

    private async Task SubscribeToRealtimeAsync()
    {
        await _realtimeCleanupTask;
        if (!_isPageVisible)
        {
            return;
        }

        var client = SupabaseService.Instance.Client;
        var channel = client.Realtime.Channel("live-class");
        _realtimeChannel = channel;

        channel.OnPostgresChange(
            (_, change) =>
            {
                var student = change.Model<StrictPeek.Models.Student>();
                if (student is null || student.RoomId != _currentRoomId || !_isPageVisible)
                {
                    return;
                }

                lock (_pendingUpdatesLock)
                {
                    if (!_isPageVisible)
                    {
                        return;
                    }

                    if (!_pendingStudentUpdates.ContainsKey(student.Id))
                    {
                        _pendingStudentUpdateIds.Enqueue(student.Id);
                    }

                    _pendingStudentUpdates[student.Id] = student;
                }

                ScheduleStudentUpdateDrain();
            },
            ListenType.Updates,
            new PostgresChangesFilter { Table = "students" }
        );

        await channel.Subscribe();
        if (!_isPageVisible)
        {
            _realtimeCleanupTask = Task.Run(() => UnsubscribeRealtime(channel));
            await _realtimeCleanupTask;
        }
    }

    private void ScheduleStudentUpdateDrain()
    {
        if (Interlocked.CompareExchange(ref _studentDrainScheduled, 1, 0) == 0)
        {
            MainThread.BeginInvokeOnMainThread(DrainStudentUpdates);
        }
    }

    private void DrainStudentUpdates()
    {
        const int maxBatchSize = 50;
        var processed = 0;

        try
        {
            if (!_isPageVisible)
            {
                lock (_pendingUpdatesLock)
                {
                    _pendingStudentUpdates.Clear();
                    _pendingStudentUpdateIds.Clear();
                }

                return;
            }

            while (processed < maxBatchSize)
            {
                StrictPeek.Models.Student? student = null;
                lock (_pendingUpdatesLock)
                {
                    while (_pendingStudentUpdateIds.Count > 0 && student is null)
                    {
                        var studentId = _pendingStudentUpdateIds.Dequeue();
                        if (_pendingStudentUpdates.Remove(studentId, out var latestUpdate))
                        {
                            student = latestUpdate;
                        }
                    }
                }

                if (student is null)
                {
                    break;
                }

                ApplyStudentUpdate(student);
                processed++;
            }

            if (processed > 0)
            {
                UpdateCounters();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error applying realtime student updates: {ex}");
        }
        finally
        {
            Interlocked.Exchange(ref _studentDrainScheduled, 0);
            bool hasPendingUpdates;
            lock (_pendingUpdatesLock)
            {
                hasPendingUpdates = _pendingStudentUpdateIds.Count > 0;
            }

            if (hasPendingUpdates && _isPageVisible)
            {
                Dispatcher.StartTimer(TimeSpan.FromMilliseconds(16), () =>
                {
                    ScheduleStudentUpdateDrain();
                    return false;
                });
            }
        }
    }

    private void ApplyStudentUpdate(StrictPeek.Models.Student student)
    {
        var studentId = student.Id.ToString();
        var existing = Students.FirstOrDefault(x => x.StudentId == studentId);
        var wasAlreadyOffTask = existing?.Status == "Off-task";
        if (existing is not null)
        {
            Students.Remove(existing);
        }

        Students.Add(MapToUI(student));

        if (student.Status == "off-task")
        {
            if (!wasAlreadyOffTask)
            {
                ShowAlert(student.Name);
            }

            StartOffTaskTimeout(studentId);
        }
        else
        {
            CancelOffTaskTimeout(studentId);
        }
    }

    private void StartOffTaskTimeout(string studentId)
    {
        if (_timeoutTimers.ContainsKey(studentId))
        {
            return;
        }

        var timer = Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(3);
        EventHandler tickHandler = (_, _) => _ = HandleOffTaskTimeoutAsync(studentId, timer);
        timer.Tick += tickHandler;
        _timeoutTimers[studentId] = (timer, tickHandler);
        timer.Start();
    }

    private void CancelOffTaskTimeout(string studentId)
    {
        if (_timeoutTimers.Remove(studentId, out var timeout))
        {
            timeout.Timer.Stop();
            timeout.Timer.Tick -= timeout.TickHandler;
        }
    }

    private async Task HandleOffTaskTimeoutAsync(string studentId, IDispatcherTimer timer)
    {
        timer.Stop();
        if (!_timeoutTimers.TryGetValue(studentId, out var activeTimeout) || !ReferenceEquals(activeTimeout.Timer, timer))
        {
            return;
        }

        timer.Tick -= activeTimeout.TickHandler;
        _timeoutTimers.Remove(studentId);

        if (Guid.TryParse(studentId, out var studentGuid))
        {
            try
            {
                var studentService = new StudentService();
                await studentService.UpdateStudentStatusAsync(studentGuid, "left", false);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error marking student '{studentId}' as left after timeout: {ex}");
            }
        }
        else
        {
            System.Diagnostics.Debug.WriteLine($"Cannot mark student '{studentId}' as left because the ID is not a valid GUID.");
        }

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (!_isPageVisible)
            {
                return;
            }

            var student = Students.FirstOrDefault(x => x.StudentId == studentId);
            if (student is null || student.Status != "Off-task")
            {
                return;
            }

            Students.Remove(student);
            student.Status = "Offline";
            student.StatusColor = Colors.Gray;
            student.BadgeColor = Color.FromArgb("#F3F4F6");
            student.BadgeTextColor = Color.FromArgb("#4B5563");
            student.StatusDetails = "Disconnected";
            Students.Add(student);
            UpdateCounters();
        });
    }

    private LiveStudentUI MapToUI(StrictPeek.Models.Student s)
    {
        var ui = new LiveStudentUI { StudentId = s.Id.ToString(), Name = s.Name };

        if (s.Status == "left")
        {
            ui.Status = "Offline"; ui.StatusColor = Colors.Gray;
            ui.BadgeColor = Color.FromArgb("#F3F4F6"); ui.BadgeTextColor = Color.FromArgb("#4B5563");
            ui.StatusDetails = "Disconnected";
        }
        else if (!s.IsOnline || s.Status == "off-task")
        {
            ui.Status = "Off-task"; ui.StatusColor = Colors.OrangeRed;
            ui.BadgeColor = Color.FromArgb("#FFEDD5"); ui.BadgeTextColor = Color.FromArgb("#C2410C");
            ui.StatusDetails = "Left the app";
        }
        else
        {
            ui.Status = "Focused"; ui.StatusColor = Colors.DodgerBlue;
            ui.BadgeColor = Color.FromArgb("#E0F2FE"); ui.BadgeTextColor = Color.FromArgb("#0284C7");
            ui.StatusDetails = "In class";
        }
        return ui;
    }

    private void UpdateCounters()
    {
        FocusedCountLabel.Text = Students.Count(x => x.Status == "Focused").ToString();
        OffTaskCountLabel.Text = Students.Count(x => x.Status == "Off-task").ToString();
        OfflineCountLabel.Text = Students.Count(x => x.Status == "Offline").ToString();
        FilterAllLabel.Text = $"All {Students.Count}";
    }

    private void ShowAlert(string studentName)
    {
        AlertBanner.IsVisible = true;
        AlertTitleLabel.Text = $"{studentName} left the app";
        AlertDescLabel.Text = "Just now";

        _alertTimer?.Stop();
        if (_alertTimer is not null && _alertTimerTickHandler is not null)
        {
            _alertTimer.Tick -= _alertTimerTickHandler;
        }

        _alertTimer = Dispatcher.CreateTimer();
        _alertTimer.Interval = TimeSpan.FromSeconds(5);
        _alertTimerTickHandler = (_, _) =>
        {
            _alertTimer?.Stop();
            if (_alertTimer is not null && _alertTimerTickHandler is not null)
            {
                _alertTimer.Tick -= _alertTimerTickHandler;
            }
            _alertTimer = null;
            _alertTimerTickHandler = null;

            if (_isPageVisible)
            {
                AlertBanner.IsVisible = false;
            }
        };
        _alertTimer.Tick += _alertTimerTickHandler;
        _alertTimer.Start();

        _ = SendAndroidNotification("StrictPeek Alert", $"{studentName} has left the app!");
    }

    private async Task SendAndroidNotification(string title, string message)
    {
#if ANDROID
        try
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                await NotificationPermissionLock.WaitAsync();
                PermissionStatus permission;
                try
                {
                    permission = await MainThread.InvokeOnMainThreadAsync(
                        () => Permissions.CheckStatusAsync<Permissions.PostNotifications>());
                    if (permission != PermissionStatus.Granted)
                    {
                        permission = await MainThread.InvokeOnMainThreadAsync(
                            () => Permissions.RequestAsync<Permissions.PostNotifications>());
                    }
                }
                finally
                {
                    NotificationPermissionLock.Release();
                }

                if (permission != PermissionStatus.Granted)
                {
                    System.Diagnostics.Debug.WriteLine("Notification permission was not granted.");
                    return;
                }
            }

            await Task.Run(() =>
            {
                try
                {
                    var context = Android.App.Application.Context;
                    var manager = context.GetSystemService(Context.NotificationService) as NotificationManager;
                    if (manager is null)
                    {
                        System.Diagnostics.Debug.WriteLine("Android notification service is unavailable.");
                        return;
                    }

                    Notification.Builder builder;
                    if (OperatingSystem.IsAndroidVersionAtLeast(26))
                    {
                        manager.CreateNotificationChannel(new NotificationChannel(
                            "strictpeek_channel",
                            "StrictPeek Alerts",
                            NotificationImportance.High));
                        builder = new Notification.Builder(context, "strictpeek_channel");
                    }
                    else
                    {
                        builder = new Notification.Builder(context);
                    }

                    builder.SetContentTitle(title)
                        .SetContentText(message)
                        .SetSmallIcon(Android.Resource.Drawable.IcDialogInfo);
                    manager.Notify(Interlocked.Increment(ref _notificationId), builder.Build());
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Unable to create or post Android notification: {ex}");
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Unable to request notification permission: {ex}");
        }
#else
        await Task.CompletedTask;
#endif
    }

    private async void OnEndClassClicked(object? sender, EventArgs e)
    {
        try
        {
            bool answer = await MainThread.InvokeOnMainThreadAsync(
                () => DisplayAlertAsync("End Class", "Are you sure?", "Yes", "No"));
            if (!answer)
            {
                return;
            }

            await new RoomService().UpdateRoomStatusAsync(_currentRoomId, "ended");
            await MainThread.InvokeOnMainThreadAsync(() => Navigation.PopToRootAsync());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not end class: {ex}");
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Error", "Could not end the class. Please try again.", "OK"));
        }
    }
}

public class LiveStudentUI
{
    public string StudentId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string StatusDetails { get; set; } = string.Empty;
    public Color StatusColor { get; set; } = Colors.Transparent;
    public Color BadgeColor { get; set; } = Colors.Transparent;
    public Color BadgeTextColor { get; set; } = Colors.Transparent;
}