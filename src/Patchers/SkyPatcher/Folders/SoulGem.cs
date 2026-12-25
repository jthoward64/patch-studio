// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>soulgem.cpp: named gems and alternate textures only; its table has no keyword or editor-ID filter keys.</summary>
internal sealed class SoulGem : ScanFolder
{
    public override string Name => "soulGem";

    public override string Switch => "iEnableSoulGemPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["SoulGem"];

    public override string Filter => "filterBySoulGems";

    protected override bool Keywords => false;

    protected override bool EditorIds => false;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) => [Given(line.ListFilter("filterByAlternateTextures"))];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
        .. line.Set("value", RecordField.Value, CNumbers.Stoi),
        .. line.Multiply("weightMult", RecordField.Weight, CNumbers.Stof),
        .. line.Multiply("valueMult", RecordField.Value, SkyPatcherValues.Stof, SkyPatcherValues.Value),
        .. line.ValueActions("pickUpSound", "putDownSound"),
        .. line.AddKeywords(),
        .. line.RemoveKeywords(),
        .. line.ValueActions("soulCapacity", "currentSoul"),
        .. line.Name(),
        .. line.ValueActions("model", "alternateTexturesClear"),
        .. line.ListActions(Bounds.AlternateTextures),
    ];
}
