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
        ApplyTrait a => Targeted("applyTrait", "trait", a.Trait, a.Records, a.Recipe is null ? [] : [new XAttribute("recipe", a.Recipe)]),
        RemoveTrait a => Targeted("removeTrait", "trait", a.Trait, a.Records),
        ApplyRecipe a => Targeted("applyRecipe", "recipe", a.Recipe, a.Records),
        AddRule a => new XElement(Name("addRule"), RuleXml.ToXml(a.Rule)),
        RemoveRule a => new XElement(Name("removeRule"), RuleXml.ToXml(a.Rule)),
        CreateRecord a => new XElement(Name("createRecord"), new XAttribute("type", a.RecordType), new XAttribute("record", a.Record.ToString()), new XAttribute("editorId", a.EditorId)),
        DismissSuggestion a => Targeted("dismiss", "recipe", a.Recipe, a.Records, new XAttribute("trait", a.Trait)),
        SetFlag a => Targeted("setFlag", "flag", a.Flag.ToString(), a.Records),
    };

    /// <returns>Null when the element is no action this version knows, or is incomplete.</returns>
    public static ProjectAction? FromXml(XElement e) => e.Name.LocalName switch
    {
        "applyTrait" when Records(e) is { } records && (string?)e.Attribute("trait") is { } trait => new ApplyTrait(trait, records, (string?)e.Attribute("recipe")),
        "removeTrait" when Records(e) is { } records && (string?)e.Attribute("trait") is { } trait => new RemoveTrait(trait, records),
        "applyRecipe" when Records(e) is { } records && (string?)e.Attribute("recipe") is { } recipe => new ApplyRecipe(recipe, records),
        "addRule" when RuleXml.FromXml(e) is { } rule => new AddRule(rule),
        "removeRule" when RuleXml.FromXml(e) is { } rule => new RemoveRule(rule),
        "createRecord" when (string?)e.Attribute("type") is { Length: > 0 } type && FormKey.TryFactory((string?)e.Attribute("record"), out var record)
            && (string?)e.Attribute("editorId") is { } editorId => new CreateRecord(type, record, editorId),
        "dismiss" when Records(e) is { } records && (string?)e.Attribute("recipe") is { } recipe && (string?)e.Attribute("trait") is { } trait
            => new DismissSuggestion(recipe, trait, records),
        "setFlag" when Records(e) is { } records && Enum.TryParse<FlagKind>((string?)e.Attribute("flag"), out var flag) && Enum.IsDefined(flag)
            => new SetFlag(flag, records),
        _ => null,
    };

    private static XElement Targeted(string name, string attribute, string value, IEnumerable<FormKey> records, params XAttribute[] more) =>
        new(Name(name), new XAttribute(attribute, value), more, records.Select(r => new XElement(Name("record"), r.ToString())));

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
