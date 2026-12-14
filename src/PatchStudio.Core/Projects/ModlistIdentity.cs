// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;

namespace PatchStudio.Core.Projects;

/// <summary>Which modlist a project patches, as words that mean the same on another computer: no paths.</summary>
/// <param name="Release">The game.</param>
/// <param name="Manager">What keeps its mods.</param>
/// <param name="Profile">The mod manager's profile; null for none.</param>
/// <param name="Instance">The MO2 instance's name; null for other managers.</param>
/// <param name="DisplayName">What the user saw it called.</param>
public sealed record ModlistIdentity(GameRelease Release, ModlistManager Manager, string? Profile, string? Instance, string DisplayName)
{
    /// <param name="modlist">The modlist.</param>
    /// <param name="release">Its game.</param>
    /// <param name="displayName">What the user sees it called.</param>
    public static ModlistIdentity Of(Modlist modlist, GameRelease release, string displayName) => modlist.Source switch
    {
        Mo2Profile mo2 => new(release, ModlistManager.Mo2, mo2.Profile, InstanceName(mo2.Instance), displayName),
        AmethystProfile amethyst => new(release, ModlistManager.Amethyst, amethyst.Profile, null, displayName),
        VortexDeployment => new(release, ModlistManager.Vortex, null, null, displayName),
        _ => new(release, ModlistManager.None, null, null, displayName),
    };

    /// <summary>Whether the modlist is the one this names: the same game, manager, profile and instance.</summary>
    /// <param name="modlist">The modlist.</param>
    /// <param name="release">Its game.</param>
    public bool Names(Modlist modlist, GameRelease release) => Of(modlist, release, DisplayName) == this;

    // an instance's folder holds ModOrganizer.ini, so its name is the folder's
    private static string InstanceName(string instance) => Path.GetFileName(Path.GetDirectoryName(instance)) ?? instance;
}
