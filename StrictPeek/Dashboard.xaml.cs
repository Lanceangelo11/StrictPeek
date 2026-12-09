using Microsoft.Maui.Controls;
using StrictPeek.Services;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace StrictPeek;

public partial class Dashboard : ContentPage
{
    private readonly RoomService _roomService = new RoomService();

    public Dashboard()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadDashboardDataAsync();
    }

    private async Task LoadDashboardDataAsync()
    {
        try
        {
            Guid fakeHostId = Guid.Empty;

            var rooms = await _roomService.GetRoomsByHostAsync(fakeHostId);

            int activeCount = rooms?.Count(r => r.Status == "active" || r.Status == "scheduled") ?? 0;

            UserInitialsLabel.Text = "FA";
            UserNameLabel.Text = "Faculty User";
            UserRoleLabel.Text = $"Faculty • {activeCount} Active Room{(activeCount == 1 ? "" : "s")}";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading dashboard: {ex.Message}");
            UserRoleLabel.Text = "Faculty";
        }
    }

    private async void OnCreateRoomTapped(object? sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(new CreateRoomPage());
    }

    private async void OnMyRoomsTapped(object? sender, TappedEventArgs e)
    {
        await DisplayAlertAsync("Info", "You're already on the Dashboard.", "OK");
    }

    private async void OnHistoryTapped(object? sender, TappedEventArgs e)
    {
        await DisplayAlertAsync("Coming Soon", "History page is not implemented yet.", "OK");
    }

    private async void OnSettingsTapped(object? sender, TappedEventArgs e)
    {
        await DisplayAlertAsync("Coming Soon", "Settings page is not implemented yet.", "OK");
    }

    private async void OnSettingsClicked(object? sender, EventArgs e)
    {
        await DisplayAlertAsync("Coming Soon", "Settings page is not implemented yet.", "OK");
    }
}