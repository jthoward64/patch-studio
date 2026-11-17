// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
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
        var result = ExportRun.Write(session, [ExportPresets.Plugin], game.Tree.Path("out"), "Out", zip: false);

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
    public void TheFrameworksPresetSplitsAKeywordSwapBetweenKIDAndSkyPatcherWithNoPluginLeft()
    {
        using var game = new SkyrimMo2(Keywords);
        var plate = PlateCuirass(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));

        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var result = ExportRun.Write(session, [ExportPresets.Frameworks], game.Tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe(["Out_KID.ini", "SKSE/Plugins/SkyPatcher/armor/Out.ini"]);
        game.Tree.Lines("out/Out_KID.ini").ShouldContain($"Keyword = ArmorHeavy|Armor|0x{plate.FormKey.ID:X}~Armory.esp|NONE|100");
        game.Tree.Lines("out/SKSE/Plugins/SkyPatcher/armor/Out.ini").ShouldContain(
            $"filterByArmors=Armory.esp|{plate.FormKey.ID:X}:keywordsToRemove=Skyrim.esm|{game.Keyword("ArmorLight").ID:X}");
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
