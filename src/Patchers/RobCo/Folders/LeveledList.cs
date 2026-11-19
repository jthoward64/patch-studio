// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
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
                .. line.UnmodelledActions("removeFromLLs", "removeObjectsByKeyword", "addTemplateKeywords", "clear"),
                .. FlagSwitches.Where(s => text.Squeezed(s.Key) is "yes" or "true").SelectMany(s => LeveledListFlagBits.Set(s.Bits, LeveledListFlagBits.Fallout4)),
                .. UseAll(text.Squeezed("calcUseAll")),
                .. Entries(line, "addToLLs", 4).SelectMany(e => ListEntry(line, e)),
            ]),
            .. One(containers,
            [
                .. Entries(line, "addToContainers", 2).SelectMany(e => ContainerEntry(line, e)),
                .. line.UnmodelledActions("removeFromContainers"),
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

    // extractToArr2D: the value cut after its first '=', split on ',' then '~', parts trimmed of spaces (utility.cpp:1100-1145)
    private static IEnumerable<string[]> Entries(RobCoLineReader line, string key, int parts)
    {
        if (line.Text.Value(key) is not { } value)
        {
            return [];
        }
        var equals = value.IndexOf('=', StringComparison.Ordinal);
        var list = equals >= 0 ? value[(equals + 1)..] : value;
        return list.Split(',').Select(e => e.Split('~').Select(p => p.Trim(' ')).ToArray()).Where(e => e.Length >= parts);
    }

    // FORM~level~count~chanceNone, strict integers; a chance of none other than 0 is not a plain distribution
    private static IEnumerable<Change> ListEntry(RobCoLineReader line, string[] entry)
    {
        if (RobCoForms.Resolve(entry[0], line.Modlist) is not { } item || Strict(entry[1]) is not { } level || Strict(entry[2]) is not { } count || Strict(entry[3]) is not { } chanceNone)
        {
            return [];
        }
        return chanceNone == 0
            ? [new DistributeItem(item, level, count)]
            : [new FrameworkAction(RobCoFramework.Id, "addToLLs", string.Join('~', entry))];
    }

    private static IEnumerable<Change> ContainerEntry(RobCoLineReader line, string[] entry) =>
        RobCoForms.Resolve(entry[0], line.Modlist) is { } item && Strict(entry[1]) is { } count ? [new DistributeItem(item, Count: count)] : [];

    private static short? Strict(string text) => short.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) ? value : null;
}
