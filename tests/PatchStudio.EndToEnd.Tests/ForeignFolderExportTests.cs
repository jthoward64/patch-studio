// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>Folder exports never write into a folder holding files no export wrote.</summary>
public sealed class ForeignFolderExportTests
{
    [Fact]
    public void AFolderHoldingAPluginAndAKidFileNoExportWroteIsLeftUntouchedAndTheExportRefused()
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var session = Heavy(game);
        game.Tree.File("theirs/Out.esp", "their plugin");
        game.Tree.File("theirs/Vanilla - Armory.esp_KID.ini", "; their KID file");
        var folder = game.Tree.Path("theirs");

        foreach (var format in new[] { ExportFormat.Plugin, ExportFormat.Spriggit })
        {
            var result = ExportRun.Write(session, format, new ExportFolder(folder));

            result.Files.ShouldBeEmpty();
            result.Problems.ShouldBe([new ForeignFolder(folder)]);
            result.Complete.ShouldBeFalse();
        }
        File.ReadAllText(Path.Combine(folder, "Out.esp")).ShouldBe("their plugin");
        File.ReadAllText(Path.Combine(folder, "Vanilla - Armory.esp_KID.ini")).ShouldBe("; their KID file");
        Directory.EnumerateFileSystemEntries(folder).Select(Path.GetFileName).ShouldBe(["Out.esp", "Vanilla - Armory.esp_KID.ini"], ignoreOrder: true);
    }

    [Fact]
    public void AFolderAnEarlierExportMarkedTakesTheNextExportAsBefore()
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var session = Heavy(game);
        var folder = game.Tree.Path("ours");

        var first = session.ExportAs(ExportFormat.Plugin, folder, "Out");
        var second = session.ExportAs(ExportFormat.Plugin, folder, "Out");

        first.Problems.ShouldBeEmpty();
        second.Problems.ShouldBeEmpty();
        first.Files.ShouldBe(["Out.esp", "meta.ini"]);
        second.Files.ShouldBe(["Out.esp"]);
        File.Exists(Path.Combine(folder, "Out.esp")).ShouldBeTrue();
    }

    [Fact]
    public void AFileAddedByHandToAFolderAnExportMarkedIsNeitherReplacedNorRemoved()
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var session = Heavy(game);
        var folder = game.Tree.Path("ours");
        session.Retype([Project.FirstLayer], "skypatcher");
        var config = session.ExportAs(ExportFormat.Plugin, folder, "Out");
        config.Problems.ShouldBeEmpty();
        var framework = config.Files.Single(f => f != "meta.ini");
        game.Tree.File("ours/Out.esp", "their plugin");
        game.Tree.File("ours/notes.txt", "their notes");

        session.Retype([Project.FirstLayer], EspWriter.Id);
        var plugin = session.ExportAs(ExportFormat.Plugin, folder, "Out");
        session.Retype([Project.FirstLayer], "skypatcher");
        var again = session.ExportAs(ExportFormat.Plugin, folder, "Out");

        plugin.Problems.ShouldBe([new NotOurs("Out.esp")]);
        plugin.Files.ShouldNotContain("Out.esp");
        plugin.Complete.ShouldBeFalse();
        again.Problems.ShouldBeEmpty();
        File.ReadAllText(Path.Combine(folder, "Out.esp")).ShouldBe("their plugin");
        File.ReadAllText(Path.Combine(folder, "notes.txt")).ShouldBe("their notes");
        File.Exists(Path.Combine(folder, framework)).ShouldBeTrue();
        ExportedMods.Listed(folder).ShouldNotContain("Out.esp");
        ExportedMods.Listed(folder).ShouldNotContain("notes.txt");
    }

    [Fact]
    public void AnArchiveGoesWhereItWasPickedReplacingTheFileThereAndMarksNoFolder()
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var session = Heavy(game);
        game.Tree.File("theirs/notes.txt", "their notes");
        game.Tree.File("theirs/Picked.zip", "their archive");
        var theirs = game.Tree.Path("theirs");
        var ours = game.Tree.Path("ours");
        session.ExportAs(ExportFormat.Plugin, ours, "Out").Problems.ShouldBeEmpty();

        var into = ExportRun.Write(session, ExportFormat.Plugin, new ExportArchive(Path.Combine(theirs, "Picked.zip")));
        var beside = ExportRun.Write(session, ExportFormat.Plugin, new ExportArchive(Path.Combine(ours, "Out.zip")));

        (into.Problems.Count, beside.Problems.Count).ShouldBe((0, 0));
        into.Files.ShouldBe(["Picked.zip"]);
        using (var archive = ZipFile.OpenRead(Path.Combine(theirs, "Picked.zip")))
        {
            archive.Entries.Select(e => e.FullName).ShouldBe(["Out.esp", "meta.ini", ExportedMods.Marker]);
        }
        Directory.EnumerateFileSystemEntries(theirs).Select(Path.GetFileName).ShouldBe(["notes.txt", "Picked.zip"], ignoreOrder: true);
        ExportedMods.Listed(ours).ShouldBe(["Out.esp"]);
        File.Exists(Path.Combine(ours, "Out.zip")).ShouldBeTrue();
    }

    // an armor made heavy
    private static ProjectSession Heavy(SkyrimMo2 game)
    {
        var plate = game.Mod("Armory").Armors.AddNew("Plate");
        plate.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        return session;
    }
}
