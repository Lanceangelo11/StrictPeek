using Microsoft.Maui.Controls;
using System;

namespace StrictPeek;

public partial class ExamModePage : ContentPage
{
    public string Subject { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;

    private IDispatcherTimer? _timer;
    private EventHandler? _timerTickHandler;
    private int _secondsElapsed;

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
        _timerTickHandler = (_, _) =>
        {
            _secondsElapsed++;
            TimerLabel.Text = TimeSpan.FromSeconds(_secondsElapsed).ToString(@"hh\:mm\:ss");
        };
        _timer.Tick += _timerTickHandler;
        _timer.Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timer?.Stop();
        if (_timer is not null && _timerTickHandler is not null)
        {
            _timer.Tick -= _timerTickHandler;
        }

        _timer = null;
        _timerTickHandler = null;
    }

    protected override bool OnBackButtonPressed()
    {
        MainThread.BeginInvokeOnMainThread(() => _ = ShowExamInProgressAlertAsync());
        return true;
    }

    private async Task ShowExamInProgressAlertAsync()
    {
        try
        {
            await DisplayAlertAsync(
                "Exam in Progress",
                "You cannot leave the exam until you submit it.",
                "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not display exam warning: {ex}");
        }
    }

    private async void OnSubmitExamClicked(object? sender, EventArgs e)
    {
        try
        {
            bool answer = await DisplayAlertAsync(
                "Submit Exam",
                "Are you sure?",
                "Yes",
                "Cancel");

            if (answer)
            {
                _timer?.Stop();
                App.IsExamActive = false;
                await MainThread.InvokeOnMainThreadAsync(() => Navigation.PopToRootAsync());
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not submit exam: {ex}");
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync("Error", "Could not submit the exam.", "OK"));
        }
    }
}