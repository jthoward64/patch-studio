// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>cell.cpp: named cells still pass the skip and exclude keys; no plugin check; <c>location</c> sets the cell's location, every other key is an action kept as written.</summary>
internal sealed class Cell : SkyPatcherFolder
{
    private static readonly string[] Positive = ["filterByAcousticSpace", "filterByMusicType", "filterBySkyRegion", "filterByLocations", "filterByImageSpace"];

    private static readonly HashSet<string> Filters =
    [
        with(StringComparer.OrdinalIgnoreCase), .. Positive, "filterByCells", "filterByCellsExcluded", "skipRecordByLightingTemplateFromMod", "skipRecordByModNameContains", "fullName", "location",
    ];

    public override string Name => "cell";

    public override string Switch => "iEnableCellPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Cell"];

    public override IEnumerable<Rule> Read(SkyPatcherLineReader line)
    {
        var groups = Positive.Select(line.ListFilter).OfType<RuleFilter>().ToList();
        var named = line.Listed("filterByCells");
        var filter = SkyPatcherLineReader.All(
            SkyPatcherLineReader.Types(RecordTypes),
            line.ListFilter("skipRecordByLightingTemplateFromMod") is { } template ? new Negated(template) : null,
            line.ListFilter("skipRecordByModNameContains") is { } plugin ? new Negated(plugin) : null,
            new AnyOf([.. named ? [line.Named("filterByCells")] : Array.Empty<RuleFilter>(), .. groups, .. named || groups.Count > 0 ? [] : new[] { SkyPatcherLineReader.Everything }]),
            new Negated(line.Named("filterByCellsExcluded")));
        var actions = line.Text.Keys().Where(k => !Filters.Contains(k)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        return One(filter, [.. SkyPatcherLinks.Read(line, "location", RecordLink.Location, "Location"), .. line.ListActions(actions), .. line.Name()]);
    }
}
