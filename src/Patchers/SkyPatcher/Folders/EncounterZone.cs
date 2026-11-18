// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>encounterzone.cpp: editor IDs only.</summary>
internal sealed class EncounterZone : ScanFolder
{
    public override string Name => "encounterzone";

    public override string Switch => "iEnableEncounterZonePatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["EncounterZone"];

    protected override string NamedKey => "filterByEncounterZones";

    protected override bool Keywords => false;

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
        line.ValueActions("minLevel", "minLevelAdd", "minLevelMult", "maxLevel", "maxLevelAdd", "maxLevelMult", "location");
}
