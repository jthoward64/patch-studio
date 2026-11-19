// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Xml.Linq;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using static PatchStudio.Core.Projects.ChangeXml;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>A project's own rules as project file elements: the filter, then the changes in order.</summary>
internal static class RuleXml
{
    /// <summary>The rule's content, for an action element to hold: where it came from, if anywhere, then its filter and changes.</summary>
    public static IEnumerable<XObject> ToXml(Rule rule) =>
    [
        .. rule.Source is { } source ? [new XAttribute("source", source.Path), new XAttribute("line", source.Line)] : Array.Empty<XObject>(),
        Filter(rule.Filter),
        new XElement(Name("changes"), rule.Changes.Select(ChangeXml.ToXml)),
    ];

    /// <summary>The rule an action element holds.</summary>
    /// <returns>Null when its filter or a change is none this version knows, or is incomplete.</returns>
    public static Rule? FromXml(XElement action)
    {
        var elements = action.Elements().ToList();
        if (elements is not [var filterElement, var changesElement] || changesElement.Name != Name("changes") || FilterOf(filterElement) is not { } filter)
        {
            return null;
        }
        var changes = changesElement.Elements().Select(ChangeXml.FromXml).ToList();
        var source = (string?)action.Attribute("source") is { Length: > 0 } path && int.TryParse((string?)action.Attribute("line"), CultureInfo.InvariantCulture, out var line)
            ? new RuleSource(path, line)
            : null;
        return changes.Count > 0 && !changes.Contains(null) ? new Rule(filter, [.. changes.OfType<Contract.Edits.Change>()], source) : null;
    }

    private static XElement Filter(RuleFilter filter) => filter switch
    {
        AllOf all => new XElement(Name("allOf"), all.Filters.Select(Filter)),
        AnyOf any => new XElement(Name("anyOf"), any.Filters.Select(Filter)),
        Negated negated => new XElement(Name("not"), Filter(negated.Filter)),
        RecordTypeIs type => Element("recordType", ("type", type.RecordType)),
        FormIs form => Element("form", ("form", form.Form.ToString())),
        DefinedIn plugin => Element("definedIn", ("plugin", plugin.Plugin), ("case", plugin.Case.ToString())),
        IsDeleted => Element("deleted"),
        HasKeyword keyword => Keyword("hasKeyword", keyword.Keyword),
        EffectHasKeyword keyword => Keyword("effectHasKeyword", keyword.Keyword),
        TextMatches text => Element("text", ("source", text.Source.ToString()), ("match", text.Match.ToString()), ("text", text.Text), ("case", text.Case.ToString())),
        InRange range => Element(
            "inRange", [("field", range.Field.ToString()), .. Number("min", range.Min), .. Number("max", range.Max)]),
        HasBipedSlot slot => Element("bipedSlot", ("slot", slot.Slot.ToString(CultureInfo.InvariantCulture))),
        InList list => Element("inList", ("list", list.List.ToString()), ("form", list.Form.ToString())),
        LinksTo links => Element("linksTo", ("link", links.Link.ToString()), ("form", links.Form.ToString())),
        TraitIs trait => Element("trait", ("trait", trait.Trait.ToString()), ("value", trait.Value)),
        Chance chance => Element("chance", ("percent", chance.Percent.ToString("R", CultureInfo.InvariantCulture))),
        FrameworkFilter framework => Element("frameworkFilter", ("framework", framework.Framework), ("key", framework.Key), ("value", framework.Value)),
        LinkedRecord linked => new XElement(
            Name("linked"), new XAttribute("link", linked.Link.ToString()), new XAttribute("type", linked.RecordType), Filter(linked.Filter)),
    };

    private static RuleFilter? FilterOf(XElement e) => e.Name.LocalName switch
    {
        "allOf" when Children(e) is { } filters => new AllOf(filters),
        "anyOf" when Children(e) is { } filters => new AnyOf(filters),
        "not" when Children(e) is [var filter] => new Negated(filter),
        "recordType" when Text(e, "type") is { Length: > 0 } type => new RecordTypeIs(type),
        "form" when Form(e, "form") is { } form => new FormIs(form),
        "definedIn" when Text(e, "plugin") is { Length: > 0 } plugin && Enum.TryParse<TextCase>(Text(e, "case"), out var textCase) => new DefinedIn(plugin, textCase),
        "deleted" => new IsDeleted(),
        "hasKeyword" when KeywordOf(e) is { } keyword => new HasKeyword(keyword),
        "effectHasKeyword" when KeywordOf(e) is { } keyword => new EffectHasKeyword(keyword),
        "text" when Enum.TryParse<TextSource>(Text(e, "source"), out var source) && Enum.TryParse<TextMatch>(Text(e, "match"), out var match)
            && Text(e, "text") is { } text && Enum.TryParse<TextCase>(Text(e, "case"), out var textCase) => new TextMatches(source, match, text, textCase),
        "inRange" when Enum.TryParse<RecordField>(Text(e, "field"), out var field) && Bound(e, "min") is var (minRead, min) && minRead
            && Bound(e, "max") is var (maxRead, max) && maxRead => new InRange(field, min, max),
        "bipedSlot" when int.TryParse(Text(e, "slot"), CultureInfo.InvariantCulture, out var slot) => new HasBipedSlot(slot),
        "linksTo" when Enum.TryParse<RecordLink>(Text(e, "link"), out var linkTo) && Form(e, "form") is { } linked => new LinksTo(linkTo, linked),
        "inList" when Enum.TryParse<RecordList>(Text(e, "list"), out var list) && Form(e, "form") is { } form => new InList(list, form),
        "trait" when Enum.TryParse<RecordTrait>(Text(e, "trait"), out var trait) && Text(e, "value") is { } value => new TraitIs(trait, value),
        "chance" when double.TryParse(Text(e, "percent"), NumberStyles.Float, CultureInfo.InvariantCulture, out var percent) => new Chance(percent),
        "frameworkFilter" when Text(e, "framework") is { } framework && Text(e, "key") is { } key && Text(e, "value") is { } value =>
            new FrameworkFilter(framework, key, value),
        "linked" when Enum.TryParse<RecordLink>(Text(e, "link"), out var link) && Text(e, "type") is { Length: > 0 } type && Children(e) is [var filter] =>
            new LinkedRecord(link, type, filter),
        _ => null,
    };

    // null when any child is no filter this version knows
    private static List<RuleFilter>? Children(XElement e)
    {
        var filters = e.Elements().Select(FilterOf).ToList();
        return filters.Contains(null) ? null : [.. filters.OfType<RuleFilter>()];
    }

    private static IEnumerable<(string, string)> Number(string name, double? value) =>
        value is { } v ? [(name, v.ToString("R", CultureInfo.InvariantCulture))] : [];

    // an absent bound is no bound; one that is not a number is unreadable
    private static (bool Read, double? Value) Bound(XElement e, string attribute) => Text(e, attribute) switch
    {
        null => (true, null),
        var text when double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) => (true, value),
        _ => (false, null),
    };
}
