using Microsoft.Maui.Controls;
using StrictPeek.Models;
using StrictPeek.Services;
using Supabase.Realtime.PostgresChanges;
using System;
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
    private bool _hasHandledActiveRoom;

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
                await DisplayAlertAsync("Room unavailable", "Room not found in the database.", "OK");
                return;
            }

            _currentRoomId = room.Id;
            await SubscribeToRoomUpdatesAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error opening student lobby: {ex}");
            await DisplayAlertAsync("Connection error", "Could not load the student lobby. Check your connection and try again.", "OK");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        if (_realtimeChannel is not null)
        {
            SupabaseService.Instance.Client.Realtime.Remove(_realtimeChannel);
            _realtimeChannel = null;
        }
    }

    private async Task SubscribeToRoomUpdatesAsync()
    {
        var client = SupabaseService.Instance.Client;
        var channel = client.Realtime.Channel("room-updates");
        _realtimeChannel = channel;

        channel.OnPostgresChange(
            (_, change) =>
            {
                var updatedRoom = change.Model<Room>();

                if (updatedRoom != null && updatedRoom.Id == _currentRoomId &&
                    updatedRoom.Status == "active" && !_hasHandledActiveRoom)
                {
                    _hasHandledActiveRoom = true;
                    MainThread.BeginInvokeOnMainThread(async () =>
                    {
                        if (updatedRoom.Mode == "Examination Mode")
                        {
                            await Navigation.PushAsync(new ExamModePage
                            {
                                Subject = Subject,
                                StudentName = StudentName
                            });
                        }
                        else
                        {
                            await DisplayAlertAsync("Class Started", "Your teacher has started the class!", "OK");
                        }
                    });
                }
            },
            ListenType.Updates,
            new PostgresChangesFilter { Table = "rooms" }
        );

        await channel.Subscribe();
    }

    private async void OnLeaveClassClicked(object sender, EventArgs e)
    {
        try
        {
            var studentService = new StudentService();
            if (Guid.TryParse(StudentId, out Guid id))
            {
                await studentService.UpdateStudentStatusAsync(id, "left", false);
            }
            await Navigation.PopToRootAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", $"Could not leave: {ex.Message}", "OK");
        }
    }
}