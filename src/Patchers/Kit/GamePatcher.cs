// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>A patcher for the games it names, which does not open for another game's modlist.</summary>
/// <param name="id">Its <see cref="PatcherManifest.Id"/>.</param>
/// <param name="name">What the user sees.</param>
/// <param name="games">The games it is for.</param>
public abstract class GamePatcher(string id, string name, params GameCategory[] games) : IPatcher
{
    /// <summary>A patcher for a runtime framework, named as the framework is.</summary>
    /// <param name="framework">The framework.</param>
    /// <param name="games">The games it is for.</param>
    protected GamePatcher(FrameworkIdentity framework, params GameCategory[] games)
        : this(framework.Id, framework.Name, games)
    {
    }

    /// <inheritdoc/>
    public PatcherManifest Manifest { get; } = new(id, name, new Version(1, 0), HostContract.Version);

    /// <inheritdoc/>
    public virtual RuleFilePlaces? RuleFilePlaces => null;

    /// <inheritdoc/>
    public PatcherOpening Open(IModlistContext modlist, ILogger log)
    {
        ArgumentNullException.ThrowIfNull(modlist);
        return games.Contains(modlist.Release.ToCategory()) ? OpenFor(modlist, log) : Openings.OnlyFor(games);
    }

    /// <summary>What the patcher offers for a modlist of one of its games.</summary>
    /// <param name="modlist">The modlist.</param>
    /// <param name="log">Where the patcher logs.</param>
    protected abstract PatcherOpening OpenFor(IModlistContext modlist, ILogger log);
}
