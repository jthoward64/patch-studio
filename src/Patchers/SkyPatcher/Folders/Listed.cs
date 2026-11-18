// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>A folder patching the records it names, or every record it does not exclude: factions and movement types.</summary>
/// <param name="name">The folder.</param>
/// <param name="switchKey">Its switch.</param>
/// <param name="recordType">The record type.</param>
/// <param name="named">The key naming records.</param>
/// <param name="actions">Its actions in order, list keys marked by a leading <c>*</c>.</param>
internal sealed class Listed(string name, string switchKey, string recordType, string named, IReadOnlyList<string> actions) : ScanFolder
{
    public override string Name => name;

    public override string Switch => switchKey;

    public override IReadOnlyList<string> RecordTypes { get; } = [recordType];

    protected override string NamedKey => named;

    protected override bool Keywords => false;

    protected override bool EditorIds => false;

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
        actions.SelectMany(a => a is ['*', ..] ? line.ListActions(a[1..]) : line.ValueActions(a));

    // faction.cpp:183-456
    public static Listed Faction { get; } = new("faction", "iEnableFactionPatching", "Faction", "filterByFactions",
        ["*removeFlags", "*setFlags", "*relationshipToAdd", "*relationshipToChange", "*relationshipToRemove"]);

    // movementType.cpp:191-268
    public static Listed MovementType { get; } = new("movementType", "iEnableMovementTypePatching", "MovementType", "filterByMovementTypes",
    [
        "walkLeft", "runLeft", "walkRight", "runRight", "walkForward", "runForward", "walkBack", "runBack", "rotateWhileMovingRun", "rotateInPlaceWalk",
        "rotateInPlaceRun",
    ]);
}
