// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists;

public sealed class ExportedModsTests
{
    [Fact]
    public void AnIncompleteExportKeepsAndListsWhatTheLastOneWrote()
    {
        using var tree = new TempTree();
        tree.File("out/Old.ini", "");
        tree.File($"out/{ExportedMods.Marker}", "Old.ini\n");
        tree.File("out/New.esp", "");

        ExportedFolder.Read(tree.Path("out")).Record(Guid.Empty, [new("New.esp", null)], complete: false);

        File.Exists(tree.Path("out/Old.ini")).ShouldBeTrue();
        ExportedMods.Listed(tree.Path("out")).Order(StringComparer.Ordinal).ShouldBe(["New.esp", "Old.ini"]);
    }

    [Fact]
    public void AFileWrittenUnderANameDifferingOnlyInCaseIsNotTakenForAStaleOne()
    {
        using var tree = new TempTree();
        tree.File("out/MyPatch.esp", "new");
        tree.File($"out/{ExportedMods.Marker}", "mypatch.esp\n");

        ExportedFolder.Read(tree.Path("out")).Record(Guid.Empty, [new("MyPatch.esp", null)], complete: true);

        File.Exists(tree.Path("out/MyPatch.esp")).ShouldBeTrue();
    }

    [Fact]
    public void ClearsTheWayOnlyThroughWhatAnExportWrote()
    {
        using var tree = new TempTree();
        tree.File("out/Patch.esp", "plugin");
        tree.File("out/Theirs.esp/notes.txt", "");
        tree.File($"out/{ExportedMods.Marker}", "Patch.esp\n");

        ExportedFolder.Read(tree.Path("out")).ClearWay("Patch.esp").ShouldBeTrue();
        ExportedFolder.Read(tree.Path("out")).ClearWay("Theirs.esp").ShouldBeFalse();

        File.Exists(tree.Path("out/Patch.esp")).ShouldBeFalse();
        Directory.Exists(tree.Path("out/Theirs.esp")).ShouldBeTrue();
    }
}
