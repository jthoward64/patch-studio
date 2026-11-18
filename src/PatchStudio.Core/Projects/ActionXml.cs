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
        ApplyRecipe a => Targeted("applyRecipe", "recipe", a.Recipe, a.Records),
        AddRule a => new XElement(Name("addRule"), RuleXml.ToXml(a.Rule)),
        RemoveRule a => new XElement(Name("removeRule"), RuleXml.ToXml(a.Rule)),
        ReplaceRule a => new XElement(Name("replaceRule"), new XElement(Name("old"), RuleXml.ToXml(a.Old)), a.New.Select(r => new XElement(Name("new"), RuleXml.ToXml(r)))),
        CreateRecord a => new XElement(Name("createRecord"), new XAttribute("type", a.RecordType), new XAttribute("record", a.Record.ToString()), new XAttribute("editorId", a.EditorId)),
        SetFlag a => Targeted("setFlag", "flag", a.Flag.ToString(), a.Records),
        IgnoreRuleFiles a => new XElement(Name("ignoreRuleFiles"), a.Files.Select(f => new XElement(Name("file"), f))),
        ApplyTrait or RemoveTrait or DismissSuggestion => throw new ArgumentException($"{action} is a gesture, recorded as rules", nameof(action)),
    };

    /// <returns>Null when the element is no action this version knows, or is incomplete.</returns>
    public static ProjectAction? FromXml(XElement e) => e.Name.LocalName switch
    {
        "applyRecipe" when Records(e) is { } records && (string?)e.Attribute("recipe") is { } recipe => new ApplyRecipe(recipe, records),
        "addRule" when RuleXml.FromXml(e) is { } rule => new AddRule(rule),
        "removeRule" when RuleXml.FromXml(e) is { } rule => new RemoveRule(rule),
        "replaceRule" when ReplaceOf(e) is { } replace => replace,
        "createRecord" when (string?)e.Attribute("type") is { Length: > 0 } type && FormKey.TryFactory((string?)e.Attribute("record"), out var record)
            && (string?)e.Attribute("editorId") is { } editorId => new CreateRecord(type, record, editorId),
        "ignoreRuleFiles" when e.Elements(Name("file")).Select(f => f.Value).ToList() is { Count: > 0 } files => new IgnoreRuleFiles(files),
        "setFlag" when Records(e) is { } records && Enum.TryParse<FlagKind>((string?)e.Attribute("flag"), out var flag) && Enum.IsDefined(flag)
            => new SetFlag(flag, records),
        _ => null,
    };

    // null when the old rule or any new one is unreadable
    private static ReplaceRule? ReplaceOf(XElement e)
    {
        var old = e.Element(Name("old")) is { } o ? RuleXml.FromXml(o) : null;
        var rules = e.Elements(Name("new")).Select(RuleXml.FromXml).ToList();
        return old is not null && rules.Count > 0 && !rules.Contains(null) ? new ReplaceRule(old, [.. rules.OfType<Contract.Rules.Rule>()]) : null;
    }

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
