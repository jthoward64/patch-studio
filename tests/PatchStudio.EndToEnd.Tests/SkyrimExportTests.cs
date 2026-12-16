// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Nodes;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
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
        var session = SkyrimMo2.Open(modlist, Project.Of([]));

        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var replay = session.Do(Accepting(session, plate.FormKey, "vanilla:suggest"));
        var result = session.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        replay.Problems.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe(["Out.esp", "meta.ini"]);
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
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey]), new SetFlag(FlagKind.Done, [plate.FormKey])]);
        var path = game.Tree.Path("Armory");

        ProjectFolder.Save(path, session.Project);
        var loaded = ProjectFolder.Load(path).Unwrap();
        var reopened = SkyrimMo2.Open(modlist, loaded.Project);

        loaded.ReadOnly.ShouldBeFalse();
        loaded.Project.SameAs(session.Project with { Layers = loaded.Project.Layers }).ShouldBeTrue();
        reopened.Replay.Problems.ShouldBeEmpty();
        reopened.Replay.Edits.ShouldBe(session.Replay.Edits);
        reopened.Replay.Flags.ShouldBe(session.Replay.Flags);
        ProjectFolder.Save(path + ".again", reopened.Project);
        foreach (var file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
        {
            File.ReadAllText(path + ".again" + file[path.Length..]).ShouldBe(File.ReadAllText(file), file);
        }
    }

    [Fact]
    public void ATraitInASkyPatcherLayerWritesItsKeywordSwapToTheLayersOneFile()
    {
        using var game = new SkyrimMo2(Keywords);
        var plate = PlateCuirass(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));

        session.IntoNewLayer("skypatcher");
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var result = session.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        var file = result.Files.Where(f => f != "meta.ini").ShouldHaveSingleItem();
        string.Join("\n", game.Tree.Lines($"out/{file}")).ShouldContain($"filterByArmors=Armory.esp|{plate.FormKey.ID:X}");
        string.Join("\n", game.Tree.Lines($"out/{file}")).ShouldContain($"keywordsToRemove=Skyrim.esm|{game.Keyword("ArmorLight").ID:X}");
    }

    [Fact]
    public void EachTargetInUseWritesOneFileUnderItsOutputName()
    {
        using var game = new SkyrimMo2(Keywords);
        var plate = PlateCuirass(game);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        var vendor = game.Keyword("VendorItemArmor");
        static string Key(FormKey k) => $"{k.ModKey.FileName}|0x{k.ID:X}";

        session.Do([new AddRule(new Edit(plate.FormKey, new SetName("Plate")))]);
        session.IntoNewLayer("kid");
        session.Do([new AddRule(new Edit(plate.FormKey, new AddKeyword(new KeywordForm(vendor))))]);
        session.IntoNewLayer("okt");
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        session.Edit(p => p with { OutputNames = new Dictionary<string, string> { ["kid"] = "Keywords" } });
        var result = session.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe(["Out.esp", "Keywords_KID.ini", "SKSE/Plugins/OutfitKeywordTagger/Edits.json", "meta.ini"], ignoreOrder: true);
        game.Tree.Lines("out/Keywords_KID.ini").ShouldContain($"Keyword = VendorItemArmor|Armor|0x{plate.FormKey.ID:X}~Armory.esp|NONE|100");
        var entry = JsonNode.Parse(File.ReadAllText(game.Tree.Path("out/SKSE/Plugins/OutfitKeywordTagger/Edits.json")))!["armors"]![Key(plate.FormKey)]!;
        entry["add"]!.AsArray().Select(n => n!.GetValue<string>()).ShouldBe([Key(game.Keyword("ArmorHeavy"))]);
        entry["remove"]!.AsArray().Select(n => n!.GetValue<string>()).ShouldBe([Key(game.Keyword("ArmorLight"))]);
        using var plugin = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        plugin.Armors.ShouldHaveSingleItem().Name!.String.ShouldBe("Plate");
    }

    [Fact]
    public void SlotsExportedToSkyPatcherReadBackAsTheSameSlotsOnceInstalled()
    {
        using var game = new SkyrimMo2(Keywords);
        var plate = PlateCuirass(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        session.IntoNewLayer("skypatcher");
        session.Do([new AddRule(new Edit(plate.FormKey, new AddBipedSlot(52))), new AddRule(new Edit(plate.FormKey, new RemoveBipedSlot(32)))]);
        const string Path = "SKSE/Plugins/SkyPatcher/armor/Out/Armory.esp.ini";

        var result = session.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);
        result.Problems.ShouldBeEmpty();
        game.Tree.Lines($"out/{Path}").ShouldContain($"filterByArmors=Armory.esp|{plate.FormKey.ID:X}:bipedSlotsToAdd=22:bipedSlotsToRemove=2");
        game.Files("Out", Path, File.ReadAllText(game.Tree.Path($"out/{Path}")));
        var installed = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var armor = installed.Records.Kind("Armor");

        installed.SlotsListed(armor)[plate.FormKey]!.ShouldBe([52]);
    }

    [Fact]
    public void AFilteredRuleExportedToSkyPatcherAsARuleReachesAnArmorAModAddsLater()
    {
        using var game = new SkyrimMo2(Keywords);
        var plate = PlateCuirass(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        var (light, cuirass, heavy, vendor) = (game.Keyword("ArmorLight"), game.Keyword("ArmorCuirass"), game.Keyword("ArmorHeavy"), game.Keyword("VendorItemArmor"));
        var filter = new AllOf(
        [
            new RecordTypeIs("Armor"),
            new AnyOf([new HasKeyword(new KeywordForm(light)), new HasKeyword(new KeywordForm(cuirass))]),
            new Negated(new HasKeyword(new KeywordForm(heavy))),
        ]);
        session.IntoNewLayer("skypatcher");
        session.Do([new AddRule(new Rule(filter, [new AddKeyword(new KeywordForm(vendor))]))]);
        const string Path = "SKSE/Plugins/SkyPatcher/armor/Out/Rules.ini";

        var plan = session.Plan(ExportFormat.Plugin);
        var result = session.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        plan.Notes.ShouldBeEmpty();
        plan.Rules.ShouldHaveSingleItem();
        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe([Path, "meta.ini"]);
        game.Tree.Lines($"out/{Path}").ShouldContain(
            $"filterByKeywordsOr=Skyrim.esm|{light.ID:X},Skyrim.esm|{cuirass.ID:X}:filterByKeywordsExcluded=Skyrim.esm|{heavy.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X}");
        game.Files("Out", Path, File.ReadAllText(game.Tree.Path($"out/{Path}")));
        var later = game.Mod("Later");
        var leather = later.Armors.AddNew("LeatherCuirass");
        leather.Keywords = [new FormLink<IKeywordGetter>(light)];
        var robe = later.Armors.AddNew("Robe");
        var hybrid = later.Armors.AddNew("HybridCuirass");
        hybrid.Keywords = [new FormLink<IKeywordGetter>(light), new FormLink<IKeywordGetter>(heavy)];
        var installed = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var armor = installed.Records.Kind("Armor");
        var given = installed.Contexts(armor, installed.Records.Catalog(armor).Records)
            .ToDictionary(c => c.FormKey, c => installed.Baseline(c).Select(e => e.Edit.Change).ToList());

        given[plate.FormKey].ShouldBe([new AddKeyword(new KeywordForm(vendor))]);
        given[leather.FormKey].ShouldBe([new AddKeyword(new KeywordForm(vendor))]);
        given[robe.FormKey].ShouldBeEmpty();
        given[hybrid.FormKey].ShouldBeEmpty();
    }

    [Fact]
    public void AFilteredRuleExportedToKidAsARuleReachesAnArmorAModAddsLater()
    {
        using var game = new SkyrimMo2(Keywords);
        var plate = PlateCuirass(game);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        var (light, cuirass, heavy, vendor) = (game.Keyword("ArmorLight"), game.Keyword("ArmorCuirass"), game.Keyword("ArmorHeavy"), game.Keyword("VendorItemArmor"));
        var filter = new AllOf(
        [
            new RecordTypeIs("Armor"),
            new AnyOf([new HasKeyword(new KeywordForm(light)), new HasKeyword(new KeywordForm(cuirass))]),
            new Negated(new HasKeyword(new KeywordForm(heavy))),
        ]);
        session.IntoNewLayer("kid");
        session.Do([new AddRule(new Rule(filter, [new AddKeyword(new KeywordForm(vendor))]))]);
        const string Path = "Out_KID.ini";

        var plan = session.Plan(ExportFormat.Plugin);
        var result = session.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        // KID also reads each keyword on an enchantment's costliest effect
        var note = plan.Notes.ShouldHaveSingleItem().ShouldBeOfType<RuleReadsDifferently>();
        note.OnlyInGame.ShouldBe([new EffectHasKeyword(new KeywordForm(light)), new EffectHasKeyword(new KeywordForm(cuirass)), new EffectHasKeyword(new KeywordForm(heavy))], ignoreOrder: true);
        note.OnlyInRule.ShouldBeEmpty();
        plan.Rules.ShouldHaveSingleItem();
        result.Problems.ShouldBe(plan.Notes);
        result.Files.ShouldBe([Path, "meta.ini"]);
        game.Tree.Lines($"out/{Path}").ShouldContain(
            $"Keyword = VendorItemArmor|Armor|0x{light.ID:X}~Skyrim.esm,0x{cuirass.ID:X}~Skyrim.esm,-0x{heavy.ID:X}~Skyrim.esm|NONE|100");
        game.Files("Out", Path, File.ReadAllText(game.Tree.Path($"out/{Path}")));
        var later = game.Mod("Later");
        var leather = later.Armors.AddNew("LeatherCuirass");
        leather.Keywords = [new FormLink<IKeywordGetter>(cuirass)];
        var hybrid = later.Armors.AddNew("HybridCuirass");
        hybrid.Keywords = [new FormLink<IKeywordGetter>(light), new FormLink<IKeywordGetter>(heavy)];
        var robe = later.Armors.AddNew("Robe");
        var installed = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var armor = installed.Records.Kind("Armor");
        var given = installed.Contexts(armor, installed.Records.Catalog(armor).Records)
            .ToDictionary(c => c.FormKey, c => installed.Baseline(c).Select(e => e.Edit.Change).ToList());

        given[plate.FormKey].ShouldBe([new AddKeyword(new KeywordForm(vendor))]);
        given[leather.FormKey].ShouldBe([new AddKeyword(new KeywordForm(vendor))]);
        given[hybrid.FormKey].ShouldBeEmpty();
        given[robe.FormKey].ShouldBeEmpty();
    }

    [Fact]
    public void AFilteredNpcRuleExportedToSpidAsARuleReachesAnNpcAModAddsLaterNotingWhatSpidAlsoReads()
    {
        using var game = new SkyrimMo2("GuardKw", "ActorTypeUndead", "Marked");
        var (guardKw, undead, marked) = (game.Keyword("GuardKw"), game.Keyword("ActorTypeUndead"), game.Keyword("Marked"));
        var town = game.Mod("Town");
        var guard = town.Npcs.AddNew("Guard");
        guard.Keywords = [new FormLink<IKeywordGetter>(guardKw)];
        var draugr = town.Npcs.AddNew("DraugrGuard");
        draugr.Keywords = [new FormLink<IKeywordGetter>(guardKw), new FormLink<IKeywordGetter>(undead)];
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        var (hasGuard, hasUndead) = (new HasKeyword(new KeywordForm(guardKw)), new HasKeyword(new KeywordForm(undead)));
        session.IntoNewLayer("spid");
        session.Do([new AddRule(new Rule(new AllOf([new RecordTypeIs("Npc"), hasGuard, new Negated(hasUndead)]), [new AddKeyword(new KeywordForm(marked))]))]);
        const string Path = "Out_DISTR.ini";

        var plan = session.Plan(ExportFormat.Plugin);
        var result = session.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        // SPID's string filters also match the race's keywords and an NPC named as the keyword
        var note = plan.Notes.ShouldHaveSingleItem().ShouldBeOfType<RuleReadsDifferently>();
        note.OnlyInGame.ShouldBe(
            [
                new LinkedRecord(RecordLink.Race, "Race", hasGuard), new TextMatches(TextSource.Name, TextMatch.Equals, "GuardKw", TextCase.AsciiInsensitive),
                new LinkedRecord(RecordLink.Race, "Race", hasUndead), new TextMatches(TextSource.Name, TextMatch.Equals, "ActorTypeUndead", TextCase.AsciiInsensitive),
            ],
            ignoreOrder: true);
        note.OnlyInRule.ShouldBeEmpty();
        plan.Rules.ShouldHaveSingleItem();
        result.Problems.ShouldBe(plan.Notes);
        result.Files.ShouldBe([Path, "meta.ini"]);
        game.Tree.Lines($"out/{Path}").ShouldContain("Keyword = Marked|GuardKw,-ActorTypeUndead|NONE|NONE");
        game.Files("Out", Path, File.ReadAllText(game.Tree.Path($"out/{Path}")));
        var later = game.Mod("Later");
        var recruit = later.Npcs.AddNew("Recruit");
        recruit.Keywords = [new FormLink<IKeywordGetter>(guardKw)];
        var hermit = later.Npcs.AddNew("Hermit");
        var installed = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var npc = installed.Records.Kind("Npc");
        var given = installed.Contexts(npc, installed.Records.Catalog(npc).Records)
            .ToDictionary(c => c.FormKey, c => installed.Baseline(c).Select(e => e.Edit.Change).ToList());

        given[guard.FormKey].ShouldBe([new AddKeyword(new KeywordForm(marked))]);
        given[recruit.FormKey].ShouldBe([new AddKeyword(new KeywordForm(marked))]);
        given[draugr.FormKey].ShouldBeEmpty();
        given[hermit.FormKey].ShouldBeEmpty();
    }

    [Theory]
    [InlineData("skypatcher", "SKSE/Plugins/SkyPatcher/armor/Out/Rules.ini")]
    [InlineData("kid", "Out_KID.ini")]
    public void ARuleOverSlotsAPluginAndArmorRatingExportsAsOneLineFindingTheSameRecordsNotingWhatTheFrameworkReadsOtherwise(string writer, string path)
    {
        using var game = new SkyrimMo2(Keywords);
        var (light, vendor) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"));
        Armor Made(SkyrimMod mod, string id, BipedObjectFlag slot)
        {
            var armor = mod.Armors.AddNew(id);
            (armor.BodyTemplate, armor.ArmorRating) = (new BodyTemplate { FirstPersonFlags = slot }, 40);
            armor.Keywords = [new FormLink<IKeywordGetter>(light)];
            return armor;
        }
        var armory = game.Mod("Armory");
        var plate = Made(armory, "PlateCuirass", BipedObjectFlag.Body);
        var helmet = Made(armory, "PlateHelmet", BipedObjectFlag.Head);
        var other = Made(game.Mod("Other"), "OtherCuirass", BipedObjectFlag.Body);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        var filter = new AllOf(
        [
            new RecordTypeIs("Armor"),
            new HasKeyword(new KeywordForm(light)),
            new AnyOf([new HasBipedSlot(32)]),
            new AnyOf([new DefinedIn("Armory.esp", TextCase.AsciiInsensitive)]),
            .. writer == "kid" ? [new InRange(RecordField.ArmorRating, 10, null)] : Array.Empty<RuleFilter>(),
        ]);
        session.IntoNewLayer(writer);
        session.Do([new AddRule(new Rule(filter, [new AddKeyword(new KeywordForm(vendor))]))]);

        var plan = session.Plan(ExportFormat.Plugin);
        var result = session.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        // KID also reads the keyword on an enchantment's costliest effect; SkyPatcher matches the plugin's name in its case
        var info = plan.Rules.ShouldHaveSingleItem().Writer.Info;
        plan.Notes.ShouldBe([writer == "kid"
            ? new RuleReadsDifferently(1, info, [new EffectHasKeyword(new KeywordForm(light))], [])
            : new RuleReadsDifferently(1, info, [new DefinedIn("Armory.esp", TextCase.Exact)], [new DefinedIn("Armory.esp", TextCase.AsciiInsensitive)])]);
        result.Problems.ShouldBe(plan.Notes);
        game.Tree.Lines($"out/{path}").ShouldContain(writer == "kid"
            ? $"Keyword = VendorItemArmor|Armor|0x{light.ID:X}~Skyrim.esm+Armory.esp|32,AR(10/999999999)|100"
            : $"filterByKeywords=Skyrim.esm|{light.ID:X}:restrictToBipedSlots=2:filterByModNames=Armory.esp:keywordsToAdd=Skyrim.esm|{vendor.ID:X}");
        game.Files("Out", path, File.ReadAllText(game.Tree.Path($"out/{path}")));
        var installed = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var armor = installed.Records.Kind("Armor");
        var given = installed.Contexts(armor, installed.Records.Catalog(armor).Records)
            .ToDictionary(c => c.FormKey, c => installed.Baseline(c).Select(e => e.Edit.Change).ToList());

        given[plate.FormKey].ShouldBe([new AddKeyword(new KeywordForm(vendor))]);
        given[helmet.FormKey].ShouldBeEmpty();
        given[other.FormKey].ShouldBeEmpty();
    }

    [Fact]
    public void ARuleOverSeveralSlotsGoesToKidRecordByRecordAndSaysWhy()
    {
        using var game = new SkyrimMo2(Keywords);
        PlateCuirass(game);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        var filter = new AllOf([new RecordTypeIs("Armor"), new AnyOf([new HasBipedSlot(32), new HasBipedSlot(30)])]);
        session.IntoNewLayer("kid");
        session.Do([new AddRule(new Rule(filter, [new AddKeyword(new KeywordForm(game.Keyword("VendorItemArmor")))]))]);

        var plan = session.Plan(ExportFormat.Plugin);

        plan.Rules.ShouldBeEmpty();
        plan.Notes.ShouldHaveSingleItem();
    }

    [Fact]
    public void KeywordsExportedToOutfitKeywordTaggerImportBackAsTheSameEdits()
    {
        using var game = new SkyrimMo2(Keywords);
        var plate = PlateCuirass(game);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        Edit[] edits =
        [
            new(plate.FormKey, new AddKeyword(new KeywordForm(game.Keyword("VendorItemArmor")))),
            new(plate.FormKey, new RemoveKeyword(new KeywordForm(game.Keyword("ArmorLight")))),
        ];
        session.IntoNewLayer("okt");
        session.Do([.. edits.Select(e => new AddRule(e))]);
        const string Path = "SKSE/Plugins/OutfitKeywordTagger/Edits.json";
        session.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false).Problems.ShouldBeEmpty();
        game.Files("Out", Path, File.ReadAllText(game.Tree.Path($"out/{Path}")));
        var installed = SkyrimMo2.Open(game.Write(), Project.Of([]));

        var imported = PatcherImport.Run(installed.Patchers.Importers.ShouldHaveSingleItem()).Unwrap();

        imported.Carried.ShouldBeEmpty();
        installed.Do(imported.Actions).Edits.Select(e => e.Edit).ShouldBe(edits, ignoreOrder: true);
    }

    [Fact]
    public void ACreatedLocationIsRefusedInASkyPatcherLayerAndComesOutInThePluginWithItsCellBesideTheSkyPatcherFile()
    {
        using var game = new SkyrimMo2(Keywords);
        var mod = game.Mod("Hamlet");
        var hold = mod.Locations.AddNew("HoldLocation");
        var inn = new Cell(mod) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        var cellar = new Cell(mod) { EditorID = "Cellar", Flags = Cell.Flag.IsInteriorCell };
        mod.Cells.Records.Add(new CellBlock
        {
            BlockNumber = 0,
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [inn, cellar] }],
        });
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableCellPatching=1\niEnableLocationPatching=1\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        var cells = session.Records.Kind("Cell");
        var innContext = session.Contexts(cells, session.Records.Catalog(cells).Records.Where(r => r.FormKey == inn.FormKey));
        var located = NewLocations.Plan(session.Project, session.Modlist.Release, "PS_Hamlet", "Hamlet", new Dictionary<RecordLink, FormKey> { [RecordLink.ParentLocation] = hold.FormKey }, innContext, session.Replay, session.Writers).Actions;
        session.IntoNewLayer("skypatcher");

        var refused = Should.Throw<InexpressibleStepException>(() => session.Do(located));
        session.Do([new AddRule(new Edit(cellar.FormKey, new SetLink(RecordLink.Location, hold.FormKey)))]);
        session.Edit(p => LayerOperations.Activate(p, Project.FirstLayer));
        session.Do(located);
        var result = session.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        refused.Creates.ShouldBeTrue();
        refused.Targets.ShouldContain(EspWriter.Id);
        result.Problems.ShouldBeEmpty();
        var written = string.Join('\n', result.Files.Where(f => f.EndsWith(".ini", StringComparison.Ordinal)).Select(f => File.ReadAllText(game.Tree.Path($"out/{f}"))));
        written.ShouldContain($"filterByCells=Hamlet.esp|{cellar.FormKey.ID:X}:location=Hamlet.esp|{hold.FormKey.ID:X}");
        written.ShouldNotContain(ProjectRecords.Plugin.FileName.String, Case.Insensitive);
        written.ShouldNotContain($"{inn.FormKey.ID:X}:");
        using var esp = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var location = esp.Locations.ShouldHaveSingleItem();
        (location.EditorID, location.Name?.String, location.ParentLocation.FormKey, location.FormKey.ModKey).ShouldBe(("PS_Hamlet", "Hamlet", hold.FormKey, esp.ModKey));
        esp.EnumerateMajorRecords<ICellGetter>().ToDictionary(c => c.FormKey, c => c.Location.FormKey)
            .ShouldBe(new Dictionary<FormKey, FormKey> { [inn.FormKey] = location.FormKey });
    }

    [Fact]
    public void AnOutfitLeveledListAndFormListTheProjectCreatesComeOutInThePluginFilledAndAKeywordItCreatesOnTheArmorGivenIt()
    {
        using var game = new SkyrimMo2(Keywords);
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass").FormKey;
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        string[] types = ["Outfit", "LeveledItem", "Keyword", "FormList"];
        var created = types.ToDictionary(t => t, t =>
        {
            var (record, actions) = NewRecords.Plan(session.Project, session.Modlist.Release, t, "PS_" + t, null, new Dictionary<RecordLink, FormKey>());
            session.Do(actions).Problems.ShouldBeEmpty();
            return record;
        });

        types.ShouldAllBe(t => CreatableKinds.Names.Contains(t));
        types.Select(t => session.Catalog(session.Records.Kind(t)).Find(created[t])?.EditorId).ShouldBe(types.Select(t => "PS_" + t));
        session.Do(
        [
            new AddRule(new Edit(created["Outfit"], new DistributeItem(cuirass))),
            new AddRule(new Edit(created["LeveledItem"], new DistributeItem(cuirass, Level: 5))),
            new AddRule(new Edit(created["FormList"], new AddToFormList(cuirass))),
            new AddRule(new Edit(cuirass, new AddKeyword(new KeywordForm(created["Keyword"])))),
        ]).Problems.ShouldBeEmpty();
        session.ExportAs(ExportFormat.Plugin, game.Tree.Path("plugin"), "Out", zip: false).Problems.ShouldBeEmpty();
        using (var esp = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("plugin/Out.esp"), SkyrimRelease.SkyrimSE))
        {
            var outfit = esp.Outfits.ShouldHaveSingleItem();
            (outfit.EditorID, outfit.FormKey.ModKey, outfit.Items!.Single().FormKey).ShouldBe(("PS_Outfit", esp.ModKey, cuirass));
            var leveled = esp.LeveledItems.ShouldHaveSingleItem();
            (leveled.EditorID, leveled.Entries!.Single().Data!.Reference.FormKey, leveled.Entries!.Single().Data!.Level).ShouldBe(("PS_LeveledItem", cuirass, (short)5));
            var list = esp.FormLists.ShouldHaveSingleItem();
            (list.EditorID, list.Items.Single().FormKey).ShouldBe(("PS_FormList", cuirass));
            var keyword = esp.Keywords.Single(k => k.EditorID == "PS_Keyword");
            esp.Armors.Single(a => a.FormKey == cuirass).Keywords!.Select(k => k.FormKey).ShouldContain(keyword.FormKey);
        }
        foreach (var _ in Enumerable.Range(0, types.Length + 1))
        {
            session.Undo();
        }
        types.ShouldAllBe(t => session.Catalog(session.Records.Kind(t)).Find(created[t]) == null);
    }

    [Fact]
    public void EveryRecordTheProjectCreatesComesOutInThePluginThoughNothingFillsOrLinksToIt()
    {
        using var game = new SkyrimMo2(Keywords);
        game.Mod("Armory").Armors.AddNew("Cuirass");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        foreach (var type in CreatableKinds.Names)
        {
            session.Do(NewRecords.Plan(session.Project, session.Modlist.Release, type, "PS_Empty" + type, null, new Dictionary<RecordLink, FormKey>()).Actions).Problems.ShouldBeEmpty();
        }

        var result = session.ExportAs(ExportFormat.Plugin, game.Tree.Path("plugin"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe(["Out.esp", "meta.ini"]);
        using var esp = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("plugin/Out.esp"), SkyrimRelease.SkyrimSE);
        esp.EnumerateMajorRecords().Select(r => r.EditorID).Where(e => e?.StartsWith("PS_Empty", StringComparison.Ordinal) ?? false).Order()
            .ShouldBe(CreatableKinds.Names.Select(t => "PS_Empty" + t).Order());
        esp.EnumerateMajorRecords().ShouldAllBe(r => r.FormKey.ModKey == esp.ModKey);
    }

    // accepting what one Recipe suggests for the armor
    private static IReadOnlyList<ApplyTrait> Accepting(ProjectSession session, FormKey armor, string recipe) =>
        SuggestionStates.Accepting(SuggestionStates.For(session.Patchers, session.Replay, [ListedRecord.Of(session, armor)], session.Modlist, TestContext.Current.CancellationToken)
            .Where(s => s.Recipe.QualifiedName == recipe));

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
