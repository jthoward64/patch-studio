// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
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

        foreach (var format in new[] { ExportFormat.Plugin, ExportFormat.PatcherConfig })
        {
            var result = ExportRun.Write(session, format, folder, "Out", zip: false);

            result.Files.ShouldBeEmpty();
            result.Problems.ShouldBe([new ForeignFolder(folder)]);
            result.Complete.ShouldBeFalse();
        }
        File.ReadAllText(Path.Combine(folder, "Out.esp")).ShouldBe("their plugin");
        File.ReadAllText(Path.Combine(folder, "Vanilla - Armory.esp_KID.ini")).ShouldBe("; their KID file");
        Directory.EnumerateFileSystemEntries(folder).Select(Path.GetFileName).ShouldBe(["Out.esp", "Vanilla - Armory.esp_KID.ini"], ignoreOrder: true);
    }

    [Fact]
    public void SwitchingOffIntoTheModAFileTheProjectTookInCameFromLeavesTheFileAsItWas()
    {
        const string Ini = "SKSE/Plugins/SkyPatcher/armor/Tweaks/vendor.ini";
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor");
        var (light, vendor) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"));
        game.Mod("Armory").Armors.AddNew("Leather").Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var line = $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\n";
        game.Files("Tweaks", Ini, line);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        session.Do(session.ImportActions([.. session.RuleFiles()]));
        var tweaks = game.Tree.Path("MO2/mods/Tweaks");

        var result = ExportRun.Write(session, ExportFormat.Plugin, tweaks, "Tweaks", zip: false, switchOff: true);

        result.Problems.ShouldBe([new ForeignFolder(tweaks)]);
        File.ReadAllText(Path.Combine(tweaks, Ini)).ShouldBe(line);
        ExportedMods.IsExport(tweaks).ShouldBeFalse();
    }

    [Fact]
    public void AFolderAnEarlierExportMarkedTakesTheNextExportAsBefore()
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var session = Heavy(game);
        var folder = game.Tree.Path("ours");

        var first = ExportRun.Write(session, ExportFormat.Plugin, folder, "Out", zip: false);
        var second = ExportRun.Write(session, ExportFormat.Plugin, folder, "Out", zip: false);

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
        const string Kid = "Vanilla - Armory.esp_KID.ini";
        ExportRun.Write(session, ExportFormat.PatcherConfig, folder, "Out", zip: false).Problems.ShouldBeEmpty();
        game.Tree.File("ours/Out.esp", "their plugin");
        game.Tree.File("ours/notes.txt", "their notes");

        var plugin = ExportRun.Write(session, ExportFormat.Plugin, folder, "Out", zip: false);
        var again = ExportRun.Write(session, ExportFormat.PatcherConfig, folder, "Out", zip: false);

        plugin.Problems.ShouldBe([new NotOurs("Out.esp")]);
        plugin.Files.ShouldNotContain("Out.esp");
        plugin.Complete.ShouldBeFalse();
        again.Problems.ShouldBeEmpty();
        File.ReadAllText(Path.Combine(folder, "Out.esp")).ShouldBe("their plugin");
        File.ReadAllText(Path.Combine(folder, "notes.txt")).ShouldBe("their notes");
        File.Exists(Path.Combine(folder, Kid)).ShouldBeTrue();
        ExportedMods.Listed(folder).ShouldNotContain("Out.esp");
        ExportedMods.Listed(folder).ShouldNotContain("notes.txt");
    }

    [Fact]
    public void AZipNoExportWroteIsLeftAndRefusedWhileOneAnExportWroteIsReplacedBesideTheFolderExportsFiles()
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var session = Heavy(game);
        game.Tree.File("theirs/Out.zip", "their archive");
        var theirs = game.Tree.Path("theirs");
        var ours = game.Tree.Path("ours");

        var refused = ExportRun.Write(session, ExportFormat.Plugin, theirs, "Out", zip: true);
        ExportRun.Write(session, ExportFormat.Plugin, ours, "Out", zip: false).Problems.ShouldBeEmpty();
        var first = ExportRun.Write(session, ExportFormat.Plugin, ours, "Out", zip: true);
        var second = ExportRun.Write(session, ExportFormat.Plugin, ours, "Out", zip: true);

        refused.Problems.ShouldBe([new NotOurs("Out.zip")]);
        refused.Files.ShouldBeEmpty();
        File.ReadAllText(Path.Combine(theirs, "Out.zip")).ShouldBe("their archive");
        (first.Problems.Count, second.Problems.Count).ShouldBe((0, 0));
        second.Files.ShouldBe(["Out.zip"]);
        ExportedMods.Listed(ours).ShouldBe(["Out.esp", "Out.zip"], ignoreOrder: true);
        File.Exists(Path.Combine(ours, "Out.esp")).ShouldBeTrue();
    }

    // an armor made heavy, which a plugin or KID and SkyPatcher can say
    private static ProjectSession Heavy(SkyrimMo2 game)
    {
        var plate = game.Mod("Armory").Armors.AddNew("Plate");
        plate.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        session.ChooseFormat(new EditType(nameof(AddKeyword), "Armor"), "kid");
        session.ChooseFormat(new EditType(nameof(RemoveKeyword), "Armor"), "skypatcher");
        return session;
    }
}
