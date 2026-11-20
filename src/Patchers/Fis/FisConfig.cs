// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis;

/// <summary>FIS's tags, colours and categories, with its addons, as FallUI loads them at the player's MCM settings.</summary>
/// <param name="Tags">Every tag, merged.</param>
/// <param name="Colors">Every named colour, merged.</param>
/// <param name="Categories">The taggroups and container tabs, merged.</param>
/// <param name="Names">Translates taggroup and tab names.</param>
/// <param name="Colored">Whether the Icon Library colours icons; when not, every icon takes the HUD colour.</param>
/// <param name="TagPattern">Finds a tag at the start of a name.</param>
internal sealed record FisConfig(FisTags Tags, FisColors Colors, FisCategories Categories, FisTranslations Names, bool Colored, FisTagPattern TagPattern)
{
    public const string ConfigPath = "Interface/ItemSorter/FIS (FallUI Item Sorter).xml";

    private readonly ConcurrentDictionary<string, FisName> _parsed = new(StringComparer.Ordinal);

    /// <summary>A name split into the tags FallUI reads and the rest; each name is read once.</summary>
    public FisName Parse(string name) => _parsed.GetOrAdd(name, static (n, config) => FisName.Parse(n, config.TagPattern, config.Tags), this);

    /// <param name="modlist">The modlist.</param>
    /// <param name="log">Where files left out are logged.</param>
    /// <returns>Null when FIS is not installed.</returns>
    /// <exception cref="System.Xml.XmlException">FIS's own file is not XML.</exception>
    public static FisConfig? Load(IModlistContext modlist, ILogger log)
    {
        if (FisXml.Load(modlist, ConfigPath) is not { } main)
        {
            return null;
        }
        var mcm = new FisMcm(modlist);
        var colored = mcm.Get("FallUIIconLibrary", "MainSettings", "bIconsColored") != "0";
        var uses = main.Elements("uses").ToList();

        var configurations = new List<XElement> { main };
        if (colored && FisXml.Read(modlist, "Interface/ItemSorter/ColorSets/" + (mcm.Get("FallUIIconLibrary", "MainSettings", "sIconsColorSet") ?? "Default.xml"), log) is { } colorSet)
        {
            configurations.Add(colorSet);
        }
        configurations.AddRange(Variations(main, mcm).Select(p => FisXml.Read(modlist, p, log)).OfType<XElement>());
        configurations.AddRange(Addons(modlist, uses, "tagConfigurationAddons", log));

        var tags = new FisTags();
        var colors = new FisColors();
        foreach (var configuration in configurations)
        {
            if (colored)
            {
                colors.Read(configuration);
            }
            tags.Read(configuration);
        }

        var categories = new FisCategories(mcm);
        var categoriesUse = uses.Elements("tagCategories").FirstOrDefault();
        if ((string?)categoriesUse?.Attribute("path") is { Length: > 0 } path && FisXml.Read(modlist, "Interface/" + path, log) is { } mainCategories)
        {
            categories.Read(mainCategories);
        }
        foreach (var addon in Addons(modlist, uses, "tagCategoriesAddons", log))
        {
            categories.Read(addon);
        }
        categories.Place(tags.LateGroups);

        return new FisConfig(
            tags,
            colors,
            categories,
            new FisTranslations(modlist, (string?)categoriesUse?.Attribute("translation")),
            colored,
            FisTagPattern.For(Wrapper(configurations), mcm, log));
    }

    // the last <config> setting a wrapper or subtitle marker sets tag detection for every file
    private static string? Wrapper(IEnumerable<XElement> configurations) =>
        configurations.SelectMany(c => c.Elements("config"))
            .LastOrDefault(c => !string.IsNullOrEmpty((string?)c.Attribute("tagWrapper")) || !string.IsNullOrEmpty((string?)c.Attribute("subtitleMarker")))
            ?.Attribute("tagWrapper")?.Value;

    private static IEnumerable<string> Variations(XElement main, FisMcm mcm)
    {
        foreach (var variations in main.Elements("variations"))
        {
            foreach (var variation in variations.Elements("variation"))
            {
                string? Attr(string name) => (string?)variation.Attribute(name) is { Length: > 0 } own ? own : (string?)variations.Attribute(name);
                if (mcm.Get(Attr("modName") ?? "", Attr("iniSection") ?? "", Attr("iniKey") ?? "") is { Length: > 0 } value)
                {
                    yield return "Interface/" + Attr("baseXmlPath") + value;
                }
            }
        }
    }

    private static IEnumerable<XElement> Addons(IModlistContext modlist, IEnumerable<XElement> uses, string element, ILogger log) =>
        uses.Elements(element)
            .Select(u => (string?)u.Attribute("directory"))
            .OfType<string>()
            .SelectMany(d => FisXml.Addons(modlist, d))
            .Select(p => FisXml.Read(modlist, p, log))
            .OfType<XElement>();
}
