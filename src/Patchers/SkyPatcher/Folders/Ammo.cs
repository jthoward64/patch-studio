// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>ammo.cpp: the legacy filters with alternate textures and weight, then <c>restrictToBolts</c>.</summary>
internal sealed class Ammo : ScanFolder
{
    public override string Name => "ammo";

    public override string Switch => "iEnableAmmoPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Ammunition"];

    public override string Filter => "filterByAmmos";

    protected override bool HasPlugins => true;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
    [
        Given(line.ListFilter("filterByAlternateTextures")),
        (line.Text.Value("filterByWeightLessThan") is not null, line.Number("filterByWeightLessThan", CNumbers.Stof) is { } limit
            ? new Negated(new InRange(RecordField.Weight, limit, null))
            : line.ValueFilter("filterByWeightLessThan")),
    ];

    protected override IEnumerable<RuleFilter?> Restrictions(SkyPatcherLineReader line) => [line.ValueFilter("restrictToBolts")];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.Set("attackDamage", RecordField.Damage, CNumbers.Stof),
        .. line.Add("attackDamageToAdd", RecordField.Damage, CNumbers.Stof),
        .. line.Multiply("attackDamageMult", RecordField.Damage, CNumbers.Stof),
        // ammo.cpp:313-324
        .. SkyPatcherLinks.Read(line, "setNewProjectile", RecordLink.Projectile, empties: false),
        .. line.AddKeywords(),
        .. line.ListActions("addToFormList"),
        .. line.Name(),
        .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
        .. line.Set("value", RecordField.Value, CNumbers.Stoi),
        .. line.Multiply("weightMult", RecordField.Weight, CNumbers.Stof),
        .. line.Multiply("valueMult", RecordField.Value, CNumbers.Stod, SkyPatcherValues.Value),
        .. line.ValueActions("model", "alternateTexturesClear"),
        .. line.ListActions(Bounds.AlternateTextures),
        .. line.ValueActions("speed", "speedMult", "range", "rangeMult", "gravity", "gravityMult"),
        .. line.ListActions("setFlags", "removeFlags"),
    ];
}
