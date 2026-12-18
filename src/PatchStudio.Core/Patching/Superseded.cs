// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>Something the modlist still has active that a layer stands in for, so the game applies it as well.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Name">A mod's name, a plugin's file name or a file's data path.</param>
/// <param name="Reason">Why the layer stands in for it.</param>
public sealed record Superseded(SupersededKind Kind, string Name, SupersededReason Reason)
{
    /// <summary>The mod installing it, or the archive holding it; null for a mod itself and for what no mod installs.</summary>
    public string? Mod { get; init; }

    /// <summary>Patchers whose output it also holds that the project has no layer for, by name; empty for most.</summary>
    public IReadOnlyList<string> Lacking { get; init; } = [];
}
