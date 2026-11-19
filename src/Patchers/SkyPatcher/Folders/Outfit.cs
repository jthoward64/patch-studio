// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>outfit.cpp: named outfits and the forms they hold; excluded by <c>filterByFormsExclude</c>.</summary>
internal sealed class Outfit : ScanFolder
{
    public override string Name => "outfit";

    public override string Switch => "iEnableOutfitPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Outfit"];

    public override string Filter => "filterByOutfits";

    protected override string? ExcludedKey => null;

    protected override bool Keywords => false;

    protected override bool EditorIds => false;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
        line.Listed("filterByForms") || line.Listed("filterByFormsOr")
            ? [(true, RuleFilters.All(line.ListFilter("filterByForms"), line.ListFilter("filterByFormsOr")))]
            : [];

    protected override IEnumerable<RuleFilter?> OwnExclusions(SkyPatcherLineReader line) => [line.ListFilter("filterByFormsExclude")];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        // outfit.cpp:282-352
        .. line.Switch("clear") ? [new ClearItems()] : Array.Empty<Change>(),
        .. Removals.Every(line, "formsToRemove"),
        .. line.Forms("formsToAdd").Where(f => line.Modlist.IsRecordType(f, "Armor") == true || line.Modlist.IsRecordType(f, "LeveledItem") == true)
            .Select(f => (Change)new DistributeItem(f)),
        .. line.ListActions("formsToReplace"),
    ];
}
