using Avalonia;
using System;

namespace EveOPreview.Mac;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            // Run as an accessory app (no Dock icon or menu bar). macOS only lets an
            // accessory app's windows appear over another app's full-screen Space, so
            // this is what keeps thumbnails visible over full-screen EVE clients.
            // TEST BUILD: there is no menu-bar icon yet, so keep the main window open.
            .With(new MacOSPlatformOptions { ShowInDock = false })
            .WithInterFont()
            .LogToTrace();
}
