// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Headless;
using Avalonia.Media;
using PatchStudio.Logging;
using ReactiveUI.Avalonia.Reactive;

[assembly: AvaloniaTestApplication(typeof(PatchStudio.Tests.TestApp))]

// ReactiveUI's main thread scheduler is static, so it must keep the dispatcher it was set up with
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]

namespace PatchStudio.Tests;

/// <summary>The app as <c>Program</c> builds it, on the headless platform.</summary>
internal static class TestApp
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder
        .Configure<App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions())
        // the headless font has no letters, and a missing one is searched for in every font each time
        .With(new FontManagerOptions
        {
            FontFallbacks = [new FontFallback { FontFamily = new FontFamily($"resm:PatchStudio.Tests.EveryCharacter.ttf?assembly={typeof(TestApp).Assembly.GetName().Name}#BareMinimum") }],
        })
        .UseReactiveUI(b => b.WithExceptionHandler(UnwatchedFailures.Handler));
}
