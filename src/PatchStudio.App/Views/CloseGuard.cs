// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;

namespace PatchStudio.Views;

/// <summary>Keeps a window with changes open until the user has kept or dropped them.</summary>
internal static class CloseGuard
{
    /// <param name="window">The window.</param>
    /// <param name="changed">Whether it holds changes.</param>
    /// <param name="resolve">Asks what to do with them; false to stay open.</param>
    public static void Attach(Window window, Func<bool> changed, Func<Task<bool>> resolve)
    {
        var resolved = false;
        // a closing window cannot wait, so cancel, ask, then close again
        window.Closing += async (_, e) =>
        {
            if (resolved || !changed())
            {
                return;
            }
            e.Cancel = true;
            if (await resolve().ConfigureAwait(true))
            {
                resolved = true;
                window.Close();
            }
        };
    }
}
