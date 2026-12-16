// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Contract;

/// <summary>Entry point of a patcher assembly. Implementations need a public parameterless constructor.</summary>
public interface IPatcher
{
    /// <summary>Identity and compatibility of this patcher.</summary>
    PatcherManifest Manifest { get; }

    /// <summary>Where its runtime layers read rule files, known without opening it; null when it reads none a user could pick.</summary>
    RuleFilePlaces? RuleFilePlaces => null;

    /// <summary>What the patcher offers for one modlist.</summary>
    /// <param name="modlist">The modlist.</param>
    /// <param name="log">Where the patcher logs, under its own category.</param>
    /// <returns>Its session, or why it does not apply: another game, or the mod it targets is not loaded.</returns>
    PatcherOpening Open(IModlistContext modlist, ILogger log);
}
