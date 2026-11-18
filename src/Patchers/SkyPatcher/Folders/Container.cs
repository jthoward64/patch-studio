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

    protected override string NamedKey => "filterByContainers";

    protected override string? ExcludedKey => null;

    protected override bool Keywords => false;

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.ValueActions("clear"),
        .. line.ListActions("removeFromContainers", "removeContainerObjectsByCount", "removeContainerObjectsByKeywords"),
        .. Distributions.Counted(line, "addToContainers"),
        .. line.ListActions("addOnceToContainers", "objectMultCount", "replaceInContainers"),
    ];
}
