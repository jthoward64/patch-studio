// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Headless;
using PatchStudio.Logging;
using ReactiveUI.Avalonia.Reactive;

[assembly: AvaloniaTestApplication(typeof(PatchStudio.Screenshot.Tests.TestApp))]

// ReactiveUI's main thread scheduler is static, so it must keep the dispatcher it was set up with
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]

namespace PatchStudio.Screenshot.Tests;

/// <summary>The app as <c>Program</c> builds it, on the headless platform, drawn with Skia so frames can be captured.</summary>
internal static class TestApp
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder
        .Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
        .UseReactiveUI(b => b.WithExceptionHandler(UnwatchedFailures.Handler));
}
