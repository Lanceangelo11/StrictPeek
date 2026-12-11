using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using StrictPeek.Models;
using StrictPeek.Services;
using Supabase.Realtime.PostgresChanges;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using static Supabase.Realtime.PostgresChanges.PostgresChangesOptions;

namespace StrictPeek;

public partial class ClassLobbyPage : ContentPage
{
    public string SessionCode { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;

    public ObservableCollection<StudentUI> Students { get; } = new();

    private Guid _currentRoomId;
    private readonly RoomService _roomService = new RoomService();
    private readonly StudentService _studentService = new StudentService();
    private Supabase.Realtime.RealtimeChannel? _realtimeChannel;

    public ClassLobbyPage()
    {
        InitializeComponent();
        BindingContext = this;
    }

    protected override bool OnBackButtonPressed()
    {
        if (_currentRoomId != Guid.Empty)
        {
            _ = DeleteRoomAndExit();
            return true;
        }
        return base.OnBackButtonPressed();
    }

    private async Task DeleteRoomAndExit()
    {
        try
        {
            await _roomService.DeleteRoomAsync(_currentRoomId);
            System.Diagnostics.Debug.WriteLine("Room successfully deleted upon exit.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error deleting room: {ex.Message}");
        }
        finally
        {
            try
            {
                await MainThread.InvokeOnMainThreadAsync(() => Navigation.PopAsync());
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error returning from class lobby: {ex}");
            }
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!string.IsNullOrWhiteSpace(SessionCode))
            SessionCodeLabel.Text = SessionCode;

        if (!string.IsNullOrWhiteSpace(Subject) && !string.IsNullOrWhiteSpace(Section))
        {
            SubjectLabel.Text = Subject;
            SectionLabel.Text = Section;
            SectionLabel.IsVisible = true;
        }

        try
        {
            var room = await _roomService.GetRoomByCodeAsync(SessionCode);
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
            System.Diagnostics.Debug.WriteLine($"Error opening class lobby: {ex}");
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Connection error", "Could not load the class lobby. Check your connection and try again.", "OK"));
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
            System.Diagnostics.Debug.WriteLine($"Error closing class-lobby realtime channel: {ex}");
        }
    }

    private async Task LoadStudentsAsync()
    {
        try
        {
            var dbStudents = await _studentService.GetStudentsInRoomAsync(_currentRoomId);

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Students.Clear();
                foreach (var s in dbStudents)
                {
                    if (s.IsOnline && s.Status != "left")
                    {
                        Students.Add(new StudentUI
                        {
                            Initials = s.Initials,
                            Name = s.Name,
                            Status = s.Status,
                            AvatarColor = Color.FromArgb(s.AvatarColor),
                            StatusColor = Colors.Green
                        });
                    }
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading students: {ex.Message}");
        }
    }

    private async Task SubscribeToRealtimeAsync()
    {
        var client = SupabaseService.Instance.Client;
        var channel = client.Realtime.Channel("students-changes");
        _realtimeChannel = channel;

        channel.OnPostgresChange(
            (_, change) =>
            {
                var newStudent = change.Model<StrictPeek.Models.Student>();
                if (newStudent != null && IsSameRoom(newStudent.RoomId))
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        try
                        {
                            if (!Students.Any(x => x.Name == newStudent.Name))
                            {
                                Students.Add(new StudentUI
                                {
                                    Initials = newStudent.Initials,
                                    Name = newStudent.Name,
                                    Status = newStudent.Status,
                                    AvatarColor = Color.FromArgb(newStudent.AvatarColor),
                                    StatusColor = Colors.Green
                                });
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Error applying student insert: {ex}");
                        }
                    });
                }
            },
            ListenType.Inserts,
            new PostgresChangesFilter { Table = "students" }
        );

        channel.OnPostgresChange(
            (_, change) =>
            {
                var updatedStudent = change.Model<StrictPeek.Models.Student>();

                if (updatedStudent != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Student: {updatedStudent.Name}, Status: {updatedStudent.Status}, IsOnline: {updatedStudent.IsOnline}");

                    if (IsSameRoom(updatedStudent.RoomId))
                    {
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            try
                            {
                                var existingStudent = Students.FirstOrDefault(x => x.Name == updatedStudent.Name);
                                if (existingStudent is not null &&
                                    (updatedStudent.Status == "left" || !updatedStudent.IsOnline))
                                {
                                    Students.Remove(existingStudent);
                                }
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"Error applying student update: {ex}");
                            }
                        });
                    }
                }
            },
            ListenType.Updates,
            new PostgresChangesFilter { Table = "students" }
        );

        await channel.Subscribe();
    }

    private bool IsSameRoom(Guid roomId)
    {
        return roomId.ToString().ToLower() == _currentRoomId.ToString().ToLower();
    }

    private async void OnCopyCodeClicked(object? sender, EventArgs e)
    {
        try
        {
            await Clipboard.Default.SetTextAsync(SessionCode);
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Copied", "Session code copied successfully!", "OK"));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not copy session code: {ex}");
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Error", "Could not copy the session code.", "OK"));
        }
    }

    private async void OnLobbyToggled(object? sender, ToggledEventArgs e)
    {
        try
        {
            string status = e.Value ? "open" : "closed";
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Lobby Status", $"The class lobby is now {status}.", "OK"));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not display lobby status: {ex}");
        }
    }

    private async void OnStartClassClicked(object? sender, EventArgs e)
    {
        try
        {
            bool answer = await DisplayAlertAsync(
                "Start Class",
                "Are you sure you want to start this class session?",
                "Start",
                "Cancel");

            if (!answer)
            {
                return;
            }

            await _roomService.UpdateRoomStatusAsync(_currentRoomId, "active");
            await MainThread.InvokeOnMainThreadAsync(() => Navigation.PushAsync(new LiveClassPage
            {
                SessionCode = SessionCode,
                Subject = Subject,
                Section = Section
            }));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to start class: {ex}");
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Error", $"Failed to start class: {ex.Message}", "OK"));
        }
    }
}

public class StudentUI
{
    public string Initials { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public Color AvatarColor { get; set; } = Colors.Transparent;
    public Color StatusColor { get; set; } = Colors.Transparent;
}