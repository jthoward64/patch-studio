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
        inputs.Asked.Count == 0 && inputs.Files.Count == 0 && inputs.LoadOrder is null
            ? null
            : new XElement(
                Name("inputs"),
                inputs.LoadOrder is { } order ? new XAttribute("loadOrder", order) : null,
                inputs.Forms.OrderBy(f => f.Key.ToString(), StringComparer.Ordinal).Select(f => new XElement(Name("form"), new XAttribute("key", f.Key.ToString()), new XAttribute("print", f.Value))),
                inputs.Files.OrderBy(f => f.Key, StringComparer.OrdinalIgnoreCase).Select(f => new XElement(Name("file"), new XAttribute("path", f.Key), new XAttribute("print", f.Value))),
                inputs.Listings.OrderBy(f => f.Key, StringComparer.OrdinalIgnoreCase).Select(f => new XElement(Name("listing"), new XAttribute("folder", f.Key), new XAttribute("print", f.Value))),
                inputs.Asked.OrderBy(a => a.Key.ToString(), StringComparer.Ordinal).Select(a => new XElement(
                    Name("asked"),
                    new XAttribute("record", a.Key.ToString()),
                    a.Value.LoadOrder ? new XAttribute("loadOrder", true) : null,
                    a.Value.Forms.Select(f => new XElement(Name("reads"), new XAttribute("form", f.ToString()))),
                    a.Value.Files.Select(f => new XElement(Name("reads"), new XAttribute("file", f))),
                    a.Value.Listings.Select(f => new XElement(Name("reads"), new XAttribute("listing", f))))));

    public static RunInputs FromXml(XElement inputs)
    {
        var forms = new Dictionary<FormKey, string>();
        foreach (var form in inputs.Elements(Name("form")))
        {
            if (FormKey.TryFactory((string?)form.Attribute("key"), out var key))
            {
                forms[key] = (string?)form.Attribute("print") ?? "";
            }
        }
        var asked = new Dictionary<FormKey, AskedInputs>();
        foreach (var a in inputs.Elements(Name("asked")))
        {
            if (!FormKey.TryFactory((string?)a.Attribute("record"), out var record))
            {
                continue;
            }
            var reads = a.Elements(Name("reads")).ToList();
            asked[record] = new AskedInputs(
                [.. reads.Select(r => (string?)r.Attribute("form")).Where(f => f is not null).Select(f => FormKey.TryFactory(f, out var k) ? k : (FormKey?)null).OfType<FormKey>()],
                [.. reads.Select(r => (string?)r.Attribute("file")).OfType<string>()],
                [.. reads.Select(r => (string?)r.Attribute("listing")).OfType<string>()],
                (bool?)a.Attribute("loadOrder") ?? false);
        }
        return new RunInputs(
            forms,
            inputs.Elements(Name("file")).ToDictionary(f => (string)f.Attribute("path")!, f => (string?)f.Attribute("print") ?? "", StringComparer.OrdinalIgnoreCase),
            inputs.Elements(Name("listing")).ToDictionary(f => (string)f.Attribute("folder")!, f => (string?)f.Attribute("print") ?? "", StringComparer.OrdinalIgnoreCase),
            (string?)inputs.Attribute("loadOrder"),
            asked);
    }
}
