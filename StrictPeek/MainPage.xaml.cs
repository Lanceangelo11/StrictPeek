using Microsoft.Maui.Controls;

namespace StrictPeek;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

  
    private async void OnStudentClicked(object? sender, EventArgs e)
    {
      
    }

private async void OnFacultyClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new NewPage3());
    }

   
}