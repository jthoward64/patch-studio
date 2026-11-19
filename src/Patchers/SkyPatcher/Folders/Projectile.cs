// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>projectile.cpp: editor IDs only; <c>filterByAlternateTextures</c> matches nothing and only stops the line matching everything.</summary>
internal sealed class Projectile : ScanFolder
{
    public override string Name => "projectile";

    public override string Switch => "iEnableProjectilePatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Projectile"];

    public override string Filter => "filterByProjectiles";

    protected override bool Keywords => false;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) => [(line.Listed("filterByAlternateTextures"), null)];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        // std::stof into the projectile's data, each set then multiplied (projectile.cpp:152-198)
        .. line.Set("speed", RecordField.ProjectileSpeed, CNumbers.Stof),
        .. line.Multiply("speedMult", RecordField.ProjectileSpeed, CNumbers.Stof),
        .. line.Set("range", RecordField.ProjectileRange, CNumbers.Stof),
        .. line.Multiply("rangeMult", RecordField.ProjectileRange, CNumbers.Stof),
        .. line.Set("gravity", RecordField.Gravity, CNumbers.Stof),
        .. line.Multiply("gravityMult", RecordField.Gravity, CNumbers.Stof),
        .. line.ValueActions("sound", "type"),
        .. line.ListActions("setFlags", "removeFlags"),
        .. line.ValueActions("explosion", "model"),
    ];
}
