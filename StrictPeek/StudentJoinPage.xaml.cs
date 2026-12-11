using Microsoft.Maui.Controls;
using StrictPeek.Services;
using System;

namespace StrictPeek;

public partial class StudentJoinPage : ContentPage
{
    private readonly RoomService _roomService = new RoomService();
    private readonly StudentService _studentService = new StudentService();

    public StudentJoinPage()
    {
        InitializeComponent();
    }

    private async void OnJoinRoomClicked(object? sender, EventArgs e)
    {
        try
        {
            string classCode = ClassCodeEntry.Text?.Trim().ToUpper() ?? string.Empty;
            string yourName = YourNameEntry.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(classCode) || string.IsNullOrWhiteSpace(yourName))
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                    DisplayAlertAsync("Missing Info", "Please enter both the class code and your name.", "OK"));
                return;
            }

            var room = await _roomService.GetRoomByCodeAsync(classCode);

            if (room == null)
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                    DisplayAlertAsync("Not Found", "No such code was found.", "OK"));
                return;
            }

            string deviceId = Guid.NewGuid().ToString();
            string initials = yourName.Length >= 2 ? yourName.Substring(0, 2).ToUpper() : yourName.ToUpper();

            var newStudent = await _studentService.JoinRoomAsync(room.Id, yourName, initials, deviceId);

            if (newStudent != null)
            {
                App.CurrentStudentId = newStudent.Id.ToString();

                await MainThread.InvokeOnMainThreadAsync(() =>
                    DisplayAlertAsync("Joined!", $"Welcome {yourName}!", "OK"));

                await MainThread.InvokeOnMainThreadAsync(() => Navigation.PushAsync(new StudentLobbyPage
                {
                    SessionCode = room.Code,
                    Subject = room.Subject,
                    Section = room.Section,
                    Mode = room.Mode,
                    StudentName = yourName,
                    StudentId = newStudent.Id.ToString()
                }));
            }
            else
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                    DisplayAlertAsync("Error", "Could not join the room.", "OK"));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not join room: {ex}");
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Connection Error", $"Error: {ex.Message}", "OK"));
        }
    }
}