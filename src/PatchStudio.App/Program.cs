// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Microsoft.Extensions.Logging;
using PatchStudio.Core.Logging;
using PatchStudio.Logging;
using PatchStudio.Resources;
using PatchStudio.Settings;
using ReactiveUI.Avalonia.Reactive;

namespace PatchStudio;

internal static partial class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is [SelfCheck.Argument])
        {
            return SelfCheck.Run(Path.Combine(AppContext.BaseDirectory, "patchers"), Console.Out);
        }
        Languages.Apply(GuiSettings.Load(UserData.Default.Gui).Language);
        using var logging = LogSetup.Start(Console.Out, DebugBuild);
        var version = typeof(Program).Assembly.GetName().Version;
        var log = Log.For("PatchStudio");
        Starting(log, version);
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

#if DEBUG
    private const bool DebugBuild = true;
#else
    private const bool DebugBuild = false;
#endif

    public static AppBuilder BuildAvaloniaApp() => AppBuilder
        .Configure<App>()
        .UsePlatformDetect()
        .LogToPatchStudio()
        .UseWaylandWithFallback()
        .With(WaylandOptions())
        .With(X11Options())
        .UseReactiveUI(b => b.WithExceptionHandler(UnwatchedFailures.Handler));

    // Needs the xdg-session-management fork of Avalonia.Wayland: start from WindowSession.WaylandOptions()
    internal static WaylandPlatformOptions WaylandOptions() => new() { AppId = DesktopEntry.Id };

    internal static X11PlatformOptions X11Options() => new() { WmClass = DesktopEntry.Id };

    [LoggerMessage(Level = LogLevel.Information, Message = "Starting PatchStudio {Version}")]
    private static partial void Starting(ILogger logger, Version? version);
}
