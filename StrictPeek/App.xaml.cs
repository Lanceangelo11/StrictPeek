using Microsoft.Maui.Controls;
using StrictPeek.Services;
using System;

namespace StrictPeek;

public partial class App : Application
{
    public static string CurrentStudentId { get; set; } = string.Empty;
    public static bool IsExamActive { get; set; } = false;

    public App()
    {
        InitializeComponent();

        DeviceDetectionService.Instance.ScreenStateChanged += OnScreenStateChanged;
        DeviceDetectionService.Instance.DeviceUnlocked += OnDeviceUnlocked;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new AppShell());

        window.Stopped += async (s, e) =>
        {
            if (!string.IsNullOrEmpty(CurrentStudentId) && Guid.TryParse(CurrentStudentId, out Guid id))
            {
                var studentService = new StudentService();
                await studentService.UpdateStudentStatusAsync(id, "off-task", false);
            }
        };

        window.Resumed += async (s, e) =>
        {
            if (!string.IsNullOrEmpty(CurrentStudentId) && Guid.TryParse(CurrentStudentId, out Guid id))
            {
                var studentService = new StudentService();
                await studentService.UpdateStudentStatusAsync(id, "focused", true);
            }
        };

        return window;
    }

    private async void OnScreenStateChanged(bool isScreenOn)
    {
        if (!string.IsNullOrEmpty(CurrentStudentId) && Guid.TryParse(CurrentStudentId, out Guid id))
        {
            var studentService = new StudentService();
            if (!isScreenOn)
            {
                await studentService.UpdateStudentStatusAsync(id, "off-task", false);
            }
        }
    }

    private async void OnDeviceUnlocked()
    {
        if (!string.IsNullOrEmpty(CurrentStudentId) && Guid.TryParse(CurrentStudentId, out Guid id))
        {
            var studentService = new StudentService();
            await studentService.UpdateStudentStatusAsync(id, "focused", true);
        }
    }
}