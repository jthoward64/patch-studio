// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>Records given to groups of NPCs and into lists through the Distribute section's rules, exported and read back.</summary>
public sealed class DistributionEndToEndTests
{
    [Fact]
    public void TheGroupsInstalledRulesTestNpcsForAreCountedAcrossFrameworksTheMostTestedFirst()
    {
        using var game = new SkyrimMo2("ActorTypeNPC");
        var npcKeyword = game.Keyword("ActorTypeNPC");
        var town = game.Master.Factions.AddNew("TownFaction");
        var nord = game.Master.Races.AddNew("NordRace");
        game.Master.MiscItems.AddNew("Gold001");
        Po3Tweaks(game);
        game.Files("Spid", "A_DISTR.ini", "Item = Gold001|ActorTypeNPC|TownFaction\nItem = Gold001|NONE|TownFaction,NordRace\n");
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableNPCPatching=1\n");
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher/npc/a.ini", $"filterByFactions=Skyrim.esm|{town.FormKey.ID:X}:objectsToAdd=Skyrim.esm|{town.FormKey.ID:X}=1\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));

        session.NpcGroups().ShouldBe(
        [
            (new NpcGroup(NpcGroupKind.Faction, town.FormKey), 3),
            (new NpcGroup(NpcGroupKind.Keyword, npcKeyword), 1),
            (new NpcGroup(NpcGroupKind.Race, nord.FormKey), 1),
        ]);
    }

    [Fact]
    public void AnItemGivenToAKeywordGroupExportsToSpidAsARuleThatReachesAnNpcAModAddsLater()
    {
        using var game = new SkyrimMo2("ActorTypeNPC");
        var npcKeyword = game.Keyword("ActorTypeNPC");
        var goods = game.Mod("Goods");
        var sword = goods.Weapons.AddNew("FineSword");
        var guard = goods.Npcs.AddNew("Guard");
        guard.Keywords = [new FormLink<IKeywordGetter>(npcKeyword)];
        var hermit = goods.Npcs.AddNew("Hermit");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var group = new DistributionTarget(new NpcGroup(NpcGroupKind.Keyword, npcKeyword), null, Count: 2);

        session.Do(Distributions.Give(group, [sword.FormKey], "Weapon", ProjectReplay.Rules(session.Project.Actions))).Problems.ShouldBeEmpty();
        session.ChooseFormat(new EditType(nameof(DistributeItem), "Npc"), "spid");
        var result = ExportRun.Write(session, ExportFormat.PatcherConfig, game.Tree.Path("out"), "Out", zip: false);

        Distributions.Of(ProjectReplay.Rules(session.Project.Actions), new HashSet<FormKey> { sword.FormKey }).ShouldHaveSingleItem().Target.ShouldBe(group);
        game.Tree.Lines("out/Manual_DISTR.ini").ShouldContain("Item = 0x800~Goods.esp|ActorTypeNPC|NONE|NONE|NONE|2");
        game.Files("Out", "Manual_DISTR.ini", File.ReadAllText(game.Tree.Path("out/Manual_DISTR.ini")));
        var recruit = game.Mod("Later").Npcs.AddNew("Recruit");
        recruit.Keywords = [new FormLink<IKeywordGetter>(npcKeyword)];
        result.Files.ShouldBe(["Manual_DISTR.ini", "meta.ini"]);
        var given = Given(SkyrimMo2.Open(game.Write(), new Project(modlist.Id, [])));
        given[guard.FormKey].ShouldBe([new DistributeItem(sword.FormKey, Count: 2)]);
        given[recruit.FormKey].ShouldBe([new DistributeItem(sword.FormKey, Count: 2)]);
        given[hermit.FormKey].ShouldBeEmpty();
    }

    [Fact]
    public void APerkGivenToAFactionExportsToSpidRecordByRecordForTheFactionsNpcsAndReadsBackAsTheirPerk()
    {
        using var game = new SkyrimMo2();
        var goods = game.Mod("Goods");
        var perk = goods.Perks.AddNew("Armsman");
        var bandits = goods.Factions.AddNew("BanditFaction");
        var bandit = goods.Npcs.AddNew("Bandit");
        bandit.Factions.Add(new RankPlacement { Faction = bandits.ToLink() });
        var hermit = goods.Npcs.AddNew("Hermit");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));

        session.Do(Distributions.Give(new(new NpcGroup(NpcGroupKind.Faction, bandits.FormKey), null), [perk.FormKey], "Perk", [])).Problems.ShouldBeEmpty();
        session.ChooseFormat(new EditType(nameof(AddEntry), "Npc"), "spid");
        var result = ExportRun.Write(session, ExportFormat.PatcherConfig, game.Tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldHaveSingleItem().ShouldBeOfType<RuleRecordByRecord>().Reason.ShouldBe(RuleSplitReason.WriterCannotWrite);
        const string Path = "Manual - Goods.esp_DISTR.ini";
        result.Files.ShouldBe([Path, "meta.ini"]);
        game.Files("Out", Path, File.ReadAllText(game.Tree.Path($"out/{Path}")));
        var given = Given(SkyrimMo2.Open(game.Write(), new Project(modlist.Id, [])));
        given[bandit.FormKey].ShouldBe([new AddEntry(RecordList.Perks, perk.FormKey, 1)]);
        given[hermit.FormKey].ShouldBeEmpty();
    }

    [Fact]
    public void ARecordGivenIntoAListAContainerAndAnOutfitIsWrittenIntoEachInThePlugin()
    {
        using var game = new SkyrimMo2();
        var goods = game.Mod("Goods");
        var helmet = goods.Armors.AddNew("Helmet");
        var list = goods.LeveledItems.AddNew("LItemHelmets");
        list.Entries = [];
        var chest = goods.Containers.AddNew("Chest");
        var outfit = goods.Outfits.AddNew("GuardOutfit");
        outfit.Items = [];
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));

        session.Do(
        [
            .. Distributions.Give(new(null, list.FormKey, 5, 2), [helmet.FormKey], "Armor", []),
            .. Distributions.Give(new(null, chest.FormKey, Count: 3), [helmet.FormKey], "Armor", []),
            .. Distributions.Give(new(null, outfit.FormKey), [helmet.FormKey], "Armor", []),
        ]).Problems.ShouldBeEmpty();
        var result = ExportRun.Write(session, ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        using var written = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path($"out/{result.Files.Single(f => f.EndsWith(".esp", StringComparison.Ordinal))}"), SkyrimRelease.SkyrimSE);
        var entry = written.LeveledItems.Single().Entries!.ShouldHaveSingleItem().Data!;
        (entry.Reference.FormKey, entry.Level, entry.Count).ShouldBe((helmet.FormKey, (short)5, (short)2));
        var item = written.Containers.Single().Items!.ShouldHaveSingleItem().Item;
        (item.Item.FormKey, item.Count).ShouldBe((helmet.FormKey, 3));
        written.Outfits.Single().Items!.Select(i => i.FormKey).ShouldBe([helmet.FormKey]);
    }

    [Fact]
    public void TheItemListsOutfitsDrawFromAreThoseTheyListDirectlyWithTheOutfitsListingThem()
    {
        using var game = new SkyrimMo2();
        var goods = game.Mod("Goods");
        var helmet = goods.Armors.AddNew("Helmet");
        var helmets = goods.LeveledItems.AddNew("LItemHelmets");
        var inner = goods.LeveledItems.AddNew("LItemInner");
        helmets.Entries = [new LeveledItemEntry { Data = new LeveledItemEntryData { Level = 1, Count = 1, Reference = new FormLink<IItemGetter>(inner) } }];
        var guard = goods.Outfits.AddNew("GuardOutfit");
        guard.Items = [new FormLink<IOutfitTargetGetter>(helmets), new FormLink<IOutfitTargetGetter>(helmet)];
        var captain = goods.Outfits.AddNew("CaptainOutfit");
        captain.Items = [new FormLink<IOutfitTargetGetter>(helmets)];
        var modlist = game.Write();

        var lists = Outfits.Lists(SkyrimMo2.Open(modlist, new Project(modlist.Id, [])));

        lists.Keys.ShouldBe([helmets.FormKey]);
        lists[helmets.FormKey].ShouldBe(["CaptainOutfit", "GuardOutfit"]);
    }

    private static Dictionary<FormKey, List<Change>> Given(ProjectSession installed)
    {
        var npc = installed.Records.Kind("Npc");
        return installed.Contexts(npc, installed.Records.Catalog(npc).Records).ToDictionary(c => c.FormKey, c => installed.Baseline(c).Select(e => e.Edit.Change).ToList());
    }

    private static void Po3Tweaks(SkyrimMo2 game) => game.Files("Tweaks", "SKSE/Plugins/po3_Tweaks.dll", []);
}
