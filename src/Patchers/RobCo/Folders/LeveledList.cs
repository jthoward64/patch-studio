// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>object_leveledLists.cpp: named leveled lists and containers, or every leveled list with <c>noFilterLL=true</c>, each with a chance roll.</summary>
internal sealed class LeveledList : RobCoFolder
{
    public override string Name => "leveledList";

    public override string Switch => "iEnableLeveledListPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["LeveledItem", "Container"];

    public override string Filter => "filterByLLs";

    public override string FilterOf(string recordType) => recordType == "Container" ? "filterByContainers" : Filter;

    public override IEnumerable<Rule> Read(RobCoLineReader line)
    {
        var text = line.Text;
        // chance is parsed strictly (object_leveledLists.cpp:722-731)
        RuleFilter? roll = text.Squeezed("chance") is { } chance && CNumbers.Stoi(chance) is { Value: { } percent, Whole: true } ? new Chance(percent) : null;
        var every = text.Squeezed("noFilterLL")?.Equals("true", StringComparison.OrdinalIgnoreCase) == true;
        var lists = RuleFilters.All(
            RuleFilters.Types(["LeveledItem"]),
            line.ModNames(),
            every ? new AnyOf([line.Named(Filter), new Negated(new IsDeleted())]) : line.Named(Filter),
            roll);
        var containers = RuleFilters.All(RuleFilters.Types(["Container"]), line.ModNames(), line.Named(FilterOf("Container")), roll);
        return
        [
            .. One(lists,
            [
                .. line.Rows("removeFromLLs", 1).SelectMany(e => Removal(line, e)),
                .. line.UnmodelledActions("removeObjectsByKeyword", "addTemplateKeywords"),
                .. text.Squeezed("clear") is "yes" or "true" ? [new ClearItems()] : Array.Empty<Change>(),
                .. FlagSwitches.Where(s => text.Squeezed(s.Key) is "yes" or "true").SelectMany(s => LeveledListFlagBits.Set(s.Bits, LeveledListFlagBits.Fallout4)),
                .. UseAll(text.Squeezed("calcUseAll")),
                .. line.Rows("addToLLs", 4).SelectMany(e => ListEntry(line, e)),
            ]),
            .. One(containers,
            [
                .. line.Rows("addToContainers", 2).SelectMany(e => ContainerEntry(line, e)),
                .. ContainerRemovals(line),
            ]),
        ];
    }

    // each switch sets the whole flag byte (object_leveledLists.cpp:930-964)
    private static readonly (string Key, int Bits)[] FlagSwitches = [("calcForLevel", 1), ("calcEachItem", 2), ("calcLevelAndEachItem", 3)];

    // a strict integer from 0 to 127 sets use all and the max count (object_leveledLists.cpp:957-964)
    private static IEnumerable<Change> UseAll(string? value) =>
        value is not null && CNumbers.Stoi(value) is { Value: { } count and >= 0 and <= sbyte.MaxValue, Whole: true }
            ? [.. LeveledListFlagBits.Set(4, LeveledListFlagBits.Fallout4), new SetField(RecordField.MaxCount, count)]
            : [];

    // FORM~level~count~chanceNone, strict integers: level and count 16-bit unsigned, chance of none 8-bit signed (object_leveledLists.cpp:966-1000);
    // a level or count above a short's, or a chance of none outside 0 to 100, is written by no Change
    private static IEnumerable<Change> ListEntry(RobCoLineReader line, string[] entry)
    {
        if (RobCoForms.Resolve(entry[0], line.Modlist) is not { } item
            || StrictInt(entry[1]) is not { } level || level is < 0 or > ushort.MaxValue
            || StrictInt(entry[2]) is not { } count || count is < 0 or > ushort.MaxValue
            || StrictInt(entry[3]) is not { } chanceNone || chanceNone is < sbyte.MinValue or > sbyte.MaxValue)
        {
            return [];
        }
        return level <= short.MaxValue && count <= short.MaxValue && chanceNone is >= 0 and <= 100
            ? [new DistributeItem(item, (short)level, (short)count, ChanceNone: (byte)chanceNone)]
            : [new FrameworkAction(RobCoFramework.Id, "addToLLs", string.Join('~', entry))];
    }

    // form~level~count: a level bound takes out the entries it passes, then a count bound those it passes; with neither, every entry of the form goes.
    // A bound that does not read is no bound (object_leveledLists.cpp:735-865)
    private static IEnumerable<Change> Removal(RobCoLineReader line, string[] entry)
    {
        if (RobCoForms.Resolve(entry[0], line.Modlist) is not { } item)
        {
            return [];
        }
        var level = entry.Length >= 2 ? Bound(entry[1]) : null;
        var count = entry.Length >= 3 ? Bound(entry[2]) : null;
        if (level is null && count is null)
        {
            return [new RemoveItem(item)];
        }
        return
        [
            .. level is { } byLevel && EntryBound.Of(byLevel.Relation, byLevel.Number) is { } levels ? [new RemoveItem(item, levels.Min, levels.Max)] : Array.Empty<Change>(),
            .. count is { } byCount && EntryBound.Of(byCount.Relation, byCount.Number) is { } counts ? [new RemoveItem(item, MinCount: counts.Min, MaxCount: counts.Max)] : Array.Empty<Change>(),
        ];
    }

    // splitRelationNumber, then a strict integer held to 16 bits (utility.cpp:651-669)
    private static (string Relation, int Number)? Bound(string text)
    {
        var match = Patterns.Of(@"([<>]=?|[<>])\s*(\d+)", RegexOptions.ECMAScript).Match(text);
        if (!match.Success && !Patterns.Of(@"\d", RegexOptions.ECMAScript).IsMatch(text))
        {
            return null;
        }
        return StrictInt(match.Success ? match.Groups[2].Value : text) is { } number and >= 0 and <= ushort.MaxValue
            ? (match.Success ? match.Groups[1].Value : "", number)
            : null;
    }

    // tryParseInt: std::stoll over the whole text, in int range (object_leveledLists.cpp:4-17)
    private static int? StrictInt(string text) => CNumbers.Stoi(text) is { Value: { } value, Whole: true } ? (int)value : null;

    // Plugin|ID entries, each one's first entry taken out by TESContainer::RemoveObject (object_leveledLists.cpp:358-381, 1046-1060; CommonLibF4
    // FormComponents.h)
    private static IEnumerable<Change> ContainerRemovals(RobCoLineReader line) =>
        line.Text.Raw("removeFromContainers") is { } value
            ? Patterns.Of(@"[^,]+[ ]*[|][ ]*[a-zA-Z0-9]{1,8}", RegexOptions.ECMAScript).Matches(value)
                .Select(m => RobCoForms.Resolve(CText.Trim(m.Value), line.Modlist)).OfType<FormKey>().Select(f => new RemoveItem(f, First: true))
            : [];

    private static IEnumerable<Change> ContainerEntry(RobCoLineReader line, string[] entry) =>
        RobCoForms.Resolve(entry[0], line.Modlist) is { } item && Strict(entry[1]) is { } count ? [new DistributeItem(item, Count: count)] : [];

    private static short? Strict(string text) => short.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) ? value : null;
}
