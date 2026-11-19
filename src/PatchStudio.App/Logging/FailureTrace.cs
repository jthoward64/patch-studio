// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Threading;
using PatchStudio.Core.Logging;

namespace PatchStudio.Logging;

/// <summary>Logs failures nothing handles: on the UI thread, ReactiveUI's own among them, on any other thread, and in tasks nothing waits for; handling them is left as it was.</summary>
internal static class FailureTrace
{
    public static void Register()
    {
        Dispatcher.UIThread.UnhandledException += (_, e) => Log.For(FailureLog.Category).UnhandledOnUi(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.For(FailureLog.Category).Unhandled(e.IsTerminating, e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) => Log.For(FailureLog.Category).Unobserved(e.Exception);
    }
}
