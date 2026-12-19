// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.Games;

/// <summary>Where a script extender's plugin version data keeps each field, as byte offsets, and how its loader numbers its own version.</summary>
/// <param name="Size">The version data's size.</param>
/// <param name="Independence">How the plugin finds the game's code.</param>
/// <param name="ExtendedIndependence">How the plugin uses the game's structures.</param>
/// <param name="Versions">The game versions it lists, sixteen ending at the first zero.</param>
/// <param name="Minimum">The oldest script extender it needs.</param>
/// <param name="ReservedBreaking">F4SE's breaking-change field; null for SKSE, which has none.</param>
/// <param name="LoaderVersion">The extender's version from its loader's file version; null when the loader's numbering is not one it uses.</param>
internal sealed record ExtenderLayout(int Size, int Independence, int ExtendedIndependence, int Versions, int Minimum, int? ReservedBreaking, Func<Version, Version?> LoaderVersion)
{
    public static ExtenderLayout Skse { get; } = new(0x350, 0x308, 0x304, 0x30C, 0x34C, null, Skse2);

    public static ExtenderLayout F4se { get; } = new(0x45C, 0x208, 0x20C, 0x210, 0x250, 0x258, v => v.Major == 0 ? v : null);

    // skse64_loader.exe numbers itself 0.2.2.6 for SKSE 2.2.6
    private static Version? Skse2(Version loader)
    {
        var version = loader.Major == 0 ? new Version(loader.Minor, Math.Max(loader.Build, 0), Math.Max(loader.Revision, 0), 0) : loader;
        return version.Major is 2 or 3 ? version : null;
    }
}
