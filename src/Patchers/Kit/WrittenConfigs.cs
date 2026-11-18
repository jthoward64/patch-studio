// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>What every config file PatchStudio writes shares.</summary>
public static class WrittenConfigs
{
    /// <summary>The first line's comment text, after the format's comment mark.</summary>
    public const string Header = "Written by PatchStudio";

    /// <summary>The most forms one distribution line lists before another starts.</summary>
    public const int FormsPerLine = 100;
}
