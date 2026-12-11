using Microsoft.Maui.Controls;
using StrictPeek.Models;
using StrictPeek.Services;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace StrictPeek;

public partial class Dashboard : ContentPage
{
    private readonly RoomService _roomService = new RoomService();
    private readonly FacultyAccount _currentFaculty;

    
    public Dashboard(FacultyAccount faculty)
    {
        ArgumentNullException.ThrowIfNull(faculty);
        InitializeComponent();
        _currentFaculty = faculty;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await LoadDashboardDataAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Dashboard appearance failed: {ex}");
        }
    }

    private async Task LoadDashboardDataAsync()
    {
        try
        {
            var fullName = _currentFaculty.FullName ?? string.Empty;
            var names = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var initials = names.Length >= 2
                ? $"{names[0][0]}{names[^1][0]}".ToUpper()
                : names.Length == 1
                    ? names[0][..Math.Min(2, names[0].Length)].ToUpper()
                    : string.Empty;

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                UserNameLabel.Text = fullName;
                UserInitialsLabel.Text = initials;
            });

            var rooms = await _roomService.GetRoomsByHostAsync(_currentFaculty.Id);
            int activeCount = rooms?.Count(r => r.Status == "active" || r.Status == "scheduled") ?? 0;
            await MainThread.InvokeOnMainThreadAsync(() =>
                UserRoleLabel.Text = $"Faculty • {activeCount} Active Room{(activeCount == 1 ? "" : "s")}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading dashboard: {ex}");
            await MainThread.InvokeOnMainThreadAsync(() => UserRoleLabel.Text = "Faculty");
        }
    }

    private async void OnCreateRoomTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
                Navigation.PushAsync(new CreateRoomPage(_currentFaculty.Id)));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not open room creation: {ex}");
            await ShowInformationAsync("Navigation Error", "Could not open room creation.");
        }
    }

    private async void OnMyRoomsTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            await ShowInformationAsync("Info", "You're already on the Dashboard.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not show dashboard info: {ex}");
        }
    }

    private async void OnHistoryTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            await ShowInformationAsync("Coming Soon", "History page is not implemented yet.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not show history info: {ex}");
        }
    }

    private async void OnSettingsTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            await ShowInformationAsync("Coming Soon", "Settings page is not implemented yet.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not show settings info: {ex}");
        }
    }

    private async void OnSettingsClicked(object? sender, EventArgs e)
    {
        try
        {
            await ShowInformationAsync("Coming Soon", "Settings page is not implemented yet.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not show settings info: {ex}");
        }
    }

    private async Task ShowInformationAsync(string title, string message)
    {
        try
        {
            await MainThread.InvokeOnMainThreadAsync(() => DisplayAlertAsync(title, message, "OK"));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not display dashboard message: {ex}");
        }
    }
}