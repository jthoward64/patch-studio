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

        ExportedMods.Record(tree.Path("out"), ["New.esp"], complete: false);

        File.Exists(tree.Path("out/Old.ini")).ShouldBeTrue();
        ExportedMods.Listed(tree.Path("out")).Order(StringComparer.Ordinal).ShouldBe(["New.esp", "Old.ini"]);
    }

    [Fact]
    public void AFileWrittenUnderANameDifferingOnlyInCaseIsNotTakenForAStaleOne()
    {
        using var tree = new TempTree();
        tree.File("out/MyPatch.esp", "new");
        tree.File($"out/{ExportedMods.Marker}", "mypatch.esp\n");

        ExportedMods.Record(tree.Path("out"), ["MyPatch.esp"], complete: true);

        File.Exists(tree.Path("out/MyPatch.esp")).ShouldBeTrue();
    }

    [Fact]
    public void ClearsTheWayOnlyThroughWhatAnExportWrote()
    {
        using var tree = new TempTree();
        tree.File("out/Patch.esp", "plugin");
        tree.File("out/Theirs.esp/notes.txt", "");
        tree.File($"out/{ExportedMods.Marker}", "Patch.esp\n");

        ExportedMods.ClearWay(tree.Path("out"), "Patch.esp").ShouldBeTrue();
        ExportedMods.ClearWay(tree.Path("out"), "Theirs.esp").ShouldBeFalse();

        File.Exists(tree.Path("out/Patch.esp")).ShouldBeFalse();
        Directory.Exists(tree.Path("out/Theirs.esp")).ShouldBeTrue();
    }
}
