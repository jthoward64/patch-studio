// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Nodes;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

public sealed class SkyrimExportTests
{
    private static readonly string[] Keywords = ["ArmorHeavy", "ArmorLight", "ArmorCuirass", "VendorItemArmor"];

    [Fact]
    public void TraitsAndAcceptedSuggestionsExportToAPluginTheGameCanLoad()
    {
        using var game = new SkyrimMo2(Keywords);
        var plate = PlateCuirass(game);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));

        var replay = session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey]), new ApplyRecipe("vanilla:suggest", [plate.FormKey])]);
        var result = ExportRun.Write(session, ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        replay.Problems.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe(["Out.esp"]);
        using var written = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        written.ModHeader.MasterReferences.Select(m => m.Master.FileName.String).ShouldBe(["Skyrim.esm", "Armory.esp"], ignoreOrder: true);
        var armor = written.Armors.ShouldHaveSingleItem();
        armor.FormKey.ShouldBe(plate.FormKey);
        armor.Name!.String.ShouldBe("Plate Cuirass");
        armor.Keywords!.Select(k => k.FormKey).ShouldBe([game.Keyword("ArmorHeavy"), game.Keyword("ArmorCuirass"), game.Keyword("VendorItemArmor")], ignoreOrder: true);
    }

    [Fact]
    public void ASavedProjectReopensToTheSameEdits()
    {
        using var game = new SkyrimMo2(Keywords);
        var plate = PlateCuirass(game);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey]), new SetFlag(FlagKind.Done, [plate.FormKey])]);
        var path = game.Tree.Path("Armory" + ProjectFile.Extension);

        ProjectFile.Save(path, session.Project);
        var loaded = ProjectFile.Load(path);
        var reopened = SkyrimMo2.Open(modlist, loaded.Project);

        loaded.ReadOnly.ShouldBeFalse();
        loaded.Project.ModlistId.ShouldBe(modlist.Id);
        reopened.Replay.Problems.ShouldBeEmpty();
        reopened.Replay.Edits.ShouldBe(session.Replay.Edits);
        reopened.Replay.Flags.ShouldBe(session.Replay.Flags);
        ProjectFile.Save(path + ".again", reopened.Project);
        File.ReadAllText(path + ".again").ShouldBe(File.ReadAllText(path));
    }

    [Fact]
    public void PatcherConfigSplitsAKeywordSwapBetweenKIDAndSkyPatcherFilesNamedForTheGroupAndPatchedPlugin()
    {
        using var game = new SkyrimMo2(Keywords);
        var plate = PlateCuirass(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));

        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        ChooseKidAndSkyPatcher(session);
        var result = ExportRun.Write(session, ExportFormat.PatcherConfig, game.Tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe(["Vanilla - Armory_KID.ini", "SKSE/Plugins/SkyPatcher/armor/Vanilla/Armory.esp.ini"]);
        game.Tree.Lines("out/Vanilla - Armory_KID.ini").ShouldContain($"Keyword = ArmorHeavy|Armor|0x{plate.FormKey.ID:X}~Armory.esp|NONE|100");
        game.Tree.Lines("out/SKSE/Plugins/SkyPatcher/armor/Vanilla/Armory.esp.ini").ShouldContain(
            $"filterByArmors=Armory.esp|{plate.FormKey.ID:X}:keywordsToRemove=Skyrim.esm|{game.Keyword("ArmorLight").ID:X}");
    }

    [Fact]
    public void PatcherConfigWritesAKidFileForEachGroupAndAChosenOneFileFormatOneFileForThemAll()
    {
        using var game = new SkyrimMo2(Keywords);
        var plate = PlateCuirass(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var vendor = game.Keyword("VendorItemArmor");
        static string Key(FormKey k) => $"{k.ModKey.FileName}|0x{k.ID:X}";

        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey]), new AddManualEdit(new Edit(plate.FormKey, new AddKeyword(new KeywordForm(vendor))))]);
        var unchosen = ExportRun.Write(session, ExportFormat.PatcherConfig, game.Tree.Path("none"), "Out", zip: false);
        ChooseKidAndSkyPatcher(session);
        var kid = ExportRun.Write(session, ExportFormat.PatcherConfig, game.Tree.Path("kid"), "Out", zip: false);
        session.ChooseFormat(new EditType(nameof(AddKeyword), "Armor"), "okt");
        session.ChooseFormat(new EditType(nameof(RemoveKeyword), "Armor"), "okt");
        var okt = ExportRun.Write(session, ExportFormat.PatcherConfig, game.Tree.Path("okt"), "Out", zip: false);

        session.Plan(ExportFormat.PatcherConfig).NotExported.ShouldBeEmpty();
        unchosen.Files.ShouldBeEmpty();
        unchosen.Problems.ShouldBeEmpty();
        kid.Problems.ShouldBeEmpty();
        kid.Files.ShouldBe(["Manual - Armory_KID.ini", "Vanilla - Armory_KID.ini", "SKSE/Plugins/SkyPatcher/armor/Vanilla/Armory.esp.ini"]);
        game.Tree.Lines("kid/Manual - Armory_KID.ini").ShouldContain($"Keyword = VendorItemArmor|Armor|0x{plate.FormKey.ID:X}~Armory.esp|NONE|100");
        game.Tree.Lines("kid/Vanilla - Armory_KID.ini").ShouldContain($"Keyword = ArmorHeavy|Armor|0x{plate.FormKey.ID:X}~Armory.esp|NONE|100");
        okt.Problems.ShouldBeEmpty();
        okt.Files.ShouldBe(["SKSE/Plugins/OutfitKeywordTagger/Edits.json"]);
        var entry = JsonNode.Parse(File.ReadAllText(game.Tree.Path("okt/SKSE/Plugins/OutfitKeywordTagger/Edits.json")))!["armors"]![Key(plate.FormKey)]!;
        entry["add"]!.AsArray().Select(n => n!.GetValue<string>()).ShouldBe([Key(game.Keyword("ArmorHeavy")), Key(vendor)], ignoreOrder: true);
        entry["remove"]!.AsArray().Select(n => n!.GetValue<string>()).ShouldBe([Key(game.Keyword("ArmorLight"))]);
    }

    [Fact]
    public void SlotsExportedToSkyPatcherReadBackAsTheSameSlotsOnceInstalled()
    {
        using var game = new SkyrimMo2(Keywords);
        var plate = PlateCuirass(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        session.Do([new AddManualEdit(new Edit(plate.FormKey, new AddBipedSlot(52))), new AddManualEdit(new Edit(plate.FormKey, new RemoveBipedSlot(32)))]);
        session.ChooseFormat(new EditType(nameof(AddBipedSlot), "Armor"), "skypatcher");
        session.ChooseFormat(new EditType(nameof(RemoveBipedSlot), "Armor"), "skypatcher");
        const string Path = "SKSE/Plugins/SkyPatcher/armor/Manual/Armory.esp.ini";

        var result = ExportRun.Write(session, ExportFormat.PatcherConfig, game.Tree.Path("out"), "Out", zip: false);
        result.Problems.ShouldBeEmpty();
        game.Tree.Lines($"out/{Path}").ShouldContain($"filterByArmors=Armory.esp|{plate.FormKey.ID:X}:bipedSlotsToAdd=22:bipedSlotsToRemove=2");
        game.Files("Out", Path, File.ReadAllText(game.Tree.Path($"out/{Path}")));
        var installed = SkyrimMo2.Open(game.Write(), new Project(modlist.Id, []));
        var armor = installed.Records.Kinds.Single(k => k.Name == "Armor");

        installed.EffectiveSlots(armor, installed.Records.Catalog(armor).Records)[plate.FormKey]!.ShouldBe([52]);
    }

    private static void ChooseKidAndSkyPatcher(ProjectSession session)
    {
        session.ChooseFormat(new EditType(nameof(AddKeyword), "Armor"), "kid");
        session.ChooseFormat(new EditType(nameof(RemoveKeyword), "Armor"), "skypatcher");
    }

    // a heavy body armor wrongly keyworded light
    private static Armor PlateCuirass(SkyrimMo2 game)
    {
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        plate.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor, FirstPersonFlags = BipedObjectFlag.Body };
        plate.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        return plate;
    }
}
