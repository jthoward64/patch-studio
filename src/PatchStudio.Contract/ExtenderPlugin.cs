// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection.PortableExecutable;

namespace PatchStudio.Contract;

/// <summary>A DLL in the script extender's plugin folder as its headers and exports describe it, read without loading it.</summary>
/// <param name="Name">Its file name.</param>
/// <param name="Machine">The processor it is built for.</param>
/// <param name="Built">The build time its header gives; some linkers write a hash there instead.</param>
/// <param name="HasQuery">Whether it exports the query function the extender calls before game version 1.6, such as <c>SKSEPlugin_Query</c>.</param>
/// <param name="VersionData">What it declares through the version export, such as <c>SKSEPlugin_Version</c>; null when it exports none.</param>
public sealed record ExtenderPlugin(string Name, Machine Machine, DateTimeOffset Built, bool HasQuery, ExtenderVersionData? VersionData);

/// <summary>Which game versions a script extender plugin declares it works with.</summary>
/// <param name="Independence">How it finds the game's code: SKSE's <c>versionIndependence</c>, F4SE's <c>addressIndependence</c>.</param>
/// <param name="ExtendedIndependence">More of the same: SKSE's <c>versionIndependenceEx</c> (no game structures used, the new Address Library), F4SE's <c>structureIndependence</c>.</param>
/// <param name="CompatibleVersions">The game versions it lists.</param>
/// <param name="MinimumExtender">The oldest script extender it needs; null when it names none.</param>
/// <param name="ReservedBreaking">F4SE's <c>reservedBreaking</c>, set by plugins built for a future breaking change; 0 for SKSE.</param>
public sealed record ExtenderVersionData(uint Independence, uint ExtendedIndependence, IReadOnlyList<Version> CompatibleVersions, Version? MinimumExtender, uint ReservedBreaking)
{
    /// <summary>The plugin's own version.</summary>
    public Version? Plugin { get; init; }
}
