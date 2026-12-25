// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>book.cpp: the legacy filters with casting perk, spell keywords, flags and alternate textures.</summary>
internal sealed class Book : ScanFolder
{
    public override string Name => "book";

    public override string Switch => "iEnableBookPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Book"];

    public override string Filter => "filterByBooks";

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
    [
        Given(line.ListFilter("filterByCastingPerk")),
        Given(line.ListFilter("filterByAlternateTextures")),
        Given(line.ListFilter("filterBySpellKeywordsOr")),
        Given(line.ListFilter("filterByFlags")),
    ];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
        .. line.Set("value", RecordField.Value, CNumbers.Stoi),
        .. line.Multiply("weightMult", RecordField.Weight, CNumbers.Stof),
        .. line.Multiply("valueMult", RecordField.Value, SkyPatcherValues.Stof, SkyPatcherValues.Value),
        .. line.AddKeywords(),
        .. line.RemoveKeywords(),
        .. line.ValueActions("inventoryArt"),
        .. line.ListActions("setFlags", "removeFlags"),
        .. line.ValueActions("type", "pickUpSound", "putDownSound", "teachSpell", "teachSkill", "model", "alternateTexturesClear"),
        .. line.ListActions(Bounds.AlternateTextures),
        .. line.Name(),
        .. line.ValueActions(Bounds.Keys),
    ];
}
