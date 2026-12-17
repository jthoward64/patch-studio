// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Core.Modlists.ModManagers;

/// <summary>The <c>meta.ini</c> Mod Organizer 2 and Amethyst keep in each mod's folder.</summary>
internal static class MetaIni
{
    public const string FileName = "meta.ini";

    public static QtIni? Load(string modRoot) => Path.Combine(modRoot, FileName) is var path && File.Exists(path) ? QtIni.Load(path) : null;

    /// <returns>What the file records; just the name when there is no file.</returns>
    public static ModMetadata Read(string name, string modRoot) => Read(name, Load(modRoot));

    public static ModMetadata Read(string name, QtIni? ini)
    {
        if (ini is null)
        {
            return new ModMetadata(name);
        }
        string? Text(string key) => ini.Get("General/" + key) is { Length: > 0 } value ? value : null;
        int? Id(string key) => int.TryParse(ini.Get(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null;

        var customUrl = string.Equals(ini.Get("General/hasCustomURL"), "true", StringComparison.OrdinalIgnoreCase)
            && Uri.TryCreate(Text("url"), UriKind.Absolute, out var url)
                ? url
                : null;
        return new ModMetadata(name)
        {
            NexusId = Id("General/modid"),
            Version = Text("version"),
            CustomUrl = customUrl,
        };
    }
}
