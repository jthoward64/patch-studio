// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.DynDolod;

/// <summary>What a run of DynDOLOD or xLODGen gave; its files are in the mod, and count once the layer takes the step.</summary>
/// <param name="Step">What the layer holds from now on.</param>
/// <param name="Files">How many files the mod has from it.</param>
/// <param name="LeftOut">The mods they were not shown, as they hold earlier output.</param>
/// <param name="Messages">Errors and warnings along the way, in their own words.</param>
public sealed record LodOutcome(GeneratedStep Step, int Files, IReadOnlyList<string> LeftOut, IReadOnlyList<string> Messages)
{
    /// <summary>What was wrong with plugins, in the generator's words.</summary>
    public IReadOnlyList<string> Unread { get; init; } = [];

    /// <summary>The trees it could not draw.</summary>
    public IReadOnlyList<string> Undrawn { get; init; } = [];

    /// <summary>The worlds it was to make something for and could not.</summary>
    public IReadOnlyList<string> Skipped { get; init; } = [];

    /// <summary>The worlds whose terrain is not whole.</summary>
    public IReadOnlyList<BareTerrain> Bare { get; init; } = [];

    /// <summary>The textures of objects that are not installed, by path in the data folder; the parts using them are left out.</summary>
    public IReadOnlyList<string> Missing { get; init; } = [];

    /// <summary>The page DynDOLOD wrote of its messages, kept with the layer until its next run; null when it wrote none.</summary>
    public string? Summary { get; init; }

    /// <summary>When TexGen made what was used again, and wrote its messages among these; null when it ran this time.</summary>
    public DateTimeOffset? TexturesFrom { get; init; }
}
