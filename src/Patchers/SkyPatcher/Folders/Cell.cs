// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>cell.cpp: named cells still pass the skip and exclude keys; no plugin check; <c>location</c> sets the cell's location, every other key is an action kept as written.</summary>
internal sealed class Cell : SkyPatcherFolder
{
    private static readonly string[] Positive = ["filterByAcousticSpace", "filterByMusicType", "filterBySkyRegion", "filterByLocations", "filterByImageSpace"];

    private static readonly HashSet<string> Filters =
    [
        with(StringComparer.OrdinalIgnoreCase), .. Positive, "filterByCells", "filterByCellsExcluded", "skipRecordByLightingTemplateFromMod", "skipRecordByModNameContains", "fullName", "location", "waterHeight", "setCellFlags", "removeCellFlags", "acousticSpace", "musicType", "skyRegion", "imageSpace", "encounterZone", "lightingTemplate",
    ];

    private static readonly (string Key, RecordLink Link)[] Links =
    [
        ("acousticSpace", RecordLink.AcousticSpace), ("musicType", RecordLink.Music), ("location", RecordLink.Location), ("skyRegion", RecordLink.SkyRegion),
        ("imageSpace", RecordLink.ImageSpace), ("encounterZone", RecordLink.EncounterZone), ("lightingTemplate", RecordLink.LightingTemplate),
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
        return One(filter,
        [
            .. Flags(line, SkyPatcherCellFlags.Keys.Set, on: true),
            .. Flags(line, SkyPatcherCellFlags.Keys.Remove, on: false),
            .. Water(line),
            .. Links.SelectMany(l => SkyPatcherLinks.Read(line, l.Key, l.Link)),
            .. line.ListActions(actions),
            .. line.Name(),
        ]);
    }

    // cell.cpp:372-426: isinteriorcell is refused and an unknown name ignored, so neither does anything
    private static IEnumerable<Change> Flags(SkyPatcherLineReader line, string key, bool on)
    {
        var names = line.Text.List(key);
        var known = SkyPatcherCellFlags.Keys.Names.Where(n => names.Contains(n.Value, StringComparer.OrdinalIgnoreCase)).Select(n => (Change)new SetRecordFlag(n.Key, on));
        var unmodelled = names.Where(SkyPatcherCellFlags.Unmodelled.Contains).ToList();
        return [.. known, .. unmodelled.Count > 0 ? [new FrameworkAction(SkyPatcherLineReader.Framework, key, string.Join(',', unmodelled))] : Array.Empty<Change>()];
    }

    // cell.cpp:428-465: a float taking the whole text; null and default are the engine's own markers, kept as written
    private static IEnumerable<Change> Water(SkyPatcherLineReader line) => line.Text.Value("waterHeight") switch
    {
        null => [],
        var value when value.Equals("null", StringComparison.OrdinalIgnoreCase) || value.Equals("default", StringComparison.OrdinalIgnoreCase) =>
            [new FrameworkAction(SkyPatcherLineReader.Framework, "waterHeight", value)],
        _ => line.Set("waterHeight", RecordField.WaterHeight, Strict),
    };

    private static CNumber Strict(string text) => CNumbers.Stof(text) is var number && number is { Whole: true, Value: { } value } && double.IsFinite(value) ? number : number with { Value = null };
}
