// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>ingredient.cpp: the legacy filters with effects, type and alternate textures; no editor-ID keys.</summary>
internal sealed class Ingredient : ItemFolder
{
    public override string Name => "ingredient";

    public override string Switch => "iEnableIngredientPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Ingredient"];

    protected override string NamedKey => "filterByIngs";

    protected override bool EditorIds => false;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
        [MagicItem.Effects(line), Given(line.ValueFilter("filterByType")), Given(line.ListFilter("filterByAlternateTextures"))];

    protected override IEnumerable<RuleFilter?> OwnExclusions(SkyPatcherLineReader line) => [line.ListFilter("filterByMgefsExcluded")];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.AddKeywords(),
        .. line.RemoveKeywords(),
        .. line.ValueActions("clear"),
        .. line.ListActions("mgefsToRemove", "mgefsToAdd", "mgefsToChange", "mgefsToChangeAdd"),
        .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
        .. line.Multiply("weightMult", RecordField.Weight, CNumbers.Stof),
        .. line.Set("value", RecordField.Value, CNumbers.Stoi),
        .. line.Multiply("valueMult", RecordField.Value, CNumbers.Stof),
        .. line.Name(),
        .. line.ValueActions("model", "alternateTexturesClear"),
        .. line.ListActions(Bounds.AlternateTextures),
    ];
}
