// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Logging;

/// <summary>Starts logging what happens in the app beyond what its code logs itself.</summary>
internal static class AppLogging
{
    private static bool _started;

    /// <summary>Once per process, as what it hooks outlives every window.</summary>
    public static void Start()
    {
        if (_started)
        {
            return;
        }
        _started = true;
        UiTrace.Register();
        FailureTrace.Register();
    }
}
