// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class ActionXml
{
    public static XElement ToXml(ProjectAction action) => action switch
    {
        ApplyTrait a => Targeted("applyTrait", "trait", a.Trait, a.Records),
        RemoveTrait a => Targeted("removeTrait", "trait", a.Trait, a.Records),
        ApplyRecipe a => Targeted("applyRecipe", "recipe", a.Recipe, a.Records),
        AddManualEdit a => new XElement(Name("addEdit"), EditXml.ToXml(a.Edit)),
        RemoveManualEdit a => new XElement(Name("removeEdit"), EditXml.ToXml(a.Edit)),
    };

    /// <returns>Null when the element is no action this version knows, or is incomplete.</returns>
    public static ProjectAction? FromXml(XElement e) => e.Name.LocalName switch
    {
        "applyTrait" when Records(e) is { } records && (string?)e.Attribute("trait") is { } trait => new ApplyTrait(trait, records),
        "removeTrait" when Records(e) is { } records && (string?)e.Attribute("trait") is { } trait => new RemoveTrait(trait, records),
        "applyRecipe" when Records(e) is { } records && (string?)e.Attribute("recipe") is { } recipe => new ApplyRecipe(recipe, records),
        "addEdit" when e.Elements().FirstOrDefault() is { } inner && EditXml.FromXml(inner) is { } edit => new AddManualEdit(edit),
        "removeEdit" when e.Elements().FirstOrDefault() is { } inner && EditXml.FromXml(inner) is { } edit => new RemoveManualEdit(edit),
        _ => null,
    };

    private static XElement Targeted(string name, string attribute, string value, IEnumerable<FormKey> records) =>
        new(Name(name), new XAttribute(attribute, value), records.Select(r => new XElement(Name("record"), r.ToString())));

    // null when any record is not a form key
    private static List<FormKey>? Records(XElement e)
    {
        var records = new List<FormKey>();
        foreach (var record in e.Elements(Name("record")))
        {
            if (!FormKey.TryFactory(record.Value, out var key))
            {
                return null;
            }
            records.Add(key);
        }
        return records;
    }
}
