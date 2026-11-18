// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>projectile.cpp: editor IDs only; <c>filterByAlternateTextures</c> matches nothing and only stops the line matching everything.</summary>
internal sealed class Projectile : ScanFolder
{
    public override string Name => "projectile";

    public override string Switch => "iEnableProjectilePatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Projectile"];

    protected override string NamedKey => "filterByProjectiles";

    protected override bool Keywords => false;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) => [(line.Listed("filterByAlternateTextures"), null)];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.ValueActions("speed", "speedMult", "range", "rangeMult", "gravity", "gravityMult", "sound", "type"),
        .. line.ListActions("setFlags", "removeFlags"),
        .. line.ValueActions("explosion", "model"),
    ];
}
