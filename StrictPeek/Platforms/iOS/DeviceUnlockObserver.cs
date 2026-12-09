using Foundation;
using UIKit;
using StrictPeek.Services;

namespace StrictPeek.Platforms.iOS;

public class DeviceUnlockObserver : NSObject
{
    private NSObject? _protectedDataObserver;
    private NSObject? _appDidBecomeActiveObserver;

    public void StartObserving()
    {
        // Observe when device is unlocked (protected data becomes available)
        _protectedDataObserver = UIApplication.Notifications.ObserveProtectedDataDidBecomeAvailable((sender, args) =>
        {
            try
            {
                DeviceDetectionService.Instance.OnDeviceUnlocked();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"DeviceUnlockObserver error: {ex.Message}");
            }
        });

        // Also observe app becoming active (user switched to app)
        _appDidBecomeActiveObserver = UIApplication.Notifications.ObserveDidBecomeActive((sender, args) =>
        {
            try
            {
                DeviceDetectionService.Instance.OnAppBecameActive();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"AppBecameActiveObserver error: {ex.Message}");
            }
        });
    }

    public void StopObserving()
    {
        _protectedDataObserver?.Dispose();
        _protectedDataObserver = null;

        _appDidBecomeActiveObserver?.Dispose();
        _appDidBecomeActiveObserver = null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            StopObserving();
        }
        base.Dispose(disposing);
    }
}