// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda;
using PatchStudio.Core.Modlists.Sources;

namespace PatchStudio.Core.Modlists.Storage;

internal static class ModlistSourceXml
{
    public static XElement ToXml(ModlistSource source) => source switch
    {
        Mo2Profile s => Element("mo2", ("instance", s.Instance), ("profile", s.Profile)),
        AmethystProfile s => Element(
            "amethyst", ("stagingDirectory", s.StagingDirectory), ("profile", s.Profile), ("configDirectory", s.ConfigDirectory)),
        VortexDeployment s => Element(
            "vortex",
            ("release", s.Release.ToString()),
            ("gameDirectory", s.GameDirectory),
            ("pluginsFile", s.PluginsFile),
            ("winePrefix", s.WinePrefix),
            ("iniDirectory", s.IniDirectory)),
        GameDataFolder s => Element(
            "gameData",
            ("release", s.Release.ToString()),
            ("gameDirectory", s.GameDirectory),
            ("pluginsFile", s.PluginsFile),
            ("iniDirectory", s.IniDirectory)),
    };

    /// <returns>Null when the element is no source this version knows.</returns>
    public static ModlistSource? FromXml(XElement e) => e.Name.Namespace != ModlistXml.Namespace ? null : e.Name.LocalName switch
    {
        "mo2" when Get(e, "instance") is { } instance && Get(e, "profile") is { } profile => new Mo2Profile(instance, profile),
        "amethyst" when Get(e, "stagingDirectory") is { } staging && Get(e, "profile") is { } profile =>
            new AmethystProfile(staging, profile, Get(e, "configDirectory")),
        "vortex" when Release(e) is { } release && Get(e, "gameDirectory") is { } game && Get(e, "pluginsFile") is { } plugins =>
            new VortexDeployment(release, game, plugins, Get(e, "winePrefix"), Get(e, "iniDirectory")),
        "gameData" when Release(e) is { } release && Get(e, "gameDirectory") is { } game && Get(e, "pluginsFile") is { } plugins =>
            new GameDataFolder(release, game, plugins, Get(e, "iniDirectory")),
        _ => null,
    };

    private static XElement Element(string name, params (string Name, string? Value)[] attributes) =>
        new(ModlistXml.Namespace + name, attributes.Where(a => a.Value is not null).Select(a => new XAttribute(a.Name, a.Value!)));

    private static string? Get(XElement e, string attribute) => (string?)e.Attribute(attribute);

    private static GameRelease? Release(XElement e) =>
        Enum.TryParse<GameRelease>(Get(e, "release"), out var release) && Enum.IsDefined(release) ? release : null;
}
