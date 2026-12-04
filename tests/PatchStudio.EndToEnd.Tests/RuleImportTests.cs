// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

public sealed class RuleImportTests
{
    private const string Armor = "SKSE/Plugins/SkyPatcher/armor/Tweaks/vendor.ini";

    [Fact]
    public void AnImportedFileBecomesTheProjectsRulesAndItsFrameworkStopsRunningItInTheEditorUntilUndone()
    {
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor", "TweaksOwnKeyword");
        var (light, vendor, own) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"), game.Keyword("TweaksOwnKeyword"));
        var leather = game.Mod("Armory").Armors.AddNew("Leather");
        leather.Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", Armor, $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X},Skyrim.esm|{own.ID:X}\n");
        game.Files("Chances", "Chance_KID.ini", $"Keyword = VendorItemArmor|Armor|0x{light.ID:X}~Skyrim.esm|NONE|50\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var context = session.Contexts(session.Records.Kind("Armor"), session.Records.Catalog(session.Records.Kind("Armor")).Records).Single();
        var added = new AddKeyword(new KeywordForm(vendor));

        var files = session.RuleFiles();
        var tweaks = files.Single(f => f.Path.EndsWith("vendor.ini", StringComparison.OrdinalIgnoreCase));
        tweaks.Framework.ShouldBe("SkyPatcher");
        tweaks.Mod.ShouldBe("Tweaks");
        tweaks.Unimportable.ShouldBeNull();
        session.EditsOf(tweaks).ShouldBe(2);
        files.Single(f => f.Path.EndsWith("Chance_KID.ini", StringComparison.OrdinalIgnoreCase)).Unimportable.ShouldNotBeNull().ShouldContain("chance", Case.Sensitive);
        var ownAdded = new AddKeyword(new KeywordForm(own));
        session.Baseline(context).Select(e => e.Edit.Change).ShouldContain(added);

        var actions = session.ImportActions([tweaks]);
        var replay = session.Do(actions);

        actions.OfType<AddRule>().ShouldHaveSingleItem().Rule.Changes.ShouldBe([new HasTrait("vanilla:VendorItemArmor"), ownAdded]);
        replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(leather.FormKey, added), new Edit(leather.FormKey, ownAdded)], ignoreOrder: true);
        replay.Edits.Select(e => e.Origin).OfType<ProjectOrigin>().ShouldAllBe(o => o.Rule.Source == tweaks.Rules.Single().Source);
        replay.Traits[leather.FormKey].Keys.ShouldBe(["vanilla:VendorItemArmor"]);
        session.Baseline(context).Where(e => e.Origin is RuntimeOrigin { Framework: "SkyPatcher" }).ShouldBeEmpty();
        session.RuleFiles().ShouldNotContain(f => f.Path == tweaks.Path);

        session.Undo().Edits.ShouldBeEmpty();
        session.Baseline(context).Where(e => e.Origin is RuntimeOrigin { Framework: "SkyPatcher" }).Select(e => e.Edit.Change).ShouldBe([added, ownAdded], ignoreOrder: true);
    }

    [Fact]
    public void AnExportCanSwitchOffTheFilesTheProjectTookInWithEmptyCopiesThatWinOverTheirMods()
    {
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor");
        var (light, vendor) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"));
        var leather = game.Mod("Armory").Armors.AddNew("Leather");
        leather.Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", Armor, $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        session.Do(session.ImportActions([.. session.RuleFiles()]));

        var kept = ExportRun.Write(session, ExportFormat.Plugin, game.Tree.Path("kept"), "Out", zip: false);
        var (preview, _) = ExportPreview.Of(session, ExportFormat.Plugin, "Out", switchOff: true);
        var result = ExportRun.Write(session, ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false, switchOff: true);

        session.TakenIn.ShouldBe([Armor], ignoreOrder: true);
        kept.Files.ShouldBe(["Out.esp", "meta.ini"]);
        result.Files.ShouldBe(["Out.esp", Armor, "meta.ini"]);
        preview.Select(f => (f.Path, f.Text)).ShouldContain((Armor, ""));
        new FileInfo(game.Tree.Path($"out/{Armor}")).Length.ShouldBe(0);
        File.ReadAllText(game.Tree.Path($"out/{ExportRun.Manifest}")).ShouldContain(Armor, Case.Sensitive);

        game.Files("Out", Armor, "");
        var installed = game.Write();
        var after = SkyrimMo2.Open(installed, new Project(installed.Id, []));
        var context = after.Contexts(after.Records.Kind("Armor"), after.Records.Catalog(after.Records.Kind("Armor")).Records).Single();
        after.Baseline(context).Where(e => e.Origin is RuntimeOrigin { Framework: "SkyPatcher" }).ShouldBeEmpty();
    }

    [Fact]
    public void TakingInOnlyTheKeywordsLeavesTheFileRunningInTheEditorForTheRestWithoutAddingTheTakenKeywordAgain()
    {
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor", "TweaksOwnKeyword");
        var (light, vendor, own) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"), game.Keyword("TweaksOwnKeyword"));
        var leather = game.Mod("Armory").Armors.AddNew("Leather");
        leather.Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", Armor, $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X},Skyrim.esm|{own.ID:X}\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var context = session.Contexts(session.Records.Kind("Armor"), session.Records.Catalog(session.Records.Kind("Armor")).Records).Single();
        var promoted = session.Promote([.. session.RuleFiles()]);
        var traits = new ImportGroup(ImportGroupKind.Traits, session.Patchers.FindTrait("vanilla:VendorItemArmor")!.GroupName);
        var keywords = new ImportGroup(ImportGroupKind.Keywords);

        ImportGroups.In(promoted, session.Patchers).ShouldBe([(traits, 1), (keywords, 1)]);
        var actions = RuleImport.Actions(promoted, c => ImportGroups.Of(c, session.Patchers) == keywords);
        var replay = session.Do(actions);

        actions.ShouldHaveSingleItem().ShouldBeOfType<AddRule>().Rule.Changes.ShouldBe([new AddKeyword(new KeywordForm(own))]);
        replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(leather.FormKey, new AddKeyword(new KeywordForm(own)))]);
        session.Baseline(context).Where(e => e.Origin is RuntimeOrigin { Framework: "SkyPatcher" }).Select(e => e.Edit.Change)
            .ShouldBe([new AddKeyword(new KeywordForm(vendor))]);
        RuleImport.Actions(promoted).OfType<IgnoreRuleFiles>().ShouldHaveSingleItem().Files.ShouldBe([Armor]);
    }

    [Fact]
    public void ATraitGroupNamedByAcronymIsOfferedByItsFullName()
    {
        using var game = new SkyrimMo2("ArmorLight");
        var light = game.Keyword("ArmorLight");
        game.Mod("Armory").Armors.AddNew("Leather").Keywords = [new FormLink<IKeywordGetter>(light)];
        var enchanted = game.Mod("OCF").Keywords.AddNew("OCF_HasEnchantmentT");
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", Armor, $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=OCF.esp|{enchanted.FormKey.ID:X}\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));

        ImportGroups.In(session.Promote([.. session.RuleFiles()]), session.Patchers)
            .ShouldBe([(new ImportGroup(ImportGroupKind.Traits, "Object Categorization Framework"), 1)]);
    }

    [Fact]
    public void AFolderNotInstalledIsReadByEveryFrameworkAsItsModAndTakenInWithoutHidingAnyInstalledFile()
    {
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor", "TweaksOwnKeyword");
        var (light, vendor, own) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"), game.Keyword("TweaksOwnKeyword"));
        var leather = game.Mod("Armory").Armors.AddNew("Leather");
        leather.Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Tree.File("Armor Patch/SKSE/Plugins/SkyPatcher/armor/Patch/vendor.ini", $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\n");
        game.Tree.File("Armor Patch/Patch_KID.ini", $"Keyword = TweaksOwnKeyword|Armor|0x{light.ID:X}~Skyrim.esm\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));

        var files = session.RuleFilesIn(game.Tree.Path("Armor Patch"));
        var actions = RuleImport.Actions(session.Promote(files), running: false);
        var replay = session.Do(actions);

        files.Select(f => (f.Framework, f.Mod, f.Unimportable)).ShouldBe([("Keyword Item Distributor (KID)", "Armor Patch", null), ("SkyPatcher", "Armor Patch", null)], ignoreOrder: true);
        actions.ShouldAllBe(a => a is AddRule);
        actions.Count.ShouldBe(2);
        replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(leather.FormKey, new AddKeyword(new KeywordForm(vendor))), new Edit(leather.FormKey, new AddKeyword(new KeywordForm(own)))], ignoreOrder: true);
        session.RuleFiles().ShouldBeEmpty();
    }

    [Fact]
    public void AFolderLineNamingOnlyRecordsOfAPluginNotLoadedIsLeftOutAndCounted()
    {
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor");
        var (light, vendor) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"));
        var leather = game.Mod("Armory").Armors.AddNew("Leather");
        leather.Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Tree.File("Armor Patch/SKSE/Plugins/SkyPatcher/armor/Patch/vendor.ini",
            $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\nfilterByArmors=Missing.esp|800:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));

        var file = session.RuleFilesIn(game.Tree.Path("Armor Patch")).ShouldHaveSingleItem();
        var replay = session.Do(RuleImport.Actions(session.Promote([file]), running: false));

        (file.Rules.Count, file.Unmatched).ShouldBe((1, 1));
        file.Rules.ShouldHaveSingleItem().Source!.Line.ShouldBe(1);
        replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(leather.FormKey, new AddKeyword(new KeywordForm(vendor)))]);
    }

    [Fact]
    public void AFolderFileNamedForAPluginNotLoadedIsSkippedAsSkyPatcherSkipsItWhileTheSameFilePickedIsRead()
    {
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor");
        var (light, vendor) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"));
        game.Mod("Armory").Armors.AddNew("Leather").Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var file = game.Tree.File("Armor Patch/SKSE/Plugins/SkyPatcher/armor/Patch/Missing.esp.ini", $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        const string Placed = "SKSE/Plugins/SkyPatcher/armor/Patch/Missing.esp.ini";

        session.RuleFilesIn(game.Tree.Path("Armor Patch")).ShouldBeEmpty();
        var picked = session.RuleFilesPicked("skypatcher", new Dictionary<string, string> { [Placed] = file }).ShouldHaveSingleItem();

        (picked.Path, picked.Mod, picked.Rules.Count).ShouldBe((Placed, "Patch", 1));
        session.RuleFiles().ShouldBeEmpty();
    }

    [Fact]
    public void PromotingReportsTheShareOfRulesDoneAfterEachRule()
    {
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor");
        var (light, vendor) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"));
        game.Mod("Armory").Armors.AddNew("Leather").Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", Armor, $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\nfilterByKeywords=Skyrim.esm|{vendor.ID:X}:keywordsToAdd=Skyrim.esm|{light.ID:X}\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var told = new List<double>();

        session.Promote([.. session.RuleFiles()], new Told(told)).ShouldHaveSingleItem().Rules.Count.ShouldBe(2);

        told.ShouldBe([0.5, 1]);
    }

    private sealed class Told(List<double> told) : IProgress<double>
    {
        public void Report(double value) => told.Add(value);
    }
}
