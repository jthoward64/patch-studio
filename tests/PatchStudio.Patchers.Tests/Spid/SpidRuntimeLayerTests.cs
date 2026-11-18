// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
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
        layer.Info.Reads.ShouldBe(["Race"]);
        layer.Connect(new Races(modlist, race));

        Keywords(layer, modlist, guard).ShouldBe(["SPID_A", "SPID_B", "SPID_E", "SPID_I", "SPID_J", "SPID_K"], ignoreOrder: true);
        Keywords(layer, modlist, bandit).ShouldBe(["SPID_C", "SPID_D", "SPID_G", "SPID_H"], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(guard)).Select(e => e.Change).OfType<DistributeItem>().ShouldBe([new DistributeItem(gold.FormKey, Count: 5)]);
        layer.Expand(modlist.Context(player)).ShouldBeEmpty();
        layer.Problems.Select(p => p[..p.IndexOf(':', StringComparison.Ordinal)]).ShouldBe(
        [
            "a chance roll, made per actor in game, so not simulated",
            "a count range, rolled per actor in game, so not simulated",
            "Perk distributions, carried as written and not simulated yet",
            "a linked or death distribution, carried as written and not simulated",
        ], ignoreOrder: true);
        h.EditorID.ShouldBe("SPID_H");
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
    private sealed class Races(TestModlist modlist, params Race[] races) : IRuntimeRecords
    {
        public IProgress<RuntimeWork?> Progress { get; } = new Progress<RuntimeWork?>();

        public long Version => 0;

        public IReadOnlyList<IRecordContext> All(string recordType) => [.. races.Select(modlist.Context)];
    }
}
