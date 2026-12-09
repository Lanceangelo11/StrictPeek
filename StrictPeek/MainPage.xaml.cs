using Microsoft.Maui.Controls;
using StrictPeek.Services; 
using StrictPeek.Models;  

namespace StrictPeek;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

  
    protected override async void OnAppearing()
    {
        base.OnAppearing();

    
        //await TestSupabaseConnection();
    }

    private async Task TestSupabaseConnection()
    {
        try
        {
            var client = SupabaseService.Instance.Client;
           
            var response = await client.From<Room>().Limit(1).Get();

            await DisplayAlertAsync("Connected", "Successfully connected to Supabase server!", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Connection Failed", $"Error: {ex.Message}", "OK");
        }
    }

    private async void OnStudentClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new StudentJoinPage());
    }

    private async void OnFacultyClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new FacultyLoginPage());
    }
}