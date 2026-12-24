// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Headless;
using PatchStudio.Logging;
using ReactiveUI.Avalonia.Reactive;

[assembly: AvaloniaTestApplication(typeof(PatchStudio.Responsiveness.Tests.TestApp))]

// ReactiveUI's main thread scheduler is static, so it must keep the dispatcher it was set up with
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]

namespace PatchStudio.Responsiveness.Tests;

/// <summary>The app as <c>Program</c> builds it, on the headless platform, drawn and with text shaped by Skia as on screen.</summary>
internal static class TestApp
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder
        .Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
        .UseReactiveUI(b => b.WithExceptionHandler(UnwatchedFailures.Handler));
}
