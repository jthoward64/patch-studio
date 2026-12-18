// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>What one of a run's own folders is to the program.</summary>
public enum ToolFolder
{
    /// <summary>The data folder it is shown.</summary>
    Data,

    /// <summary>The program's own folder.</summary>
    Program,

    /// <summary>Where its settings and load order are.</summary>
    Settings,

    /// <summary>Where it writes what it makes.</summary>
    Output,

    /// <summary>Where it keeps files only while it runs.</summary>
    Temp,
}
