// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>container.cpp: named containers and editor IDs; no keyword or form exclusion keys.</summary>
internal sealed class Container : ScanFolder
{
    public override string Name => "container";

    public override string Switch => "iEnableContainerPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Container"];

    public override string Filter => "filterByContainers";

    protected override string? ExcludedKey => null;

    protected override bool Keywords => false;

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        // container.cpp:260-446
        .. line.Switch("clear") ? [new ClearItems()] : Array.Empty<Change>(),
        .. Removals.Every(line, "removeFromContainers"),
        .. Removals.ByCount(line, "removeContainerObjectsByCount", Removals.Stoi),
        .. line.ListActions("removeContainerObjectsByKeywords"),
        .. Distributions.Counted(line, "addToContainers"),
        .. Distributions.Counted(line, "addOnceToContainers", once: true),
        .. line.ListActions("objectMultCount", "replaceInContainers"),
    ];
}
