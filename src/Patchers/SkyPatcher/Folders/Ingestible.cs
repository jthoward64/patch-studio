// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>alch.cpp: the legacy filters with effects, type and alternate textures.</summary>
internal sealed class Ingestible : ScanFolder
{
    public override string Name => "ingestible";

    public override string Switch => "iEnableIngestiblePatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Ingestible"];

    public override string Filter => "filterByAlchs";

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
        [MagicItem.Effects(line), Given(line.ValueFilter("filterByType")), Given(line.ListFilter("filterByAlternateTextures"))];

    protected override IEnumerable<RuleFilter?> OwnExclusions(SkyPatcherLineReader line) => [MagicItem.Excluded(line)];

    // value is the record's own, costOverride, whose flag it leaves as it is (alch.cpp:690)
    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.AddKeywords(),
        .. line.RemoveKeywords(),
        .. MagicItem.Changes(line, EffectKeys.Ingestible),
        .. MagicItem.Carried(line, EffectKeys.Ingestible),
        .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
        .. line.Set("value", RecordField.Value, CNumbers.Stoi),
        .. line.Name(),
        .. line.ValueActions("model", "alternateTexturesClear"),
        .. line.ListActions(Bounds.AlternateTextures),
    ];
}
