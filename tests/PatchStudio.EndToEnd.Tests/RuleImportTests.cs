// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

public sealed class RuleImportTests
{
    private const string Armor = "SKSE/Plugins/SkyPatcher/armor/Tweaks/vendor.ini";

    [Fact]
    public void AnImportedFileBecomesTheProjectsRulesWhileItsFrameworkStillRunsTheInstalledFile()
    {
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor", "TweaksOwnKeyword");
        var (light, vendor, own) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"), game.Keyword("TweaksOwnKeyword"));
        var leather = game.Mod("Armory").Armors.AddNew("Leather");
        leather.Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", Armor, $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X},Skyrim.esm|{own.ID:X}\n");
        game.Files("Chances", "Chance_KID.ini", $"Keyword = VendorItemArmor|Armor|0x{light.ID:X}~Skyrim.esm|NONE|50\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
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

        var step = session.ImportSteps([tweaks]).ShouldHaveSingleItem();
        (step.Name, step.Target, step.Run.Generator).ShouldBe(("SkyPatcher", "skypatcher", "import:rules"));
        step.Run.Settings["files"].ShouldBeAssignableTo<IReadOnlyList<TableRow>>().ShouldBe([new TableRow([tweaks.Path, "Tweaks"])]);
        var replay = session.Import([tweaks]);

        step.Actions.OfType<AddRule>().ShouldHaveSingleItem().Rule.Changes.ShouldBe([new HasTrait("vanilla:VendorItemArmor"), ownAdded]);
        session.Active.ShouldNotBeNull().Run.ShouldNotBeNull().Generator.ShouldBe("import:rules");
        var still = session.LayerProblems.Select(p => p.Problem).OfType<LayerSupersedes>().ShouldHaveSingleItem();
        (still.Layer, still.Records).ShouldBe(("SkyPatcher", 1));
        still.Items.ShouldBe([new Superseded(SupersededKind.File, tweaks.Path, SupersededReason.Imported) { Mod = "Tweaks" }]);
        replay.All.Select(e => e.Edit).ShouldBe([new Edit(leather.FormKey, added), new Edit(leather.FormKey, ownAdded)], ignoreOrder: true);
        replay.All.Select(e => e.Origin.Own()).ShouldAllBe(o => o != null && o.Rule.Source == tweaks.Rules.Single().Source);
        replay.Traits[leather.FormKey].Keys.ShouldBe(["vanilla:VendorItemArmor"]);
        session.RuleFiles().ShouldContain(f => f.Path == tweaks.Path);
        session.Undo().All.ShouldBeEmpty();
        session.Baseline(context).Where(e => e.Origin is RuntimeOrigin { Framework: "SkyPatcher" }).Select(e => e.Edit.Change).ShouldBe([added, ownAdded], ignoreOrder: true);
    }

    [Fact]
    public void AFileTakenInFromAFolderIsNeverNamedStillActiveThoughTheModlistInstallsOneAtTheSamePath()
    {
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor");
        var (light, vendor) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"));
        var leather = game.Mod("Armory").Armors.AddNew("Leather");
        leather.Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var rule = $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\n";
        game.Files("Tweaks", Armor, rule);
        game.Tree.File($"Mine/{Armor}", rule);
        var session = SkyrimMo2.Open(game.Write(), Project.Of([]));

        var steps = session.StepsOf(session.Promote(session.RuleFilesIn(game.Tree.Path("Mine"))), ImportGenerator.Folder);
        session.Generate([.. steps.Select((s, i) => ($"f{i}", s))]);

        session.Project.Layers.ShouldContain(l => l.Run != null && l.Run.Generator == ImportGenerator.Folder && l.Run.Inputs.Files.Count > 0);
        session.LayerProblems.Select(p => p.Problem).OfType<LayerSupersedes>().ShouldBeEmpty();
    }

    [Fact]
    public void WithPluginsOnlyTheFrameworkNoLongerReadsTheImportedFileAndItIsNotNamedAsStillActive()
    {
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor");
        var (light, vendor) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"));
        var leather = game.Mod("Armory").Armors.AddNew("Leather");
        leather.Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", Armor, $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\n");
        var session = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var context = session.Contexts(session.Records.Kind("Armor"), session.Records.Catalog(session.Records.Kind("Armor")).Records).Single();
        session.Import([.. session.RuleFiles()]);
        session.LayerProblems.Select(p => p.Problem).OfType<LayerSupersedes>().ShouldHaveSingleItem();

        session.Edit(p => p with { PluginsOnly = true });

        session.LayerProblems.Select(p => p.Problem).OfType<LayerSupersedes>().ShouldBeEmpty();
        session.Baseline(context).Where(e => e.Origin is RuntimeOrigin).ShouldBeEmpty();
        session.Replay.All.Select(e => e.Edit).ShouldBe([new Edit(leather.FormKey, new AddKeyword(new KeywordForm(vendor)))]);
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
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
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
        var session = SkyrimMo2.Open(modlist, Project.Of([]));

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
        var session = SkyrimMo2.Open(modlist, Project.Of([]));

        var files = session.RuleFilesIn(game.Tree.Path("Armor Patch"));
        var actions = RuleImport.Actions(session.Promote(files));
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
        var session = SkyrimMo2.Open(modlist, Project.Of([]));

        var file = session.RuleFilesIn(game.Tree.Path("Armor Patch")).ShouldHaveSingleItem();
        var replay = session.Do(RuleImport.Actions(session.Promote([file])));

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
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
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
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        var told = new List<double>();

        session.Promote([.. session.RuleFiles()], new Told(told)).ShouldHaveSingleItem().Rules.Count.ShouldBe(2);

        told.ShouldBe([0.5, 1]);
    }

    private sealed class Told(List<double> told) : IProgress<double>
    {
        public void Report(double value) => told.Add(value);
    }
}
