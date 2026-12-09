using System;

namespace StrictPeek.Services;

public class DeviceDetectionService
{
    public event Action<bool>? ScreenStateChanged;
    public event Action? DeviceUnlocked;
    public event Action? DeviceLocked;
    public event Action? AppBecameActive;

    private bool _isScreenOn = true;
    private bool _isDeviceLocked = false;
    private DateTime? _screenOffTime;
    private DateTime? _lockTime;

    public bool IsScreenOn => _isScreenOn;
    public bool IsDeviceLocked => _isDeviceLocked;
    public TimeSpan? ScreenOffDuration => _screenOffTime.HasValue ? DateTime.Now - _screenOffTime.Value : null;
    public TimeSpan? LockDuration => _lockTime.HasValue ? DateTime.Now - _lockTime.Value : null;

    public static DeviceDetectionService Instance { get; } = new DeviceDetectionService();

    private DeviceDetectionService() { }

    public void OnScreenTurnedOn()
    {
        if (!_isScreenOn)
        {
            _isScreenOn = true;
            _screenOffTime = null;
            ScreenStateChanged?.Invoke(true);
        }
    }

    public void OnScreenTurnedOff()
    {
        if (_isScreenOn)
        {
            _isScreenOn = false;
            _screenOffTime = DateTime.Now;
            ScreenStateChanged?.Invoke(false);
        }
    }

    public void OnDeviceUnlocked()
    {
        if (_isDeviceLocked)
        {
            _isDeviceLocked = false;
            _lockTime = null;
            DeviceUnlocked?.Invoke();
        }
    }

    public void OnDeviceLocked()
    {
        if (!_isDeviceLocked)
        {
            _isDeviceLocked = true;
            _lockTime = DateTime.Now;
            DeviceLocked?.Invoke();
        }
    }

    public void OnAppBecameActive()
    {
        AppBecameActive?.Invoke();
    }

    public bool IsInClassMode()
    {
        return _isScreenOn && !_isDeviceLocked;
    }

    public DeviceStatus GetCurrentStatus()
    {
        return new DeviceStatus
        {
            IsScreenOn = _isScreenOn,
            IsDeviceLocked = _isDeviceLocked,
            ScreenOffDuration = ScreenOffDuration,
            LockDuration = LockDuration,
            IsInClassMode = IsInClassMode()
        };
    }
}

public record DeviceStatus
{
    public bool IsScreenOn { get; init; }
    public bool IsDeviceLocked { get; init; }
    public TimeSpan? ScreenOffDuration { get; init; }
    public TimeSpan? LockDuration { get; init; }
    public bool IsInClassMode { get; init; }
}