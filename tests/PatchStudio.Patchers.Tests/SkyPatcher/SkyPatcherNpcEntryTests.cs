// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

public sealed class SkyPatcherNpcEntryTests
{
    private const string Root = "SKSE/Plugins/SkyPatcher";
    private const string Settings = "[Patcher]\niEnableNPCPatching=1\n";

    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void ReadsAnNpcsFactionsPerksSpellsAndShoutsAsEntriesAndItsOutfitSkinAndRaceAsLinksKeepingRankRangesAsWrittenAndFindingNoEditorIdWithoutTweaks()
    {
        var npc = Npcs();
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files[$"{Root}.ini"] = Settings;
        modlist.Files[$"{Root}/npc/a.ini"] = $"""
            filterByNpcs={Pipe(npc.Guard)}:factionsToAdd={Pipe(npc.Guild)}=2,{Pipe(npc.Watch)}=300:factionsToRemove={Pipe(npc.Town)}:perksToAdd={Pipe(npc.Perk)}:spellsToAdd={Pipe(npc.Flames)}:spellsToRemove={Pipe(npc.Old)}:shoutsToAdd={Pipe(npc.Shout)}:outfitDefault={Pipe(npc.Outfit)}:skin=null:race={Pipe(npc.Race)}:deathItem={Pipe(npc.Loot)}
            filterByNpcs={Pipe(npc.Hermit)}:factionsToAdd={Pipe(npc.Guild)}=1~3:spellsToAdd=Flames
            """;
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(npc.Guard)).Select(e => e.Change).ShouldBe(
        [
            new AddEntry(RecordList.Factions, npc.Guild.FormKey, 2),
            new AddEntry(RecordList.Factions, npc.Watch.FormKey, 127),
            new RemoveEntry(RecordList.Factions, npc.Town.FormKey),
            new AddEntry(RecordList.Perks, npc.Perk.FormKey, 1),
            new AddEntry(RecordList.Spells, npc.Flames.FormKey),
            new RemoveEntry(RecordList.Spells, npc.Old.FormKey),
            new AddEntry(RecordList.Spells, npc.Shout.FormKey),
            new SetLink(RecordLink.DefaultOutfit, npc.Outfit.FormKey),
            new SetLink(RecordLink.Skin, null),
            new SetLink(RecordLink.Race, npc.Race.FormKey),
            new SetLink(RecordLink.DeathItem, npc.Loot.FormKey),
        ], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(npc.Hermit)).ShouldBeEmpty();
    }

    [Fact]
    public void WritesEntriesAndLinksThatReadBackToTheSameChanges()
    {
        var npc = Npcs();
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files[$"{Root}.ini"] = Settings;
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        Change[] changes =
        [
            new AddEntry(RecordList.Factions, npc.Guild.FormKey, 2),
            new RemoveEntry(RecordList.Factions, npc.Town.FormKey),
            new AddEntry(RecordList.Perks, npc.Perk.FormKey, 1),
            new AddEntry(RecordList.Spells, npc.Flames.FormKey),
            new RemoveEntry(RecordList.Spells, npc.Old.FormKey),
            new AddEntry(RecordList.Spells, npc.Shout.FormKey),
            new SetLink(RecordLink.DefaultOutfit, npc.Outfit.FormKey),
            new SetLink(RecordLink.Skin, null),
            new SetLink(RecordLink.DeathItem, npc.Loot.FormKey),
        ];
        Edit[] edits = [.. changes.Select(c => new Edit(npc.Guard.FormKey, c))];
        var records = new Dictionary<FormKey, IRecordContext> { [npc.Guard.FormKey] = modlist.Context(npc.Guard) };
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[npc.Guard.FormKey]));
        writer.CanExpress(new Edit(npc.Guard.FormKey, new SetLink(RecordLink.Race, null)), records[npc.Guard.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(npc.Guard.FormKey, new RemoveEntry(RecordList.Perks, npc.Perk.FormKey)), records[npc.Guard.FormKey]).ShouldBeFalse();
        var result = writer.Write(new WriteRequest(edits, records, modlist, output.Root, "Out", "Group", _master.ModKey));

        var written = result.Files.ShouldHaveSingleItem();
        var reread = new TestModlist(GameRelease.SkyrimSE, _master);
        reread.Files[$"{Root}.ini"] = Settings;
        reread.Files[written] = File.ReadAllText(Path.Combine(output.Root, written));
        var layer = BuiltPatchers.Open("skypatcher", reread).RuntimeLayers.ShouldHaveSingleItem();
        layer.ExpandDeclared(reread.Context(npc.Guard)).Select(e => e.Change).ShouldBe(changes, ignoreOrder: true);
    }

    [Fact]
    public void ListsEveryRuleAnNpcMatchesInOrderWithTheOutfitALaterLineOverridesWhileOnlyTheLastDecidesIt()
    {
        var npc = Npcs();
        var other = _master.Outfits.AddNew("OtherOutfit");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files[$"{Root}.ini"] = Settings;
        modlist.Files[$"{Root}/npc/a.ini"] = $"""
            filterByNpcs={Pipe(npc.Guard)}:outfitDefault={Pipe(npc.Outfit)}:perksToAdd={Pipe(npc.Perk)}
            filterByNpcs={Pipe(npc.Guard)}:outfitDefault={Pipe(other)}
            filterByNpcs={Pipe(npc.Hermit)}:outfitDefault={Pipe(other)}
            """;
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();
        static RuleSource Line(int line) => new($"{Root}/npc/a.ini", line);

        layer.Rules.Select(r => r.Source).ShouldBe([Line(1), Line(2), Line(3)]);
        layer.Matches(modlist.Context(npc.Guard)).ShouldBe(
        [
            new RuleMatch(Line(1), [new(new AddEntry(RecordList.Perks, npc.Perk.FormKey, 1)), new(new SetLink(RecordLink.DefaultOutfit, npc.Outfit.FormKey), Line(2))]),
            new RuleMatch(Line(2), [new(new SetLink(RecordLink.DefaultOutfit, other.FormKey))]),
        ], RuleMatchComparer.Instance);
        layer.Expand(modlist.Context(npc.Guard)).Single(e => e.Edit.Change is SetLink).Source.ShouldBe(Line(2));
    }

    [Fact]
    public void FindsFormsNamedByEditorIdThroughTheGamesMapWithTweaksButNotInObjectOrFactionEntriesWhichNeedPluginAndId()
    {
        var npc = Npcs();
        npc.Hermit.ActorEffect = [npc.Old.ToLink<ISpellRecordGetter>()];
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        patch.Npcs.GetOrAddAsOverride(npc.Hermit).EditorID = "HermitRenamed";
        _master.Ingestibles.AddNew("Bread");
        var outfitList = _master.Outfits.AddNew("HermitRags");
        var rags = _master.Armors.AddNew("Rags");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, patch);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files[$"{Root}.ini"] = Settings + "iEnableOutfitPatching=1\n";
        modlist.Files[$"{Root}/npc/a.ini"] = """
            filterByNpcs=Hermit:spellsToAdd=Flames:spellsToRemove=OldSpell:perksToAdd=Armsman:outfitDefault=GuardOutfit:skin=SkinNaked:objectsToAdd=Bread=2:factionsToAdd=GuildFaction=1
            """;
        modlist.Files[$"{Root}/outfit/a.ini"] = "filterByOutfits=HermitRags:formsToAdd=Rags";
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(patch.Npcs.Single())).Select(e => e.Change).ShouldBe(
        [
            new AddEntry(RecordList.Spells, npc.Flames.FormKey),
            new RemoveEntry(RecordList.Spells, npc.Old.FormKey),
            new AddEntry(RecordList.Perks, npc.Perk.FormKey, 1),
            new SetLink(RecordLink.DefaultOutfit, npc.Outfit.FormKey),
            new SetLink(RecordLink.Skin, _master.Armors.Single(a => a.EditorID == "SkinNaked").FormKey),
        ], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(outfitList)).Select(e => e.Change).ShouldBe([new DistributeItem(rags.FormKey)]);
        layer.ExpandDeclared(modlist.Context(npc.Guard)).ShouldBeEmpty();
    }

    [Fact]
    public void FiltersNpcsByTheFactionsTheyAreInEveryOneAnyOrNoneSkippingTheOnesThatResolveToNoFaction()
    {
        var npc = Npcs();
        npc.Guard.Factions.Add(new RankPlacement { Faction = npc.Guild.ToLink(), Rank = 3 });
        npc.Hermit.Factions.Add(new RankPlacement { Faction = npc.Watch.ToLink() });
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files[$"{Root}.ini"] = Settings;
        modlist.Files[$"{Root}/npc/a.ini"] = $"""
            filterByFactions={Pipe(npc.Town)},{Pipe(npc.Guild)},Missing.esp|800:outfitDefault={Pipe(npc.Outfit)}
            filterByFactionsOr={Pipe(npc.Watch)},{Pipe(npc.Perk)}:perksToAdd={Pipe(npc.Perk)}
            filterByFactions=Missing.esp|800:spellsToAdd={Pipe(npc.Flames)}
            filterByFactionsOr={Pipe(npc.Town)},{Pipe(npc.Watch)}:filterByFactionsExcluded={Pipe(npc.Guild)}:shoutsToAdd={Pipe(npc.Shout)}
            """;
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(npc.Guard)).Select(e => e.Change).ShouldBe([new SetLink(RecordLink.DefaultOutfit, npc.Outfit.FormKey)]);
        layer.ExpandDeclared(modlist.Context(npc.Hermit)).Select(e => e.Change).ShouldBe(
            [new AddEntry(RecordList.Perks, npc.Perk.FormKey, 1), new AddEntry(RecordList.Spells, npc.Shout.FormKey)], ignoreOrder: true);
        layer.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void AKeywordCountsOnAnNpcsRaceAsTheLoadOrderAndTheRacePatcherBeforeItLeaveIt()
    {
        var npc = Npcs();
        var loaded = _master.Keywords.AddNew("RaceLoaded");
        var added = _master.Keywords.AddNew("RaceAdded");
        npc.Race.Keywords = [loaded.ToLink()];
        npc.Guard.Race.SetTo(npc.Race);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files[$"{Root}.ini"] = Settings + "iEnableRacePatching=1\n";
        modlist.Files[$"{Root}/race/a.ini"] = $"filterByRaces={Pipe(npc.Race)}:keywordsToAdd={Pipe(added)}";
        modlist.Files[$"{Root}/npc/a.ini"] = $"""
            filterByKeywords={Pipe(added)}:outfitDefault={Pipe(npc.Outfit)}
            filterByKeywordsOr={Pipe(loaded)}:perksToAdd={Pipe(npc.Perk)}
            filterByKeywordsExcluded={Pipe(added)}:spellsToAdd={Pipe(npc.Flames)}
            """;
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Info.Reads.ShouldBe(["Race"]);
        layer.Connect(new TestRecords(modlist, npc.Race));

        layer.ExpandDeclared(modlist.Context(npc.Guard)).Select(e => e.Change).ShouldBe(
            [new SetLink(RecordLink.DefaultOutfit, npc.Outfit.FormKey), new AddEntry(RecordList.Perks, npc.Perk.FormKey, 1)], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(npc.Hermit)).Select(e => e.Change).ShouldBe([new AddEntry(RecordList.Spells, npc.Flames.FormKey)]);
        layer.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void FiltersNpcsByTheRaceClassCombatStyleOutfitTemplateVoiceAndGenderTheyHave()
    {
        var npc = Npcs();
        var warrior = _master.Classes.AddNew("Warrior");
        var mage = _master.Classes.AddNew("Mage");
        var brawler = _master.CombatStyles.AddNew("Brawler");
        var voice = _master.VoiceTypes.AddNew("FemaleNord");
        var template = _master.Npcs.AddNew("GuardTemplate");
        npc.Guard.Race.SetTo(npc.Race);
        npc.Guard.Class.SetTo(warrior);
        npc.Guard.CombatStyle.SetTo(brawler);
        npc.Guard.DefaultOutfit.SetTo(npc.Outfit);
        npc.Guard.Template.SetTo(template);
        npc.Guard.Voice.SetTo(voice);
        npc.Guard.Configuration.Flags |= NpcConfiguration.Flag.Female;
        npc.Hermit.Class.SetTo(mage);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files[$"{Root}.ini"] = Settings;
        modlist.Files[$"{Root}/npc/a.ini"] = $"""
            filterByRaces={Pipe(npc.Race)}:filterByClass={Pipe(warrior)}:spellsToAdd={Pipe(npc.Flames)}
            filterByCombatStyle={Pipe(brawler)}:filterByDefaultOutfits={Pipe(npc.Outfit)}:filterByTemplate={Pipe(template)}:perksToAdd={Pipe(npc.Perk)}
            filterByClass={Pipe(warrior)},{Pipe(mage)}:restrictToVoiceType={Pipe(voice)}:filterByGender= Female :shoutsToAdd={Pipe(npc.Shout)}
            filterByClass={Pipe(warrior)},{Pipe(mage)}:filterByClassExclude={Pipe(warrior)}:restrictToGender=male:outfitDefault={Pipe(npc.Outfit)}
            filterByRaces={Pipe(npc.Race)}:restrictToRaces={Pipe(npc.Perk)}:outfitSleep={Pipe(npc.Outfit)}
            """;
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(npc.Guard)).Select(e => e.Change).ShouldBe(
        [
            new AddEntry(RecordList.Spells, npc.Flames.FormKey),
            new AddEntry(RecordList.Perks, npc.Perk.FormKey, 1),
            new AddEntry(RecordList.Spells, npc.Shout.FormKey),
        ], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(npc.Hermit)).Select(e => e.Change).ShouldBe([new SetLink(RecordLink.DefaultOutfit, npc.Outfit.FormKey)]);
        layer.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void TheGroupsAnNpcLineTestsForAreItsFactionRaceClassAndKeywordFiltersLeavingThoseItExcludesAndOtherTypesLines()
    {
        var npc = Npcs();
        var warrior = _master.Classes.AddNew("WarriorClass");
        var keyword = _master.Keywords.AddNew("ActorTypeNPC");
        var heavy = _master.Keywords.AddNew("ArmorHeavy");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files[$"{Root}.ini"] = Settings + "iEnableArmorPatching=1\n";
        modlist.Files[$"{Root}/npc/a.ini"] = $"""
            filterByFactions={Pipe(npc.Town)}:filterByRaces={Pipe(npc.Race)}:filterByFactionsExcluded={Pipe(npc.Guild)}:perksToAdd={Pipe(npc.Perk)}
            filterByClass={Pipe(warrior)}:filterByKeywords={Pipe(keyword)}:spellsToAdd={Pipe(npc.Flames)}
            """;
        modlist.Files[$"{Root}/armor/a.ini"] = $"filterByKeywords={Pipe(heavy)}:keywordsToAdd={Pipe(keyword)}";
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.NpcGroups.ShouldBe(
        [
            new(NpcGroupKind.Faction, npc.Town.FormKey), new(NpcGroupKind.Race, npc.Race.FormKey),
            new(NpcGroupKind.Class, warrior.FormKey), new(NpcGroupKind.Keyword, keyword.FormKey),
        ], ignoreOrder: true);
    }

    private static string Pipe(IMajorRecordGetter record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";

    private (Npc Guard, Npc Hermit, Faction Guild, Faction Watch, Faction Town, Perk Perk, Spell Flames, Spell Old, Shout Shout, Outfit Outfit, Race Race, LeveledItem Loot) Npcs()
    {
        var town = _master.Factions.AddNew("TownFaction");
        var guild = _master.Factions.AddNew("GuildFaction");
        var watch = _master.Factions.AddNew("WatchFaction");
        var perk = _master.Perks.AddNew("Armsman");
        var flames = _master.Spells.AddNew("Flames");
        var old = _master.Spells.AddNew("OldSpell");
        var shout = _master.Shouts.AddNew("Unrelenting");
        var outfit = _master.Outfits.AddNew("GuardOutfit");
        var skin = _master.Armors.AddNew("SkinNaked");
        var race = _master.Races.AddNew("NordRace");
        var guard = _master.Npcs.AddNew("Guard");
        guard.Factions.Add(new RankPlacement { Faction = town.ToLink() });
        guard.ActorEffect = [old.ToLink<ISpellRecordGetter>()];
        guard.WornArmor.SetTo(skin);
        var hermit = _master.Npcs.AddNew("Hermit");
        var loot = _master.LeveledItems.AddNew("DeathItemGuard");
        return (guard, hermit, guild, watch, town, perk, flames, old, shout, outfit, race, loot);
    }
}
