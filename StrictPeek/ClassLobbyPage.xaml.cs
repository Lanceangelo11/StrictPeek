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
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await Navigation.PopAsync();
            });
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
                await DisplayAlertAsync("Room unavailable", "Room not found in the database.", "OK");
                return;
            }

            _currentRoomId = room.Id;
            await LoadStudentsAsync();
            await SubscribeToRealtimeAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error opening class lobby: {ex}");
            await DisplayAlertAsync("Connection error", "Could not load the class lobby. Check your connection and try again.", "OK");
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

    private async Task LoadStudentsAsync()
    {
        try
        {
            var dbStudents = await _studentService.GetStudentsInRoomAsync(_currentRoomId);

            MainThread.BeginInvokeOnMainThread(() =>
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
                            var existingStudent = Students.FirstOrDefault(x => x.Name == updatedStudent.Name);

                            if (existingStudent != null)
                            {
                                if (updatedStudent.Status == "left" || updatedStudent.IsOnline == false)
                                {
                                    System.Diagnostics.Debug.WriteLine($"{updatedStudent.Name} has left the room");
                                    Students.Remove(existingStudent);
                                }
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
        await Clipboard.Default.SetTextAsync(SessionCode);
        await DisplayAlertAsync("Copied", "Session code copied successfully!", "OK");
    }

    private async void OnLobbyToggled(object? sender, ToggledEventArgs e)
    {
        string status = e.Value ? "open" : "closed";
        await DisplayAlertAsync("Lobby Status", $"The class lobby is now {status}.", "OK");
    }

    private async void OnStartClassClicked(object? sender, EventArgs e)
    {
        bool answer = await DisplayAlertAsync("Start Class", "Are you sure you want to start this class session?", "Start", "Cancel");

        if (answer)
        {
            try
            {
                await _roomService.UpdateRoomStatusAsync(_currentRoomId, "active");

                await Navigation.PushAsync(new LiveClassPage
                {
                    SessionCode = SessionCode,
                    Subject = Subject,
                    Section = Section
                });
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Error", $"Failed to start class: {ex.Message}", "OK");
            }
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