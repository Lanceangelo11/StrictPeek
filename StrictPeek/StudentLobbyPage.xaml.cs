using Microsoft.Maui.Controls;
using StrictPeek.Models;
using StrictPeek.Services;
using Supabase.Realtime.PostgresChanges;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Supabase.Realtime.PostgresChanges.PostgresChangesOptions;

namespace StrictPeek;

public partial class StudentLobbyPage : ContentPage
{
    public string SessionCode { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;

    private Guid _currentRoomId;
    private Supabase.Realtime.RealtimeChannel? _realtimeChannel;
    private int _hasHandledActiveRoom;

    public StudentLobbyPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        SessionCodeLabel.Text = SessionCode;
        SubjectLabel.Text = Subject;
        SectionLabel.Text = Section;
        ModeLabel.Text = Mode;

        if (Mode == "Examination Mode")
        {
            ModeBadge.BackgroundColor = Color.FromArgb("#FEE2E2");
            ModeLabel.TextColor = Color.FromArgb("#EF4444");
        }
        else
        {
            ModeBadge.BackgroundColor = Color.FromArgb("#DBEAFE");
            ModeLabel.TextColor = Color.FromArgb("#3B82F6");
        }

        if (string.IsNullOrEmpty(SessionCode))
            return;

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
            await SubscribeToRoomUpdatesAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error opening student lobby: {ex}");
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Connection error", "Could not load the student lobby. Check your connection and try again.", "OK"));
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        var channel = _realtimeChannel;
        _realtimeChannel = null;
        if (channel is not null)
        {
            _ = Task.Run(() => UnsubscribeRealtime(channel));
        }
    }

    private void UnsubscribeRealtime(Supabase.Realtime.RealtimeChannel channel)
    {
        try
        {
            channel.Unsubscribe();
            SupabaseService.Instance.Client.Realtime.Remove(channel);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error closing student-lobby realtime channel: {ex}");
        }
    }

    private async Task SubscribeToRoomUpdatesAsync()
    {
        var client = SupabaseService.Instance.Client;
        var channel = client.Realtime.Channel("room-updates");
        _realtimeChannel = channel;

        channel.OnPostgresChange(
            (sender, change) =>
            {
                var updatedRoom = change.Model<Room>();

                if (updatedRoom is not null &&
                    updatedRoom.Id == _currentRoomId &&
                    updatedRoom.Status == "active" &&
                    Interlocked.Exchange(ref _hasHandledActiveRoom, 1) == 0)
                {
                    MainThread.BeginInvokeOnMainThread(async () =>
                        await HandleRoomActivatedAsync(updatedRoom));
                }
            },
            ListenType.Updates,
            new PostgresChangesFilter { Table = "rooms" }
        );

        await channel.Subscribe();
        if (_realtimeChannel != channel)
        {
            _ = Task.Run(() => UnsubscribeRealtime(channel));
        }
    }

    private async Task HandleRoomActivatedAsync(Room updatedRoom)
    {
        try
        {
            if (updatedRoom.Mode == "Examination Mode")
            {
                await MainThread.InvokeOnMainThreadAsync(() => Navigation.PushAsync(new ExamModePage
                {
                    Subject = Subject,
                    StudentName = StudentName
                }));
            }
            else
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                    DisplayAlertAsync("Class Started", "Your teacher has started the class!", "OK"));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not handle class-start update: {ex}");
        }
    }

    private async void OnLeaveClassClicked(object? sender, EventArgs e)
    {
        try
        {
            var studentService = new StudentService();
            if (!Guid.TryParse(StudentId, out var id))
            {
                throw new InvalidOperationException("The student ID is invalid.");
            }

            await studentService.UpdateStudentStatusAsync(id, "left", false);
            await MainThread.InvokeOnMainThreadAsync(() => Navigation.PopToRootAsync());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not leave class: {ex}");
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Error", $"Could not leave: {ex.Message}", "OK"));
        }
    }
}