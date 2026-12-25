// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>ingredient.cpp: the legacy filters with effects, type and alternate textures; no editor-ID keys.</summary>
internal sealed class Ingredient : ScanFolder
{
    public override string Name => "ingredient";

    public override string Switch => "iEnableIngredientPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Ingredient"];

    public override string Filter => "filterByIngs";

    protected override bool EditorIds => false;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
        [MagicItem.Effects(line), Given(line.ValueFilter("filterByType")), Given(line.ListFilter("filterByAlternateTextures"))];

    protected override IEnumerable<RuleFilter?> OwnExclusions(SkyPatcherLineReader line) => [MagicItem.Excluded(line)];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.AddKeywords(),
        .. line.RemoveKeywords(),
        .. MagicItem.Changes(line, EffectKeys.Ingredient),
        .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
        .. line.Multiply("weightMult", RecordField.Weight, CNumbers.Stof),
        .. line.Set("value", RecordField.Value, CNumbers.Stoi),
        .. line.Multiply("valueMult", RecordField.Value, SkyPatcherValues.Stof, SkyPatcherValues.Value),
        .. line.Name(),
        .. line.ValueActions("model", "alternateTexturesClear"),
        .. line.ListActions(Bounds.AlternateTextures),
    ];
}
