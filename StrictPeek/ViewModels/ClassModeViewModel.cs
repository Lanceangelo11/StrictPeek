using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Maui.Controls;
using StrictPeek.Services;

namespace StrictPeek.ViewModels;

public class ClassModeViewModel : INotifyPropertyChanged
{
    private readonly DeviceDetectionService _deviceService = DeviceDetectionService.Instance;
    private bool _isClassModeEnabled;
    private string _modeText = "Class Mode: Monitoring";
    private string _detailText = "Device status: Active";
    private Color _statusColor = Colors.White;
    private Color _borderColor = Color.FromArgb("#E5E7EB");
    private Color _textColor = Color.FromArgb("#0A0A0A");
    private Color _detailTextColor = Color.FromArgb("#6B7280");
    private Color _iconBackgroundColor = Color.FromArgb("#10B981");
    private string _statusIcon = "📱";

    public bool IsClassModeEnabled
    {
        get => _isClassModeEnabled;
        set
        {
            if (_isClassModeEnabled != value)
            {
                _isClassModeEnabled = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ModeText));
                OnPropertyChanged(nameof(StatusColor));
                OnPropertyChanged(nameof(BorderColor));
                OnPropertyChanged(nameof(TextColor));
                OnPropertyChanged(nameof(DetailTextColor));
                OnPropertyChanged(nameof(IconBackgroundColor));
                OnPropertyChanged(nameof(StatusIcon));
            }
        }
    }

    public string ModeText
    {
        get => _modeText;
        private set
        {
            _modeText = value;
            OnPropertyChanged();
        }
    }

    public string DetailText
    {
        get => _detailText;
        private set
        {
            _detailText = value;
            OnPropertyChanged();
        }
    }

    public Color StatusColor
    {
        get => _statusColor;
        private set
        {
            _statusColor = value;
            OnPropertyChanged();
        }
    }

    public Color BorderColor
    {
        get => _borderColor;
        private set
        {
            _borderColor = value;
            OnPropertyChanged();
        }
    }

    public Color TextColor
    {
        get => _textColor;
        private set
        {
            _textColor = value;
            OnPropertyChanged();
        }
    }

    public Color DetailTextColor
    {
        get => _detailTextColor;
        private set
        {
            _detailTextColor = value;
            OnPropertyChanged();
        }
    }

    public Color IconBackgroundColor
    {
        get => _iconBackgroundColor;
        private set
        {
            _iconBackgroundColor = value;
            OnPropertyChanged();
        }
    }

    public string StatusIcon
    {
        get => _statusIcon;
        private set
        {
            _statusIcon = value;
            OnPropertyChanged();
        }
    }

    public void StartMonitoring()
    {
        _deviceService.ScreenStateChanged += OnScreenStateChanged;
        _deviceService.DeviceUnlocked += OnDeviceUnlocked;
        _deviceService.AppBecameActive += OnAppBecameActive;

        UpdateStatus();
    }

    public void StopMonitoring()
    {
        _deviceService.ScreenStateChanged -= OnScreenStateChanged;
        _deviceService.DeviceUnlocked -= OnDeviceUnlocked;
        _deviceService.AppBecameActive -= OnAppBecameActive;
    }

    private void OnScreenStateChanged(bool isScreenOn)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateStatus();
        });
    }

    private void OnDeviceUnlocked()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateStatus();
        });
    }

    private void OnAppBecameActive()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateStatus();
        });
    }

    public void ToggleClassMode()
    {
        IsClassModeEnabled = !IsClassModeEnabled;

        if (IsClassModeEnabled)
        {
            ModeText = "Class Mode: Active";
            DetailText = "Monitoring device state";
            StatusColor = Color.FromArgb("#ECFDF5");
            BorderColor = Color.FromArgb("#10B981");
            IconBackgroundColor = Color.FromArgb("#10B981");
            StatusIcon = "📚";
        }
        else
        {
            ModeText = "Class Mode: Inactive";
            DetailText = "Not monitoring";
            StatusColor = Color.FromArgb("#F9FAFB");
            BorderColor = Color.FromArgb("#E5E7EB");
            IconBackgroundColor = Color.FromArgb("#6B7280");
            StatusIcon = "📱";
        }
    }

    private void UpdateStatus()
    {
        var status = _deviceService.GetCurrentStatus();

        if (IsClassModeEnabled)
        {
            if (!status.IsScreenOn)
            {
                ModeText = "Class Mode: Screen Off";
                DetailText = $"Screen off for {status.ScreenOffDuration?.ToString(@"mm\:ss") ?? "unknown"}";
                StatusColor = Color.FromArgb("#FEF2F2");
                BorderColor = Color.FromArgb("#EF4444");
                IconBackgroundColor = Color.FromArgb("#EF4444");
               
            }
            else if (status.IsDeviceLocked)
            {
                ModeText = "Class Mode: Device Locked";
                DetailText = $"Locked for {status.LockDuration?.ToString(@"mm\:ss") ?? "unknown"}";
                StatusColor = Color.FromArgb("#FFF7ED");
                BorderColor = Color.FromArgb("#F59E0B");
                IconBackgroundColor = Color.FromArgb("#F59E0B");
              
            }
            else
            {
                ModeText = "Class Mode: Active";
                DetailText = "Device ready for exam";
                StatusColor = Color.FromArgb("#ECFDF5");
                BorderColor = Color.FromArgb("#10B981");
                IconBackgroundColor = Color.FromArgb("#10B981");
               
            }
        }
        else
        {
            ModeText = "Class Mode: Inactive";
            DetailText = "Not monitoring device";
            StatusColor = Color.FromArgb("#F9FAFB");
            BorderColor = Color.FromArgb("#E5E7EB");
            IconBackgroundColor = Color.FromArgb("#6B7280");
           
        }

        OnPropertyChanged(nameof(ModeText));
        OnPropertyChanged(nameof(DetailText));
        OnPropertyChanged(nameof(StatusColor));
        OnPropertyChanged(nameof(BorderColor));
        OnPropertyChanged(nameof(TextColor));
        OnPropertyChanged(nameof(DetailTextColor));
        OnPropertyChanged(nameof(IconBackgroundColor));
        OnPropertyChanged(nameof(StatusIcon));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}