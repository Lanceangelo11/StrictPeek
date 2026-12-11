using Microsoft.Maui.Controls;
using StrictPeek.Services;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace StrictPeek;

public partial class App : Application
{
    public static string CurrentStudentId { get; set; } = string.Empty;
    public static bool IsExamActive { get; set; } = false;

    private readonly object _statusUpdateSync = new();
    private readonly SemaphoreSlim _statusUpdateLock = new(1, 1);
    private CancellationTokenSource? _pendingOffTaskCts;
    private bool _deviceEventsSubscribed;

    public App()
    {
        InitializeComponent();

        SubscribeDeviceEvents();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        SubscribeDeviceEvents();

        var window = new Window(new AppShell());

        // --- ITO YUNG BAGONG DAGDAG PARA SA WINDOWS ---
        window.Title = string.Empty; // Tinatanggal yung text na "StrictPeek" sa title bar

#if WINDOWS
        Microsoft.Maui.Handlers.WindowHandler.Mapper.AppendToMapping(nameof(IWindow), (handler, view) =>
        {
            var nativeWindow = handler.PlatformView;
            // Ito ang nag-aalis ng title bar sa Windows
            nativeWindow.ExtendsContentIntoTitleBar = true; 
        });
#endif
        // ----------------------------------------------

        window.Stopped += OnWindowStopped;
        window.Resumed += OnWindowResumed;
        window.Destroying += OnWindowDestroying;

        return window;
    }

    private void SubscribeDeviceEvents()
    {
        if (_deviceEventsSubscribed)
        {
            return;
        }

        DeviceDetectionService.Instance.ScreenStateChanged += OnScreenStateChanged;
        DeviceDetectionService.Instance.DeviceLocked += OnDeviceLocked;
        DeviceDetectionService.Instance.DeviceUnlocked += OnDeviceUnlocked;
        _deviceEventsSubscribed = true;
    }

    private void UnsubscribeDeviceEvents()
    {
        if (!_deviceEventsSubscribed)
        {
            return;
        }

        DeviceDetectionService.Instance.ScreenStateChanged -= OnScreenStateChanged;
        DeviceDetectionService.Instance.DeviceLocked -= OnDeviceLocked;
        DeviceDetectionService.Instance.DeviceUnlocked -= OnDeviceUnlocked;
        _deviceEventsSubscribed = false;

        lock (_statusUpdateSync)
        {
            CancelPendingOffTaskLocked();
        }
    }

    private async void OnWindowStopped(object? sender, EventArgs e)
    {
        try
        {
            await UpdateStatusWithDebounceAsync("off-task", false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Window stop status update failed: {ex}");
        }
    }

    private async void OnWindowResumed(object? sender, EventArgs e)
    {
        try
        {
            await UpdateStatusWithDebounceAsync("focused", true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Window resume status update failed: {ex}");
        }
    }

    private void OnWindowDestroying(object? sender, EventArgs e)
    {
        if (sender is Window window)
        {
            window.Stopped -= OnWindowStopped;
            window.Resumed -= OnWindowResumed;
            window.Destroying -= OnWindowDestroying;
        }

        UnsubscribeDeviceEvents();
    }

    private void OnScreenStateChanged(bool isScreenOn)
    {
        if (!isScreenOn)
        {
            _ = UpdateStatusWithDebounceAsync("off-task", false);
        }
    }

    private void OnDeviceLocked()
    {
        _ = UpdateStatusWithDebounceAsync("off-task", false);
    }

    private void OnDeviceUnlocked()
    {
        _ = UpdateStatusWithDebounceAsync("focused", true);
    }

    private async Task UpdateStatusWithDebounceAsync(string status, bool isOnline)
    {
        CancellationTokenSource? debounceCts = null;
        var cancellationToken = CancellationToken.None;

        if (status == "off-task")
        {
            lock (_statusUpdateSync)
            {
                CancelPendingOffTaskLocked();
                debounceCts = new CancellationTokenSource();
                _pendingOffTaskCts = debounceCts;
                cancellationToken = debounceCts.Token;
            }
        }
        else
        {
            lock (_statusUpdateSync)
            {
                CancelPendingOffTaskLocked();
            }
        }

        try
        {
            if (debounceCts is not null)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(1500), cancellationToken).ConfigureAwait(false);
            }

            await _statusUpdateLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (debounceCts is not null)
                {
                    lock (_statusUpdateSync)
                    {
                        if (!ReferenceEquals(_pendingOffTaskCts, debounceCts))
                        {
                            return;
                        }

                        _pendingOffTaskCts = null;
                    }
                }

                if (!Guid.TryParse(CurrentStudentId, out var studentId))
                {
                    System.Diagnostics.Debug.WriteLine("Cannot update student status because the current student ID is invalid.");
                    return;
                }

                var studentService = new StudentService();
                await studentService.UpdateStudentStatusAsync(studentId, status, isOnline).ConfigureAwait(false);
            }
            finally
            {
                _statusUpdateLock.Release();
            }
        }
        catch (OperationCanceledException)
        {
            System.Diagnostics.Debug.WriteLine("Pending off-task status cancelled because the student returned.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error updating student status: {ex}");
        }
        finally
        {
            if (debounceCts is not null)
            {
                lock (_statusUpdateSync)
                {
                    if (ReferenceEquals(_pendingOffTaskCts, debounceCts))
                    {
                        _pendingOffTaskCts = null;
                    }

                    debounceCts.Dispose();
                }
            }
        }
    }

    private void CancelPendingOffTaskLocked()
    {
        var pendingCts = _pendingOffTaskCts;
        _pendingOffTaskCts = null;

        if (pendingCts is null)
        {
            return;
        }

        try
        {
            pendingCts.Cancel();
        }
        catch (ObjectDisposedException)
        {
            System.Diagnostics.Debug.WriteLine("Pending off-task cancellation source was already disposed.");
        }
    }
}