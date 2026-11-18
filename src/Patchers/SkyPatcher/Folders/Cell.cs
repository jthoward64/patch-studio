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
        return One(filter, [.. Location(line), .. line.ListActions(actions), .. line.Name()]);
    }

    // cell.cpp:521-545: null empties it, a Location sets it, any other form or none at all does nothing
    private static IEnumerable<Change> Location(SkyPatcherLineReader line)
    {
        if (line.Text.Value("location") is not { } value)
        {
            return [];
        }
        if (IsNull(value))
        {
            return [new SetLink(RecordLink.Location, null)];
        }
        if (!value.Contains('|', StringComparison.Ordinal))
        {
            // an editor ID resolves through the game's editor ID map, which the load order does not show
            return [new FrameworkAction(SkyPatcherLineReader.Framework, "location", value)];
        }
        if (SkyPatcherForms.Resolve(value, line.Modlist) is not { } form)
        {
            return [];
        }
        return line.Modlist.IsRecordType(form, "Location") switch
        {
            true => [new SetLink(RecordLink.Location, form)],
            false => [],
            null => [new FrameworkAction(SkyPatcherLineReader.Framework, "location", value)],
        };
    }

    // utility.cpp:288-291, on a value already trimmed
    private static bool IsNull(string value) => value.Equals("null", StringComparison.OrdinalIgnoreCase);
}
