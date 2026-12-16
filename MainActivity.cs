using System.Runtime.Versioning;
using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Xna.Framework;

namespace MetalSlugCSharp;

[Activity(
    Label = "Metal Slug C#",
    MainLauncher = true,
    Exported = true,
    Icon = "@drawable/icon",
    AlwaysRetainTaskState = true,
    LaunchMode = LaunchMode.SingleInstance,
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation
                         | ConfigChanges.Keyboard
                         | ConfigChanges.KeyboardHidden
                         | ConfigChanges.ScreenSize
                         | ConfigChanges.ScreenLayout
                         | ConfigChanges.UiMode
)]
public sealed class MainActivity : AndroidGameActivity
{
    private MetalSlugGame? _game;
    private View? _view;

    protected override void OnCreate(Bundle? bundle)
    {
        base.OnCreate(bundle);

        RequestWindowFeature(WindowFeatures.NoTitle);
        Window?.AddFlags(WindowManagerFlags.Fullscreen | WindowManagerFlags.KeepScreenOn);

        _game = new MetalSlugGame(Assets);
        _view = _game.Services.GetService(typeof(View)) as View;

        if (_view != null)
            SetContentView(_view);

        ApplyImmersiveFullscreen();
        _game.Run();
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus) ApplyImmersiveFullscreen();
    }

    private void ApplyImmersiveFullscreen()
    {
        if (Window == null) return;

        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            ApplyImmersiveApi30(Window);
        }
        else
        {
            ApplyImmersiveLegacy(Window);
        }
    }

    [SupportedOSPlatform("android30.0")]
    private static void ApplyImmersiveApi30(Window window)
    {
#pragma warning disable CA1422
        window.SetDecorFitsSystemWindows(false);
#pragma warning restore CA1422
        var controller = window.InsetsController;
        if (controller != null)
        {
            controller.Hide(WindowInsets.Type.StatusBars() | WindowInsets.Type.NavigationBars());
            controller.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
        }
    }

    private static void ApplyImmersiveLegacy(Window window)
    {
#pragma warning disable CS0618, CA1422
        var decor = window.DecorView;
        if (decor != null)
        {
            decor.SystemUiVisibility = (StatusBarVisibility)(
                SystemUiFlags.LayoutStable
                | SystemUiFlags.LayoutHideNavigation
                | SystemUiFlags.LayoutFullscreen
                | SystemUiFlags.HideNavigation
                | SystemUiFlags.Fullscreen
                | SystemUiFlags.ImmersiveSticky);
        }
#pragma warning restore CS0618, CA1422
    }
}
