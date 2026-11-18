// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Flm;

/// <summary>Parses FLM's lines into entries, deciding their filters; a line FLM drops gives none.</summary>
/// <param name="modlist">Which plugins are loaded.</param>
/// <param name="filters">Named filters FLM has read, by lower-case name, with whether each is met.</param>
/// <param name="problems">Where lines not reproduced, or reproduced only in part, are told.</param>
internal sealed class FlmLineParser(IModlistContext modlist, IReadOnlyDictionary<string, bool> filters, ProblemLog problems)
{
    private static readonly Dictionary<string, (FlmApply Apply, string EditorId)> Singles = new(StringComparer.Ordinal)
    {
        ["btoys"] = (FlmApply.BToys, "BYOHRelationshipAdoptionPlayerGiftChildMale"),
        ["gtoys"] = (FlmApply.GToys, "BYOHRelationshipAdoptionPlayerGiftChildFemale"),
        ["haircolors"] = (FlmApply.HairColors, "HairColorList"),
    };

    /// <param name="key">The key in lower case.</param>
    /// <param name="value">The value as <see cref="FlmText.Sanitize"/> leaves it.</param>
    /// <param name="source">The line.</param>
    public FlmEntry? Parse(string key, string value, RuleSource source)
    {
        var sections = FlmText.Split(value, '|');
        FlmEntry? entry = key switch
        {
            "alias" when sections.Length == 2 => new FlmEntry.Alias(source, sections[0], [.. FlmText.Split(sections[1], ',').Select(FlmReference.Parse)]),
            "group" when sections.Length == 2 => new FlmEntry.Group(source, sections[0], [.. FlmText.Split(sections[1], ',').Select(Item)]),
            "formlist" when sections.Length is 2 or 3 && Met(sections, 2) =>
                new FlmEntry.Add(source, FlmApply.FormList, Destination(sections[0]), [.. FlmText.Split(sections[1], ',').Select(Item)]),
            _ when Singles.TryGetValue(key, out var single) && sections.Length is 1 or 2 && Met(sections, 1) =>
                new FlmEntry.Add(source, single.Apply, new FlmDestination.Vanilla(single.EditorId), [.. FlmText.Split(sections[0], ',').Select(Item)]),
            "modevent" when sections.Length == 3 && sections[0].Length > 0 && FlmText.IsAlpha(sections[0]) =>
                new FlmEntry.ModEvent(source, sections[0], Destination(sections[1]), [.. FlmText.Split(sections[2], ',').Select(Item)]),
            _ when FlmPair.Applied.FirstOrDefault(p => AsciiText.Lower(p.Key) == key) is { } pair && sections.Length is 2 or 3 && Met(sections, 2) =>
                new FlmEntry.Pair(source, pair, FlmReference.Parse(sections[0]), FlmReference.Parse(sections[1])),
            _ => null,
        };
        // FLM parses DragonbornSpiderCrafting pairs, so their references can throw, and never applies them
        if (key == "dragonbornspidercrafting" && sections.Length is 2 or 3 && Met(sections, 2))
        {
            Throws([FlmReference.Parse(sections[0]), FlmReference.Parse(sections[1])], source);
        }
        return entry is null ? null : Checked(entry);
    }

    private bool Throws(IEnumerable<FlmReference> references, RuleSource source)
    {
        if (!references.OfType<FlmReference.Throws>().Any())
        {
            return false;
        }
        problems.Add("an ID FLM cannot read, which throws out of FLM, and what the game does then is unknown, so the line is left out", source.ToString());
        return true;
    }

    private static FlmItem Item(string text) => text switch
    {
        ['#', .. var name] => new FlmItem.Named(name),
        ['*', .. var list] => new FlmItem.ListCopy(FlmReference.Parse(list)),
        _ => new FlmItem.Form(FlmReference.Parse(text)),
    };

    private static FlmDestination Destination(string text) =>
        text is ['#', .. var alias] ? new FlmDestination.Alias(alias) : new FlmDestination.List(FlmReference.Parse(text));

    /// <summary>A collection line, in the pass that reads it, with the filters read so far; null for one FLM drops before storing anything.</summary>
    public FlmEntry.Collection? ParseCollection(string value, RuleSource source)
    {
        var sections = FlmText.Split(value, '|');
        if (sections.Length is not (3 or 4) || FlmFormTypes.RecordType(AsciiText.Lower(sections[1])) is null)
        {
            return null;
        }
        List<FlmCollectionKeyword> keywords =
        [
            .. FlmText.Split(sections[2], ',').Select(k => k is ['-', .. var excluded]
                ? new FlmCollectionKeyword(FlmReference.Parse(excluded), true)
                : new FlmCollectionKeyword(FlmReference.Parse(k), false)),
        ];
        if (Throws(keywords.Select(k => k.Keyword), source))
        {
            return null;
        }
        return new FlmEntry.Collection(source, sections[0], AsciiText.Lower(sections[1]), keywords, Filter(sections, 3));
    }

    // an entry's optional filter slot: unmet skips it, invalid makes it invalid; either way FLM adds nothing
    private bool Met(string[] sections, int slot) => Filter(sections, slot) == FlmFilterResult.Met;

    private FlmFilterResult Filter(string[] sections, int slot)
    {
        if (sections.Length <= slot)
        {
            return FlmFilterResult.Met;
        }
        var filter = sections[slot];
        if (filter is ['#', .. var name])
        {
            return !filters.TryGetValue(AsciiText.Lower(name), out var met) ? FlmFilterResult.Invalid
                : met ? FlmFilterResult.Met
                : FlmFilterResult.Unmet;
        }
        return FlmFilter.Evaluate(FlmText.SanitizeFilter(filter), modlist);
    }

    // what FLM does with a reference it cannot read is unknown, so the line is left out; what it carries unsimulated is told
    private FlmEntry? Checked(FlmEntry entry)
    {
        var items = ItemsOf(entry);
        var lists = ListsOf(entry, items).ToList();
        if (Throws(lists.Concat(items.OfType<FlmItem.Form>().Select(i => i.Reference)), entry.Source))
        {
            return null;
        }
        var where = entry.Source.ToString();
        if (lists.Any(Unresolvable))
        {
            problems.Add("a form list or pair member by a runtime form ID past the game's own masters, which depends on the load order, left out", where);
        }
        if (entry is FlmEntry.ModEvent)
        {
            problems.Add("additions made only when another mod sends the mod event, carried as written and not simulated", where);
        }
        if (items.OfType<FlmItem.Form>().Any(i => Unresolvable(i.Reference)))
        {
            problems.Add("a form by a runtime form ID past the game's own masters, which depends on the load order, carried as written and not simulated", where);
        }
        return entry;
    }

    private bool Unresolvable(FlmReference reference) => reference is FlmReference.RuntimeId runtime && FormRefs.Runtime(runtime.Id, modlist) is null;

    private static IReadOnlyList<FlmItem> ItemsOf(FlmEntry entry) => entry switch
    {
        FlmEntry.Add add => add.Items,
        FlmEntry.ModEvent modEvent => modEvent.Items,
        FlmEntry.Group group => group.Items,
        _ => [],
    };

    // references that must name a form list or a pair member, rather than any form to add
    private static IEnumerable<FlmReference> ListsOf(FlmEntry entry, IReadOnlyList<FlmItem> items)
    {
        var copies = items.OfType<FlmItem.ListCopy>().Select(c => c.List);
        return entry switch
        {
            FlmEntry.Alias alias => alias.Lists,
            FlmEntry.Add { Destination: FlmDestination.List list } => copies.Prepend(list.Reference),
            FlmEntry.ModEvent { Destination: FlmDestination.List list } => copies.Prepend(list.Reference),
            FlmEntry.Pair pair => [pair.First, pair.Second],
            _ => copies,
        };
    }
}
