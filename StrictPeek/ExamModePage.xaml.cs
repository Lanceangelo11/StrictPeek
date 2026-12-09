using Microsoft.Maui.Controls;
using System;

namespace StrictPeek;

public partial class ExamModePage : ContentPage
{
    public string Subject { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;

    private IDispatcherTimer? _timer;
    private int _secondsElapsed = 0;

    public ExamModePage()
    {
        InitializeComponent();
        StartTimer();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        SubjectLabel.Text = Subject;
        StudentNameLabel.Text = StudentName;
        App.IsExamActive = true;
    }

    private void StartTimer()
    {
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += (s, e) =>
        {
            _secondsElapsed++;
            TimerLabel.Text = TimeSpan.FromSeconds(_secondsElapsed).ToString(@"hh\:mm\:ss");
        };
        _timer.Start();
    }

    protected override bool OnBackButtonPressed()
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await DisplayAlert("Exam in Progress", "You cannot leave the exam until you submit it.", "OK");
        });
        return true;
    }

    private async void OnSubmitExamClicked(object? sender, EventArgs e)
    {
        
        bool answer = await DisplayAlert("Submit Exam", "Are you sure?", "Yes", "Cancel");
        if (answer)
        {
            _timer?.Stop();
            App.IsExamActive = false;
            await Navigation.PopToRootAsync();
        }
    }
}