using Microsoft.Maui.Controls;
using StrictPeek.Models;
using StrictPeek.Services;
using Supabase.Realtime.PostgresChanges;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using static Supabase.Realtime.PostgresChanges.PostgresChangesOptions;

namespace StrictPeek;

public partial class LiveClassPage : ContentPage
{
    public string SessionCode { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;

    public ObservableCollection<LiveStudentUI> Students { get; } = new();
    private Guid _currentRoomId;
    private IDispatcherTimer? _timer;
    private Supabase.Realtime.RealtimeChannel? _realtimeChannel;
    private int _secondsElapsed = 0;

    public LiveClassPage()
    {
        InitializeComponent();
        StudentsCollection.ItemsSource = Students;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        HeaderSubjectLabel.Text = $"{Subject} - {Section}";
        HeaderCodeLabel.Text = $"Code {SessionCode}";

        StartTimer();

        try
        {
            var roomService = new RoomService();
            var room = await roomService.GetRoomByCodeAsync(SessionCode);
            if (room is null)
            {
                await DisplayAlertAsync("Room unavailable", "Room not found in the database.", "OK");
                return;
            }

            _currentRoomId = room.Id;
            await LoadStudentsAsync();
            await SubscribeToRealtimeAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error opening live class: {ex}");
            await DisplayAlertAsync("Connection error", "Could not load the live class. Check your connection and try again.", "OK");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timer?.Stop();
        _timer = null;

        if (_realtimeChannel is not null)
        {
            SupabaseService.Instance.Client.Realtime.Remove(_realtimeChannel);
            _realtimeChannel = null;
        }
    }

    private void StartTimer()
    {
        if (_timer is not null)
            return;

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += (s, e) =>
        {
            _secondsElapsed++;
            TimerLabel.Text = TimeSpan.FromSeconds(_secondsElapsed).ToString(@"hh\:mm\:ss");
        };
        _timer.Start();
    }

    private async Task LoadStudentsAsync()
    {
        var studentService = new StudentService();
        var dbStudents = await studentService.GetStudentsInRoomAsync(_currentRoomId);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            Students.Clear();
            foreach (var s in dbStudents) Students.Add(MapToUI(s));
            UpdateCounters();
        });
    }

    private async Task SubscribeToRealtimeAsync()
    {
        var client = SupabaseService.Instance.Client;
        var channel = client.Realtime.Channel("live-class");
        _realtimeChannel = channel;

        channel.OnPostgresChange(
            (_, change) =>
            {
                var student = change.Model<StrictPeek.Models.Student>();
                if (student != null && student.RoomId == _currentRoomId)
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        var existing = Students.FirstOrDefault(x => x.StudentId == student.Id.ToString());

                        if (existing != null)
                        {
                            Students.Remove(existing);
                            Students.Add(MapToUI(student));

                            
                            if (student.Status == "off-task") ShowAlert(student.Name);
                        }
                        else
                        {
                            Students.Add(MapToUI(student));
                        }
                        UpdateCounters();
                    });
                }
            },
            ListenType.Updates,
            new PostgresChangesFilter { Table = "students" }
        );

        await channel.Subscribe();
    }

    private LiveStudentUI MapToUI(StrictPeek.Models.Student s)
    {
        var ui = new LiveStudentUI
        {
            StudentId = s.Id.ToString(),
            Name = s.Name,
        };

        // Ito yung logic para malaman kung Off-task
        if (!s.IsOnline || s.Status == "off-task")
        {
            ui.Status = "Off-task";
            ui.StatusColor = Colors.OrangeRed;
            ui.BadgeColor = Color.FromArgb("#FFEDD5");
            ui.BadgeTextColor = Color.FromArgb("#C2410C");
            ui.StatusDetails = "Left the app";
        }
        else if (s.Status == "left")
        {
            ui.Status = "Offline";
            ui.StatusColor = Colors.Gray;
            ui.BadgeColor = Color.FromArgb("#F3F4F6");
            ui.BadgeTextColor = Color.FromArgb("#4B5563");
            ui.StatusDetails = "Disconnected";
        }
        else
        {
            ui.Status = "Focused";
            ui.StatusColor = Colors.DodgerBlue;
            ui.BadgeColor = Color.FromArgb("#E0F2FE");
            ui.BadgeTextColor = Color.FromArgb("#0284C7");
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
        Dispatcher.StartTimer(TimeSpan.FromSeconds(5), () => { MainThread.BeginInvokeOnMainThread(() => AlertBanner.IsVisible = false); return false; });
    }

    private async void OnEndClassClicked(object sender, EventArgs e)
    {
        bool answer = await DisplayAlertAsync("End Class", "Are you sure?", "Yes", "No");
        if (answer)
        {
            _timer?.Stop();
            await new RoomService().UpdateRoomStatusAsync(_currentRoomId, "ended");
            await Navigation.PopToRootAsync();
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