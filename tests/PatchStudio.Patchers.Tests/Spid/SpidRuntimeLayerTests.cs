// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Spid;

public sealed class SpidRuntimeLayerTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void GivesNpcsTheKeywordsAndItemsTheirFiltersPassInSpidsOrderLeavingWhatIsDecidedPerActor()
    {
        var raceKeyword = _master.Keywords.AddNew("RaceKw");
        var existing = _master.Keywords.AddNew("ExistingKw");
        var h = _master.Keywords.AddNew("SPID_H");
        var race = _master.Races.AddNew("NordRace");
        race.Keywords = [raceKeyword.ToLink()];
        var town = _master.Factions.AddNew("TownFaction");
        var gold = _master.MiscItems.AddNew("Gold001");
        var player = new Npc(new FormKey(_master.ModKey, 0x7), SkyrimRelease.SkyrimSE) { EditorID = "Player" };
        _master.Npcs.Add(player);
        var guard = Npc("Guard", "Whiterun Guard", race, 30, female: true);
        guard.Factions.Add(new RankPlacement { Faction = town.ToLink() });
        guard.Keywords = [existing.ToLink()];
        var bandit = Npc("BanditMelee", "Bandit", race, 15, female: false);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_DISTR.ini"] = """
            Keyword = SPID_J|SPID_K
            Keyword = SPID_B|SPID_A
            Keyword = SPID_K|SPID_A
            Keyword = SPID_A|NONE|TownFaction
            Keyword = SPID_C|RaceKw|-TownFaction
            Keyword = SPID_D|Bandit
            Keyword = SPID_E|NONE|NONE|NONE|F
            Keyword = SPID_F|NONE|NONE|NONE|NONE|NONE|50
            Keyword = SPID_G|NONE|NONE|10/20
            Keyword = SPID_H|NONE
            ExclusiveGroup = Pair|SPID_H,ExistingKw
            Item = Gold001|NONE|TownFaction|NONE|NONE|5
            Item = Gold001|NONE|TownFaction|NONE|NONE|1-3
            Form = SPID_I|NONE|TownFaction
            Perk = SomePerk|NONE
            DeathItem = Gold001
            """;
        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Info.Reads.ShouldBe(["Race", "FormList"], ignoreOrder: true);
        layer.Connect(new TestRecords(modlist, race));

        Keywords(layer, modlist, guard).ShouldBe(["SPID_A", "SPID_B", "SPID_E", "SPID_I", "SPID_J", "SPID_K"], ignoreOrder: true);
        Keywords(layer, modlist, bandit).ShouldBe(["SPID_C", "SPID_D", "SPID_G", "SPID_H"], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(guard)).Select(e => e.Change).OfType<DistributeItem>().ShouldBe([new DistributeItem(gold.FormKey, Count: 5)]);
        layer.Expand(modlist.Context(player)).ShouldBeEmpty();
        layer.Problems.Select(p => p.Text).Select(p => p[..p.IndexOf(':', StringComparison.Ordinal)]).ShouldBe(
        [
            "per-actor count range, not simulated",
            "linked or death distribution, not simulated",
        ], ignoreOrder: true);
        h.EditorID.ShouldBe("SPID_H");
    }

    [Fact]
    public void JoinsFactionsAndGivesPerksSpellsPackagesSkinsAndOutfitsTypeByTypeTheFirstPassingLineForEachForm()
    {
        var race = _master.Races.AddNew("NordRace");
        var town = _master.Factions.AddNew("TownFaction");
        var guild = _master.Factions.AddNew("GuildFaction");
        var known = _master.Perks.AddNew("KnownPerk");
        var flames = _master.Spells.AddNew("Flames");
        var patrol = _master.Packages.AddNew("Patrol");
        var skin = _master.Armors.AddNew("SkinScaled");
        var plain = _master.Outfits.AddNew("PlainOutfit");
        var fancy = _master.Outfits.AddNew("FancyOutfit");
        var guard = Npc("Guard", "Guard", race, 10, female: false);
        guard.Factions.Add(new RankPlacement { Faction = town.ToLink() });
        guard.Perks = [new PerkPlacement { Perk = known.ToLink(), Rank = 1 }];
        guard.DefaultOutfit.SetTo(plain);
        var hermit = Npc("Hermit", "Hermit", race, 10, female: false);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_DISTR.ini"] = """
            Faction = GuildFaction|NONE|TownFaction
            Perk = KnownPerk|NONE
            Spell = Flames|NONE|GuildFaction
            Spell = Flames|NONE
            Package = Patrol|NONE|TownFaction
            Skin = SkinScaled|NONE
            Outfit = FancyOutfit|NONE
            """;
        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, race));

        layer.Expand(modlist.Context(guard)).Select(e => (e.Edit.Change, e.Source.Line)).ShouldBe(
        [
            (new AddEntry(RecordList.Factions, guild.FormKey, 1), 1),
            (new AddEntry(RecordList.Spells, flames.FormKey), 3),
            (new AddEntry(RecordList.Packages, patrol.FormKey), 5),
            (new SetLink(RecordLink.DefaultOutfit, fancy.FormKey), 7),
            (new SetLink(RecordLink.Skin, skin.FormKey), 6),
        ], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(hermit)).Select(e => e.Change).ShouldBe(
        [
            new AddEntry(RecordList.Perks, known.FormKey, 1),
            new AddEntry(RecordList.Spells, flames.FormKey),
            new SetLink(RecordLink.Skin, skin.FormKey),
        ], ignoreOrder: true);
    }

    [Fact]
    public void FindsFormsByEditorIdAsTheGamesMapDoesANameAnOverrideDroppedAndOfTwoSharingOneTheEarlier()
    {
        var race = _master.Races.AddNew("NordRace");
        var spell = _master.Spells.AddNew("ConjureDremoraLord");
        var boots = _master.Armors.AddNew("ArmorStormcloakBoots");
        var guard = Npc("Guard", "Guard", race, 10, female: false);
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        patch.Spells.GetOrAddAsOverride(spell).EditorID = "ODN_ConjureDremoraLord";
        patch.Armors.AddNew("ArmorStormcloakBoots");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, patch);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_DISTR.ini"] = """
            Spell = ConjureDremoraLord|NONE
            Item = ArmorStormcloakBoots|NONE
            """;
        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, race));

        layer.ExpandDeclared(modlist.Context(guard)).Select(e => e.Change).ShouldBe(
        [
            new AddEntry(RecordList.Spells, spell.FormKey),
            new DistributeItem(boots.FormKey),
        ], ignoreOrder: true);
    }

    [Fact]
    public void TheGroupsAnEntryTestsForAreItsFactionRaceAndClassFormFiltersAndTheKeywordsItsStringsNameLeavingThoseItExcludes()
    {
        var npcKeyword = _master.Keywords.AddNew("ActorTypeNPC");
        var undead = _master.Keywords.AddNew("ActorTypeUndead");
        var race = _master.Races.AddNew("NordRace");
        var warrior = _master.Classes.AddNew("WarriorClass");
        var town = _master.Factions.AddNew("TownFaction");
        var guild = _master.Factions.AddNew("GuildFaction");
        _master.MiscItems.AddNew("Gold001");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_DISTR.ini"] = """
            Item = Gold001|ActorTypeNPC,-ActorTypeUndead|TownFaction,NordRace,WarriorClass|NONE|NONE|1
            Keyword = SPID_A|ActorTypeNPC+Bandit|-GuildFaction
            Keyword = SPID_B|NONE|GuildFaction+TownFaction
            """;
        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.NpcGroups.ShouldBe(
        [
            new(NpcGroupKind.Keyword, npcKeyword.FormKey), new(NpcGroupKind.Faction, town.FormKey), new(NpcGroupKind.Race, race.FormKey),
            new(NpcGroupKind.Class, warrior.FormKey), new(NpcGroupKind.Keyword, npcKeyword.FormKey), new(NpcGroupKind.Faction, guild.FormKey),
            new(NpcGroupKind.Faction, town.FormKey),
        ], ignoreOrder: true);
        layer.NpcGroups.ShouldNotContain(new NpcGroup(NpcGroupKind.Keyword, undead.FormKey));
    }

    [Fact]
    public void KeywordsWithFewerDependenciesGoFirstSoOneWinsItsExclusiveGroupOverAnEarlierLine()
    {
        // SPID's order is C, A, then B, which depends on C; line order would let B take the group first
        _master.Keywords.AddNew("SPID_A");
        _master.Keywords.AddNew("SPID_B");
        var race = _master.Races.AddNew("NordRace");
        var guard = Npc("Guard", "Whiterun Guard", race, 10, female: false);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_DISTR.ini"] = """
            ExclusiveGroup = Pick|SPID_A,SPID_B
            Keyword = SPID_C|NONE
            Keyword = SPID_B|SPID_C
            Keyword = SPID_A|NONE
            """;
        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, race));

        Keywords(layer, modlist, guard).ShouldBe(["SPID_C", "SPID_A"], ignoreOrder: true);
    }

    [Fact]
    public void AfterLinesChangeAnNpcExpandsAsBeforeUnlessAChangedLineCouldMatchItAndEveryNpcWorksAgainWhenOneCouldMatchAny()
    {
        var race = _master.Races.AddNew("NordRace");
        var town = _master.Factions.AddNew("TownFaction");
        _master.Keywords.AddNew("SPID_A");
        var guard = Npc("Guard", "Whiterun Guard", race, 30, female: true);
        guard.Factions.Add(new RankPlacement { Faction = town.ToLink() });
        var recruit = Npc("Recruit", "Recruit", race, 5, female: false);
        recruit.Template.SetTo(guard);
        var bandit = Npc("BanditMelee", "Bandit", race, 15, female: false);
        var helmet = _master.Armors.AddNew("IronHelmet");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        const string Lines = """
            Keyword = SPID_A|NONE|TownFaction
            Keyword = SPID_B|SPID_A
            """;
        IRuntimeLayer Opened(string text)
        {
            modlist.Files["A_DISTR.ini"] = text;
            var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
            layer.Connect(new TestRecords(modlist, race));
            return layer;
        }
        var before = Opened(Lines);
        var forGuard = Opened($"{Lines}\nKeyword = SPID_C|NONE|0x{guard.FormKey.ID:X}~Skyrim.esm");
        var forAny = Opened($"{Lines}\nKeyword = SPID_C|NONE|TownFaction");

        bool Alike(IRuntimeLayer after, Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter record)
        {
            var context = modlist.Context(record);
            var alike = after.ExpandsAsBefore(before, context, before.Outcome(context));
            if (alike)
            {
                after.Expand(context).ShouldBe(before.Expand(context));
            }
            return alike;
        }

        (Alike(forGuard, guard), Alike(forGuard, recruit), Alike(forGuard, bandit), Alike(forGuard, helmet)).ShouldBe((false, false, true, true));
        (Alike(forAny, guard), Alike(forAny, bandit), Alike(forAny, helmet)).ShouldBe((false, false, true));
        Opened(Lines).ExpandsAsBefore(before, modlist.Context(guard), before.Outcome(modlist.Context(guard))).ShouldBeTrue();
    }

    private Npc Npc(string editorId, string name, Race race, short level, bool female)
    {
        var npc = _master.Npcs.AddNew(editorId);
        npc.Name = name;
        npc.Race.SetTo(race);
        npc.Configuration.Level = new NpcLevel { Level = level };
        if (female)
        {
            npc.Configuration.Flags |= NpcConfiguration.Flag.Female;
        }
        return npc;
    }

    private static IEnumerable<string> Keywords(IRuntimeLayer layer, TestModlist modlist, Npc npc) =>
        layer.ExpandDeclared(modlist.Context(npc)).Select(e => e.Change).OfType<AddKeyword>().Select(a => a.Keyword switch
        {
            KeywordForm form => modlist.KeywordEditorId(form.FormKey)!,
            RuntimeKeyword runtime => runtime.EditorId,
            _ => "",
        });

    // races as the plugins leave them

    [Fact]
    public void LinesWithAChanceArePossibleAndSoIsWhatLaterLinesMakeOfThem()
    {
        var race = _master.Races.AddNew("NordRace");
        var guild = _master.Factions.AddNew("GuildFaction");
        var flames = _master.Spells.AddNew("Flames");
        var frost = _master.Spells.AddNew("Frost");
        var (rags, silk, mail) = (_master.Outfits.AddNew("Rags"), _master.Outfits.AddNew("Silk"), _master.Outfits.AddNew("Mail"));
        var guard = Npc("Guard", "Guard", race, 10, female: false);
        guard.DefaultOutfit.SetTo(_master.Outfits.AddNew("Plain"));
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_DISTR.ini"] = """
            Keyword = SPID_Lucky|NONE|NONE|NONE|NONE|NONE|25
            Keyword = SPID_After|SPID_Lucky
            Keyword = SPID_Without|-SPID_Lucky
            Keyword = SPID_Either|Guard,SPID_Lucky
            Keyword = SPID_Never|Nobody|NONE|NONE|NONE|NONE|50
            Keyword = SPID_Zero|NONE|NONE|NONE|NONE|NONE|0
            Keyword = SPID_Twice|NONE|NONE|NONE|NONE|NONE|10
            Keyword = SPID_Twice|NONE
            Faction = GuildFaction|NONE|NONE|NONE|NONE|NONE|40
            Spell = Flames|NONE|GuildFaction
            Spell = Frost|NONE|NONE|NONE|NONE|NONE|50
            Spell = Frost|NONE
            Outfit = Rags|NONE|NONE|NONE|NONE|NONE|30
            Outfit = Silk|NONE
            Outfit = Mail|NONE
            """;
        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, race));
        var context = modlist.Context(guard);

        layer.Problems.ShouldBeEmpty();
        layer.Matches(context).Where(m => m.Roll is not null).Select(m => (m.Source.Line, m.Roll!.Percent)).ShouldBe(
            [(1, 25), (2, 100), (3, 100), (7, 10), (9, 40), (10, 100), (11, 50), (13, 30), (14, 100)], ignoreOrder: true);
        layer.Matches(context).Where(m => m.Decided).Select(m => m.Source.Line).ShouldBe([4, 8, 12], ignoreOrder: true);
        Keywords(layer, modlist, guard).ShouldBe(["SPID_Either", "SPID_Twice"], ignoreOrder: true);
        layer.Expand(context).Select(e => e.Edit.Change).OfType<AddEntry>().ShouldBe([new AddEntry(RecordList.Spells, frost.FormKey)]);
        layer.Expand(context).Select(e => e.Edit.Change).OfType<SetLink>().ShouldBeEmpty();
        new[] { guild.FormKey, flames.FormKey, rags.FormKey, silk.FormKey, mail.FormKey }.Distinct().Count().ShouldBe(5);
    }

    [Fact]
    public void AKeywordOfAnExclusiveGroupIsOnlyPossibleOnceAnotherOfTheGroupMayBeGiven()
    {
        var race = _master.Races.AddNew("NordRace");
        _master.Keywords.AddNew("GroupA");
        _master.Keywords.AddNew("GroupB");
        var guard = Npc("Guard", "Guard", race, 10, female: false);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_DISTR.ini"] = """
            Keyword = GroupA|NONE|NONE|NONE|NONE|NONE|50
            Keyword = GroupB|NONE
            ExclusiveGroup = Pair|GroupA,GroupB
            """;
        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, race));

        layer.Matches(modlist.Context(guard)).Select(m => (m.Source.Line, m.Decided, m.Roll?.Percent)).ShouldBe([(1, false, 50), (2, false, 100)]);
    }

    [Fact]
    public void AnExclusiveGroupHoldsKeywordsNoPluginHasThatSpidCreatesInTheirExactCaseOrThatTheRaceWasGiven()
    {
        var race = _master.Races.AddNew("NordRace");
        var guard = Npc("Guard", "Guard", race, 10, female: false);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_DISTR.ini"] = """
            Keyword = PS_A|NONE
            Keyword = PS_B|NONE
            Keyword = PS_C|NONE
            Keyword = PS_D|NONE
            ExclusiveGroup = Pick|PS_A,PS_B
            ExclusiveGroup = Case|ps_a,PS_C
            ExclusiveGroup = Race|KID_Race,PS_D
            """;
        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        var records = new TestRecords(modlist, race) { Edits = [new Edit(race.FormKey, new AddKeyword(new RuntimeKeyword("KID_Race")))] };
        layer.Connect(records);

        Keywords(layer, modlist, guard).ShouldBe(["PS_A", "PS_C"], ignoreOrder: true);
    }

    [Fact]
    public void AKeywordFilteredOnCountsForTheOrderThoughNoLineGivesItOut() =>
        Picked("""
            Keyword = PS_A|ActorTypeNPC
            Keyword = PS_B|NONE
            ExclusiveGroup = Pick|PS_A,PS_B
            """).ShouldBe(["PS_B"]);

    [Fact]
    public void APartialStringCountsAsTheFirstLoadedKeywordHoldingItNotALaterOneALineGivesOut() =>
        // both PS_A and PS_B then have one dependency, PS_A's not on PS_TypeNpc, so PS_A stays first
        Picked("""
            Keyword = PS_A|*typenpc
            Keyword = PS_B|ActorTypeNPC
            Keyword = PS_TypeNpc|PS_B
            ExclusiveGroup = Pick|PS_A,PS_B
            """).ShouldBe(["PS_A"]);

    // the keywords a guard gets from the lines, whose race has ActorTypeNPC
    private IReadOnlyList<string> Picked(string lines)
    {
        var race = _master.Races.AddNew("NordRace");
        race.Keywords = [_master.Keywords.AddNew("ActorTypeNPC").ToLink()];
        var guard = Npc("Guard", "Guard", race, 10, female: false);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_DISTR.ini"] = lines;
        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, race));
        return [.. Keywords(layer, modlist, guard)];
    }

    [Fact]
    public void ALineSpidCannotReadIsNamedAsSkipped()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_DISTR.ini"] = """
            Keyword = PS_A|NONE
            Keyword = PS_B|NONE|NONE|high
            Keywrd = PS_C|NONE
            ExclusiveGroup = Pick
            """;

        var problem = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem().Problems.ShouldHaveSingleItem();

        problem.Kind.ShouldBe(UnreadKind.Skipped);
        problem.Files.ShouldBe(["A_DISTR.ini"]);
        foreach (var line in (int[])[2, 3, 4])
        {
            problem.Text.ShouldContain($"A_DISTR.ini:{line}", Case.Sensitive);
        }
    }

    [Fact]
    public void AFormFilterNeverFindsAKeywordNorOneInAFormList()
    {
        var race = _master.Races.AddNew("NordRace");
        var town = _master.Factions.AddNew("TownFaction");
        var human = _master.Keywords.AddNew("ActorTypeNPC");
        var list = _master.FormLists.AddNew("Humans");
        list.Items.Add(new FormLink<ISkyrimMajorRecordGetter>(human.FormKey));
        var guard = Npc("Guard", "Guard", race, 10, female: false);
        guard.Keywords = [human.ToLink()];
        guard.Factions.Add(new RankPlacement { Faction = town.ToLink() });
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_DISTR.ini"] = """
            Keyword = PS_All|NONE|ActorTypeNPC+TownFaction
            Keyword = PS_List|NONE|Humans
            Keyword = PS_Faction|NONE|TownFaction
            """;
        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, race));

        Keywords(layer, modlist, guard).ShouldBe(["PS_Faction"]);
    }

    [Fact]
    public void LinesThatTestAKeywordAnEarlierFrameworkMayGiveArePossibleAndOneThatGivesItIsCertain()
    {
        var race = _master.Races.AddNew("NordRace");
        var lucky = _master.Keywords.AddNew("Lucky");
        var guard = Npc("Guard", "Guard", race, 10, female: false);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_DISTR.ini"] = """
            Keyword = SPID_If|Lucky
            Keyword = SPID_Not|-Lucky
            Keyword = SPID_Part|*uck
            Keyword = SPID_Sure|Guard
            """;
        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, race));

        layer.Lines(modlist.MayCarry(guard, lucky.FormKey)).ShouldBe([(1, 100), (2, 100), (3, 100), (4, null)], ignoreOrder: true);

        modlist.Files["A_DISTR.ini"] = "Keyword = Lucky|Guard";
        var giving = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        giving.Connect(new TestRecords(modlist, race));
        giving.Lines(modlist.MayCarry(guard, lucky.FormKey)).ShouldBe([(1, null)]);
    }

    [Fact]
    public void ALineForTheRestOfARollBetweenKeywordsIsPossibleAsAreThoseBeforeIt()
    {
        var race = _master.Races.AddNew("NordRace");
        race.Keywords = [_master.Keywords.AddNew("ActorTypeNPC").ToLink()];
        var guard = Npc("Guard", "Guard", race, 10, female: false);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_DISTR.ini"] = """
            Keyword = Eager|ActorTypeNPC,-Fixed||||NONE|35!
            Keyword = Hesitant|ActorTypeNPC,-Fixed,-Eager||||NONE|62!
            Keyword = Reluctant|ActorTypeNPC,-Fixed,-Eager,-Hesitant
            """;
        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, race));

        layer.Lines(modlist.Context(guard)).ShouldBe([(1, 35), (2, 62), (3, 100)]);
        layer.Expand(modlist.Context(guard)).ShouldBeEmpty();
    }
}
