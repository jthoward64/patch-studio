// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Modlists;

/// <summary>How long the modlists dialog waits for typing to stop before reading what was typed.</summary>
internal static class Settling
{
    public static TimeSpan Delay { get; } = TimeSpan.FromMilliseconds(300);
}
