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

namespace PatchStudio.Core.Tests.Patching;

public sealed class NpcEntriesTests
{
    private static readonly EspWriter Writer = new(GameRelease.SkyrimSE, null!, Mutagen.Bethesda.Strings.Language.English);

    private static readonly TestModlist Skyrim = new(GameRelease.SkyrimSE);

    private static readonly RuntimeOrigin Spid = new("SPID", new RuleSource("Guard_DISTR.ini", 3), "Guards");

    [Fact]
    public void ThePluginsEntriesComeFirstThenEachEditsWithWhatMadeItAndWhatTookOneOut()
    {
        var npc = Npc("EntriesGuard");
        var project = new ProjectOrigin(Rule.For(new Edit(npc.Guard.FormKey, new ClearItems())));

        var entries = NpcEntries.Of(npc.Guard,
        [
            new AppliedEdit(new Edit(npc.Guard.FormKey, new AddEntry(RecordList.Factions, npc.Watch, 3)), Spid),
            new AppliedEdit(new Edit(npc.Guard.FormKey, new DistributeItem(npc.Bread, Count: 2)), Spid),
            new AppliedEdit(new Edit(npc.Guard.FormKey, new SetLink(RecordLink.DefaultOutfit, npc.Outfit)), Spid),
            new AppliedEdit(new Edit(npc.Guard.FormKey, new RemoveEntry(RecordList.Spells, npc.Flames)), project),
            new AppliedEdit(new Edit(npc.Guard.FormKey, new AddEntry(RecordList.Perks, npc.Perk)), project),
            new AppliedEdit(new Edit(npc.Guard.FormKey, new RemoveItem(npc.Gold, First: true)), project),
            new AppliedEdit(new Edit(FormKey.Factory("000801:Other.esp"), new AddEntry(RecordList.Perks, npc.Perk)), project),
        ]).ShouldNotBeNull();

        entries.Entries.ShouldBe(
        [
            new NpcEntry(NpcEntryKind.Faction, npc.Town, 2, null),
            new NpcEntry(NpcEntryKind.Spell, npc.Flames, null, null, project),
            new NpcEntry(NpcEntryKind.Item, npc.Gold, 10, null, project),
            new NpcEntry(NpcEntryKind.Item, npc.Gold, 5, null),
            new NpcEntry(NpcEntryKind.Faction, npc.Watch, 3, Spid),
            new NpcEntry(NpcEntryKind.Item, npc.Bread, 2, Spid),
            new NpcEntry(NpcEntryKind.Perk, npc.Perk, null, project),
        ]);
        entries.Outfits.ShouldBe([new NpcOutfit(RecordLink.DefaultOutfit, npc.Outfit, Spid), new NpcOutfit(RecordLink.SleepOutfit, null, null)]);
        (entries.Holds(npc.Gold), entries.Holds(npc.Bread), entries.Holds(npc.Flames)).ShouldBe((true, true, false));
    }

    [Fact]
    public void AnItemGivenOnceIsGivenOnlyWithoutOneHeldAndAClearTakesOutEveryItemLeavingTheLists()
    {
        var npc = Npc("EntriesOnce");
        var project = new ProjectOrigin(Rule.For(new Edit(npc.Guard.FormKey, new ClearItems())));

        var entries = NpcEntries.Of(npc.Guard,
        [
            new AppliedEdit(new Edit(npc.Guard.FormKey, new DistributeItem(npc.Gold, Count: 7, Once: true)), Spid),
            new AppliedEdit(new Edit(npc.Guard.FormKey, new DistributeItem(npc.Bread, Count: 1, Once: true)), Spid),
            new AppliedEdit(new Edit(npc.Guard.FormKey, new ClearItems()), project),
            new AppliedEdit(new Edit(npc.Guard.FormKey, new RemoveEntry(RecordList.Factions, npc.Town)), project),
            new AppliedEdit(new Edit(npc.Guard.FormKey, new AddEntry(RecordList.Factions, npc.Town, 4)), Spid),
        ]).ShouldNotBeNull();

        entries.Entries.ShouldBe(
        [
            new NpcEntry(NpcEntryKind.Spell, npc.Flames, null, null),
            new NpcEntry(NpcEntryKind.Item, npc.Gold, 10, null, project),
            new NpcEntry(NpcEntryKind.Item, npc.Gold, 5, null, project),
            new NpcEntry(NpcEntryKind.Item, npc.Bread, 1, Spid, project),
            new NpcEntry(NpcEntryKind.Faction, npc.Town, 4, Spid),
        ]);
        NpcEntries.Of(FakeRecords.Armor("EntriesArmor", "Cuirass"), []).ShouldBeNull();
    }

    [Fact]
    public void TakingOutWhatAFrameworkGivesTakesItOutAndGivingWhatItGivesMakesNothing()
    {
        var npc = Npc("EntriesManual");
        var baseline = Baseline(npc.Guard,
            new AppliedEdit(new Edit(npc.Guard.FormKey, new AddEntry(RecordList.Spells, npc.Ward)), Spid),
            new AppliedEdit(new Edit(npc.Guard.FormKey, new DistributeItem(npc.Bread)), Spid));
        var replay = Replay(npc.Guard);

        ManualEdits.SetEntry([npc.Guard], new(replay), baseline, RecordList.Spells, npc.Ward, held: false, Skyrim, [Writer]).Actions
            .ShouldBe([new AddRule(new Edit(npc.Guard.FormKey, new RemoveEntry(RecordList.Spells, npc.Ward)))]);
        ManualEdits.SetEntry([npc.Guard], new(replay), baseline, RecordList.Spells, npc.Ward, held: true, Skyrim, [Writer]).Actions.ShouldBeEmpty();
        ManualEdits.SetItem([npc.Guard], new(replay), baseline, npc.Bread, held: true, 1, [Writer]).Actions.ShouldBeEmpty();
        ManualEdits.SetItem([npc.Guard], new(replay), baseline, npc.Bread, held: false, 1, [Writer]).Actions
            .ShouldBe([new AddRule(new Edit(npc.Guard.FormKey, new RemoveItem(npc.Bread)))]);
        var armor = ManualEdits.SetEntry([FakeRecords.Armor("EntriesManualArmor", "Cuirass")], new(replay), baseline, RecordList.Spells, npc.Ward, held: true, Skyrim, [Writer]);
        (armor.Actions.Count, armor.Skipped.Count).ShouldBe((0, 0));
    }

    [Fact]
    public void TakingOutWhatTheProjectGaveByHandTakesItsEditBackAndPuttingBackWhatItTookOutLikewise()
    {
        var npc = Npc("EntriesTakeBack");
        var gave = new Edit(npc.Guard.FormKey, new DistributeItem(npc.Bread, Count: 3));
        var tookFaction = new Edit(npc.Guard.FormKey, new RemoveEntry(RecordList.Factions, npc.Town));
        var tookGold = new Edit(npc.Guard.FormKey, new RemoveItem(npc.Gold));
        var replay = Replay(npc.Guard, gave, tookFaction, tookGold);
        var none = Baseline(npc.Guard);

        ManualEdits.SetItem([npc.Guard], new(replay), none, npc.Bread, held: false, 1, [Writer]).Actions.ShouldBe([new RemoveRule(gave)]);
        ManualEdits.SetItem([npc.Guard], new(replay), none, npc.Gold, held: true, 5, [Writer]).Actions.ShouldBe([new RemoveRule(tookGold)]);
        ManualEdits.SetEntry([npc.Guard], new(replay), none, RecordList.Factions, npc.Town, held: true, Skyrim, [Writer]).Actions.ShouldBe([new RemoveRule(tookFaction)]);
        ManualEdits.SetEntry([npc.Guard], new(replay), none, RecordList.Factions, npc.Watch, held: true, Skyrim, [Writer]).Actions
            .ShouldBe([new AddRule(new Edit(npc.Guard.FormKey, new AddEntry(RecordList.Factions, npc.Watch)))]);
        ManualEdits.SetItem([npc.Guard], new(replay), none, npc.Bread, held: true, 2, [Writer]).Actions.ShouldBe(
            [new RemoveRule(gave), new AddRule(new Edit(npc.Guard.FormKey, new DistributeItem(npc.Bread, Count: 2)))]);
    }

    private static Func<IRecordContext, IEnumerable<AppliedEdit>> Baseline(RecordContext npc, params AppliedEdit[] edits) =>
        record => record.FormKey == npc.FormKey ? edits : [];

    private static ReplayResult Replay(RecordContext record, params Edit[] edits) =>
        ProjectReplay.Replay([.. edits.Select(e => new AddRule(e))], PatcherSessions.Open([], null!), _ => record);

    private sealed record FakeNpc(
        RecordContext Guard, FormKey Town, FormKey Watch, FormKey Flames, FormKey Ward, FormKey Perk, FormKey Gold, FormKey Bread, FormKey Outfit);

    // a guard in the town faction at rank 2, with Flames, and gold as two entries of 10 and 5
    private static FakeNpc Npc(string name) => FakeRecords.Add(mod =>
    {
        var town = mod.Factions.AddNew(name + "Town").FormKey;
        var gold = mod.MiscItems.AddNew(name + "Gold").FormKey;
        var flames = mod.Spells.AddNew(name + "Flames").FormKey;
        var guard = mod.Npcs.AddNew(name);
        guard.Factions.Add(new RankPlacement { Faction = new FormLink<IFactionGetter>(town), Rank = 2 });
        guard.ActorEffect = [new FormLink<ISpellRecordGetter>(flames)];
        guard.Items =
        [
            new ContainerEntry { Item = new ContainerItem { Item = new FormLink<IItemGetter>(gold), Count = 10 } },
            new ContainerEntry { Item = new ContainerItem { Item = new FormLink<IItemGetter>(gold), Count = 5 } },
        ];
        return new FakeNpc(
            new RecordContext(guard, "Npc", guard.FormKey.ModKey, _ => null), town, mod.Factions.AddNew(name + "Watch").FormKey, flames,
            mod.Spells.AddNew(name + "Ward").FormKey, mod.Perks.AddNew(name + "Perk").FormKey, gold, mod.Ingestibles.AddNew(name + "Bread").FormKey,
            mod.Outfits.AddNew(name + "Outfit").FormKey);
    });
}
