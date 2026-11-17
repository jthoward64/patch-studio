// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Core.GameSetup;

/// <summary>What a mod manager recorded about a mod. Everything but the name is optional.</summary>
/// <param name="Name">The mod's name in the mod manager.</param>
public sealed record ModMetadata(string Name)
{
    internal const string FileName = "meta.ini";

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

    /// <summary>Reads a Mod Organizer 2 style <c>meta.ini</c> from the mod's folder, when there is one.</summary>
    internal static ModMetadata Read(string name, string modRoot)
    {
        var path = Path.Combine(modRoot, FileName);
        if (!File.Exists(path))
        {
            return new ModMetadata(name);
        }
        var ini = QtIni.Load(path);
        string? Text(string key) => ini.Get("General/" + key) is { Length: > 0 } value ? value : null;
        int? Id(string key) => int.TryParse(ini.Get(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null;

        var customUrl = string.Equals(ini.Get("General/hasCustomURL"), "true", StringComparison.OrdinalIgnoreCase)
            && Uri.TryCreate(Text("url"), UriKind.Absolute, out var url)
                ? url
                : null;
        return new ModMetadata(name)
        {
            NexusId = Id("General/modid"),
            NexusFileId = Id("installedFiles/1/fileid"),
            Version = Text("version"),
            NewestVersion = Text("newestVersion"),
            Repository = Text("repository"),
            InstallationFile = Text("installationFile"),
            CustomUrl = customUrl,
            Comments = Text("comments"),
            Notes = Text("notes"),
        };
    }
}
