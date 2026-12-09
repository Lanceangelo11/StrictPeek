using Foundation;
using UIKit;
using StrictPeek.Platforms.iOS;
using StrictPeek.Services;

namespace StrictPeek
{
    [Register("AppDelegate")]
    public class AppDelegate : MauiUIApplicationDelegate
    {
        private DeviceUnlockObserver? _deviceUnlockObserver;

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

        public override bool FinishedLaunching(UIApplication application, NSDictionary launchOptions)
        {
            _deviceUnlockObserver = new DeviceUnlockObserver();
            _deviceUnlockObserver.StartObserving();

            return base.FinishedLaunching(application, launchOptions);
        }

        public override void WillTerminate(UIApplication application)
        {
            _deviceUnlockObserver?.StopObserving();
            _deviceUnlockObserver?.Dispose();
            _deviceUnlockObserver = null;
            base.WillTerminate(application);
        }
    }
}
