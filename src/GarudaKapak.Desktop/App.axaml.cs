using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GarudaKapak.Desktop.Views;

namespace GarudaKapak.Desktop;

public sealed partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var win = new MainWindow();
            desktop.MainWindow = win;

            if (Program.CaptureScreenshotsMode)
            {
                win.Opened += async (_, _) =>
                {
                    await win.RunAutomatedUiScreenshotCaptureAsync(Program.ScreenshotOutputDir);
                    desktop.Shutdown();
                };
            }
        }
        base.OnFrameworkInitializationCompleted();
    }
}
