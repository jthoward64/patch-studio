// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>A run's inputs as its content file keeps them.</summary>
internal static class RunInputsXml
{
    /// <returns>Null for a run that recorded none.</returns>
    public static XElement? ToXml(RunInputs inputs) =>
        inputs.Below is null && inputs.Settings is null && inputs.Files.Count == 0 && inputs.Listings.Count == 0 && inputs.Asked.Count == 0
            ? null
            : new XElement(
                Name("inputs"),
                inputs.Below is { } below
                    ? new object?[]
                    {
                        below.Types is { } types ? new XAttribute("types", string.Join(',', types.Order(StringComparer.Ordinal))) : null,
                        new XAttribute("plugins", below.Plugins),
                        new XAttribute("frameworks", below.Frameworks),
                        new XAttribute("below", below.Layers),
                    }
                    : null,
                inputs.OverLayers ? new XAttribute("overLayers", true) : null,
                inputs.Settings is { } settings ? new XAttribute("settings", settings) : null,
                inputs.Files.OrderBy(f => f.Key, StringComparer.OrdinalIgnoreCase).Select(f => new XElement(Name("file"), new XAttribute("path", f.Key), new XAttribute("print", f.Value))),
                inputs.Listings.OrderBy(f => f.Key, StringComparer.OrdinalIgnoreCase).Select(f => new XElement(Name("listing"), new XAttribute("folder", f.Key), new XAttribute("print", f.Value))),
                inputs.Asked.Select(a => a.ToString()).Order(StringComparer.Ordinal).Select(a => new XElement(Name("asked"), new XAttribute("record", a))));

    public static RunInputs FromXml(XElement inputs)
    {
        var asked = new HashSet<FormKey>();
        foreach (var a in inputs.Elements(Name("asked")))
        {
            if (FormKey.TryFactory((string?)a.Attribute("record"), out var record))
            {
                asked.Add(record);
            }
        }
        var below = ((string?)inputs.Attribute("plugins"), (string?)inputs.Attribute("frameworks"), (string?)inputs.Attribute("below")) is ({ } plugins, { } frameworks, { } layers)
            ? new BelowInputs(
                (string?)inputs.Attribute("types") is { } types ? types.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal) : null, plugins, frameworks, layers)
            : null;
        return new RunInputs(
            below,
            inputs.Elements(Name("file")).ToDictionary(f => (string)f.Attribute("path")!, f => (string?)f.Attribute("print") ?? "", StringComparer.OrdinalIgnoreCase),
            inputs.Elements(Name("listing")).ToDictionary(f => (string)f.Attribute("folder")!, f => (string?)f.Attribute("print") ?? "", StringComparer.OrdinalIgnoreCase),
            asked)
        {
            OverLayers = (bool?)inputs.Attribute("overLayers") ?? false,
            Settings = (string?)inputs.Attribute("settings"),
        };
    }
}
