using Microsoft.Maui.Controls;
using System;

namespace StrictPeek;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

    private async void OnStudentClicked(object? sender, EventArgs e)
    {
        try
        {
            await NavigateToAsync(new StudentJoinPage());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not open student join page: {ex}");
        }
    }

    private async void OnFacultyClicked(object? sender, EventArgs e)
    {
        try
        {
            await NavigateToAsync(new FacultyLoginPage());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not open faculty login page: {ex}");
        }
    }

    private async Task NavigateToAsync(Page page)
    {
        try
        {
            await MainThread.InvokeOnMainThreadAsync(() => Navigation.PushAsync(page));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Main page navigation failed: {ex}");
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Navigation Error", "Could not open the selected page.", "OK"));
        }
    }
}