// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Core.GameSetup;

/// <summary>What a mod manager recorded about a mod. Everything but the name is optional.</summary>
/// <param name="Name">The mod's name in the mod manager.</param>
public sealed record ModMetadata(string Name)
{
    public int? NexusId { get; init; }

    public int? NexusFileId { get; init; }

    public string? Version { get; init; }

    public string? NewestVersion { get; init; }

    /// <summary>Where the mod was downloaded from, such as <c>Nexus</c>.</summary>
    public string? Repository { get; init; }

    /// <summary>The archive the mod was installed from.</summary>
    public string? InstallationFile { get; init; }

    /// <summary>A URL the user set in place of the Nexus page.</summary>
    public Uri? CustomUrl { get; init; }

    public string? Comments { get; init; }

    public string? Notes { get; init; }

    /// <param name="nexusGameDomain">The game's Nexus Mods domain, such as <c>skyrimspecialedition</c>.</param>
    public Uri? Url(string nexusGameDomain) =>
        CustomUrl ?? (NexusId is { } id
            ? new Uri($"https://www.nexusmods.com/{nexusGameDomain}/mods/{id.ToString(CultureInfo.InvariantCulture)}")
            : null);

    public Uri? DownloadUrl =>
        CustomUrl ?? (NexusFileId is { } id
            ? new Uri($"https://www.nexusmods.com/api/files/{id.ToString(CultureInfo.InvariantCulture)}/download")
            : null);
}
