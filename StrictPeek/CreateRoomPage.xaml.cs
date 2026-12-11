using Microsoft.Maui.Controls;
using System;
using StrictPeek.Services;

namespace StrictPeek;

public partial class CreateRoomPage : ContentPage
{
    private string _selectedMode = "Class Mode";
    private string SessionCode { get; set; } = string.Empty;
    private readonly RoomService _roomService = new RoomService();

    
    private readonly Guid _hostId;

 
    public CreateRoomPage(Guid hostId)
    {
        InitializeComponent();
        _hostId = hostId; 

        ClassModeRadio.IsChecked = true;
        SelectedModeLabel.Text = "Selected mode: Class Mode";
    }

    private void OnModeCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (sender is RadioButton rb && e.Value)
        {
            if (rb.Content?.ToString() == "Examination Mode")
            {
                _selectedMode = "Examination Mode";
                SelectedModeLabel.Text = "Selected mode: Examination Mode";
            }
            else if (rb.Content?.ToString() == "Class Mode")
            {
                _selectedMode = "Class Mode";
                SelectedModeLabel.Text = "Selected mode: Class Mode";
            }
        }
    }

    private string GenerateRoomCode()
    {
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        Random rnd = new Random();

        string part1 = letters[rnd.Next(letters.Length)].ToString();
        string part2 = rnd.Next(10).ToString();
        string part3 = letters[rnd.Next(letters.Length)].ToString();
        string part4 = rnd.Next(1000).ToString("D3");

        return $"{part1}{part2} {part3}{part4}";
    }

    private async void OnCreateRoomClicked(object? sender, EventArgs e)
    {
        try
        {
            if (_hostId == Guid.Empty)
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                    DisplayAlertAsync("Sign In Required", "Please sign in before creating a room.", "OK"));
                return;
            }

            string subject = SubjectEntry.Text?.Trim() ?? string.Empty;
            string section = SectionEntry.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(section))
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                    DisplayAlertAsync("Missing Info", "Please enter a subject and section.", "OK"));
                return;
            }

            SessionCode = GenerateRoomCode();

           

            var newRoom = await _roomService.CreateRoomAsync(subject, section, _selectedMode, _hostId, SessionCode);

            if (newRoom == null)
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                    DisplayAlertAsync("Error", "Failed to create room in the database.", "OK"));
                return;
            }

            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Room Created", $"Code: {SessionCode}", "OK"));

            await MainThread.InvokeOnMainThreadAsync(() => Navigation.PushAsync(new ClassLobbyPage
            {
                SessionCode = newRoom.Code,
                Subject = newRoom.Subject,
                Section = newRoom.Section,
                Mode = newRoom.Mode
            }));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Room creation failed: {ex}");
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Connection Error", $"Could not connect to server: {ex.Message}", "OK"));
        }
    }
}