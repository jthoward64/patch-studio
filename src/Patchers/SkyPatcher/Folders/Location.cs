// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>location.cpp: keywords, editor IDs, music, parent and crime faction; keywords removed before added.</summary>
internal sealed class Location : ScanFolder
{
    public override string Name => "location";

    public override string Switch => "iEnableLocationPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Location"];

    protected override string NamedKey => "filterByLocations";

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
        [Given(line.ListFilter("filterByUnreportedCrimeFaction")), Given(line.ListFilter("filterByParentLocation")), Given(line.ListFilter("filterByMusicType"))];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.RemoveKeywords(),
        .. line.AddKeywords(),
        .. line.Name(),
        .. line.ValueActions("musicType"),
        .. SkyPatcherLinks.Read(line, "parentLocation", RecordLink.ParentLocation, "Location"),
        .. line.ValueActions("unreportedCrimeFaction"),
    ];
}
