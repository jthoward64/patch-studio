// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;

namespace PatchStudio.Core.Tests.Records;

public sealed class NpcRecordTests
{
    [Fact]
    public void ReadsAnNpcsLinksTraitsLevelAndLists()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var npc = Npc(master);
        var follower = master.Npcs.AddNew("Follower");
        follower.Configuration.Level = new PcLevelMult { LevelMult = 1 };
        var session = Open(tree, master);
        var contexts = Contexts(session);

        var read = contexts[npc.Npc.FormKey];
        read.Link(RecordLink.Race).ShouldBe(npc.Race);
        read.Link(RecordLink.Class).ShouldBe(npc.Class);
        read.Link(RecordLink.DefaultOutfit).ShouldBe(npc.Outfit);
        read.Link(RecordLink.SleepOutfit).ShouldBeNull();
        read.Link(RecordLink.Skin).ShouldBe(npc.Skin);
        read.Trait(RecordTrait.Female).ShouldBe("true");
        read.Trait(RecordTrait.Unique).ShouldBe("true");
        read.Trait(RecordTrait.Summonable).ShouldBe("false");
        read.Trait(RecordTrait.PcLevelMult).ShouldBe("false");
        read.Field(RecordField.Level).ShouldBe(12);
        read.Entries(RecordList.Factions).ShouldBe([npc.Faction]);
        read.Entries(RecordList.Spells).ShouldBe([npc.Spell]);
        read.Entries(RecordList.Perks).ShouldBe([npc.Perk]);
        read.Entries(RecordList.Packages).ShouldBe([npc.Package]);
        contexts[follower.FormKey].Trait(RecordTrait.PcLevelMult).ShouldBe("true");
        contexts[follower.FormKey].Field(RecordField.Level).ShouldBeNull();
    }

    [Fact]
    public void ExportsAnNpcsLinksSetThroughRules()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var npc = Npc(master);
        var other = master.Outfits.AddNew("OtherOutfit");
        var bare = master.Armors.AddNew("BareSkin");
        var session = Open(tree, master);
        Contexts(session);

        session.Do(
        [
            new AddRule(new Edit(npc.Npc.FormKey, new SetLink(RecordLink.DefaultOutfit, other.FormKey))),
            new AddRule(new Edit(npc.Npc.FormKey, new SetLink(RecordLink.Skin, bare.FormKey))),
            new AddRule(new Edit(npc.Npc.FormKey, new SetLink(RecordLink.CombatStyle, null))),
        ]).Problems.ShouldBeEmpty();
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var written = patch.Npcs.ShouldHaveSingleItem();
        written.DefaultOutfit.FormKey.ShouldBe(other.FormKey);
        written.WornArmor.FormKey.ShouldBe(bare.FormKey);
        written.CombatStyle.IsNull.ShouldBeTrue();
        written.Race.FormKey.ShouldBe(npc.Race);
    }

    [Fact]
    public void ExportsFactionsSpellsPerksAndPackagesAddedAndRemovedThroughRules()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var npc = Npc(master);
        var guild = master.Factions.AddNew("ThievesGuild");
        var frost = master.Spells.AddNew("Frostbite");
        var light = master.Perks.AddNew("LightFoot");
        var patrol = master.Packages.AddNew("Patrol");
        var session = Open(tree, master);
        Contexts(session);

        session.Do(
        [
            new AddRule(new Edit(npc.Npc.FormKey, new AddEntry(RecordList.Factions, guild.FormKey, 2))),
            new AddRule(new Edit(npc.Npc.FormKey, new RemoveEntry(RecordList.Factions, npc.Faction))),
            new AddRule(new Edit(npc.Npc.FormKey, new AddEntry(RecordList.Spells, frost.FormKey))),
            new AddRule(new Edit(npc.Npc.FormKey, new AddEntry(RecordList.Perks, light.FormKey))),
            new AddRule(new Edit(npc.Npc.FormKey, new AddEntry(RecordList.Packages, patrol.FormKey))),
        ]).Problems.ShouldBeEmpty();
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var written = patch.Npcs.ShouldHaveSingleItem();
        written.Factions.Select(f => (f.Faction.FormKey, f.Rank)).ShouldBe([(guild.FormKey, (sbyte)2)]);
        written.ActorEffect!.Select(e => e.FormKey).ShouldBe([npc.Spell, frost.FormKey]);
        written.Perks!.Select(p => (p.Perk.FormKey, p.Rank)).ShouldBe([(npc.Perk, (byte)1), (light.FormKey, (byte)1)]);
        written.Packages.Select(p => p.FormKey).ShouldBe([npc.Package, patrol.FormKey]);
    }

    [Fact]
    public void ReadsAndExportsAFallout4NpcsListsLinksAndTraits()
    {
        using var tree = new TempTree();
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var town = master.Factions.AddNew("Town");
        var guild = master.Factions.AddNew("Guild");
        var regen = master.Spells.AddNew("Regen");
        var heal = master.Spells.AddNew("Heal");
        var armsman = master.Perks.AddNew("Armsman");
        var lead = master.Perks.AddNew("LeadBelly");
        var sandbox = master.Packages.AddNew("Sandbox");
        var human = master.Races.AddNew("Human");
        var ghoul = master.Races.AddNew("Ghoul");
        var settler = master.Classes.AddNew("Settler");
        var rags = master.Outfits.AddNew("Rags");
        var armor = master.Outfits.AddNew("CombatArmor");
        var skin = master.Armors.AddNew("SkinHuman");
        var settlerTemplate = master.Npcs.AddNew("SettlerTemplate");
        var child = master.Races.AddNew("HumanChild");
        child.Flags |= Fallout4.Race.Flag.Child;
        var npc = master.Npcs.AddNew("Piper");
        npc.Flags |= Fallout4.Npc.Flag.Female | Fallout4.Npc.Flag.Unique;
        npc.DefaultTemplate.SetTo(settlerTemplate);
        npc.Race.SetTo(human);
        npc.Class.SetTo(settler);
        npc.DefaultOutfit.SetTo(rags);
        npc.Skin.SetTo(skin);
        npc.Factions.Add(new Fallout4.RankPlacement { Faction = town.ToLink(), Rank = 1 });
        npc.ActorEffect = [regen.ToLink<Fallout4.ISpellRecordGetter>()];
        npc.Perks = [new Fallout4.PerkPlacement { Perk = armsman.ToLink(), Rank = 1 }];
        npc.Packages.Add(sandbox);
        tree.Dir("game/Data");
        Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
        tree.File("plugins.txt", "*Base.esm\n");
        var session = new ProjectSession(GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))), new Project(Guid.Empty, []), []);
        var read = Contexts(session)[npc.FormKey];

        read.Entries(RecordList.Factions).ShouldBe([town.FormKey]);
        read.Entries(RecordList.Spells).ShouldBe([regen.FormKey]);
        read.Entries(RecordList.Perks).ShouldBe([armsman.FormKey]);
        read.Entries(RecordList.Packages).ShouldBe([sandbox.FormKey]);
        read.Link(RecordLink.Race).ShouldBe(human.FormKey);
        read.Link(RecordLink.Class).ShouldBe(settler.FormKey);
        read.Link(RecordLink.DefaultOutfit).ShouldBe(rags.FormKey);
        read.Link(RecordLink.Skin).ShouldBe(skin.FormKey);
        read.Link(RecordLink.Template).ShouldBe(settlerTemplate.FormKey);
        read.Trait(RecordTrait.Female).ShouldBe("true");
        read.Trait(RecordTrait.Unique).ShouldBe("true");
        read.Trait(RecordTrait.Summonable).ShouldBe("false");
        var races = session.Records.Kind("Race");
        session.Contexts(races, session.Records.Catalog(races).Records).ToDictionary(r => r.FormKey, r => r.Trait(RecordTrait.Child))
            .ShouldBe(new Dictionary<FormKey, string?> { [human.FormKey] = "false", [ghoul.FormKey] = "false", [child.FormKey] = "true" }, ignoreOrder: true);

        session.Do(
        [
            new AddRule(new Edit(npc.FormKey, new AddEntry(RecordList.Factions, guild.FormKey, 2))),
            new AddRule(new Edit(npc.FormKey, new RemoveEntry(RecordList.Factions, town.FormKey))),
            new AddRule(new Edit(npc.FormKey, new AddEntry(RecordList.Spells, heal.FormKey))),
            new AddRule(new Edit(npc.FormKey, new AddEntry(RecordList.Perks, lead.FormKey, 1))),
            new AddRule(new Edit(npc.FormKey, new SetLink(RecordLink.Race, ghoul.FormKey))),
            new AddRule(new Edit(npc.FormKey, new SetLink(RecordLink.DefaultOutfit, armor.FormKey))),
            new AddRule(new Edit(npc.FormKey, new SetLink(RecordLink.Skin, null))),
        ]).Problems.ShouldBeEmpty();
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        using var patch = Fallout4.Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4.Fallout4Release.Fallout4);
        var written = patch.Npcs.ShouldHaveSingleItem();
        written.Factions.Select(f => (f.Faction.FormKey, f.Rank)).ShouldBe([(guild.FormKey, (sbyte)2)]);
        written.ActorEffect!.Select(e => e.FormKey).ShouldBe([regen.FormKey, heal.FormKey]);
        written.Perks!.Select(p => (p.Perk.FormKey, p.Rank)).ShouldBe([(armsman.FormKey, (byte)1), (lead.FormKey, (byte)1)]);
        written.Packages.Select(p => p.FormKey).ShouldBe([sandbox.FormKey]);
        written.Race.FormKey.ShouldBe(ghoul.FormKey);
        written.DefaultOutfit.FormKey.ShouldBe(armor.FormKey);
        written.Skin.IsNull.ShouldBeTrue();
        written.Class.FormKey.ShouldBe(settler.FormKey);
    }

    [Fact]
    public void ReadsAndExportsARacesSpellsInBothGames()
    {
        using (var tree = new TempTree())
        {
            var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
            var old = master.Spells.AddNew("Old");
            var added = master.Spells.AddNew("Added");
            var race = master.Races.AddNew("NordRace");
            race.ActorEffect = [old.ToLink<ISpellRecordGetter>()];
            var session = Open(tree, master);
            var races = session.Records.Kind("Race");
            session.Contexts(races, session.Records.Catalog(races).Records).Single().Entries(RecordList.Spells).ShouldBe([old.FormKey]);

            session.Do(
            [
                new AddRule(new Edit(race.FormKey, new AddEntry(RecordList.Spells, added.FormKey))),
                new AddRule(new Edit(race.FormKey, new RemoveEntry(RecordList.Spells, old.FormKey))),
            ]).Problems.ShouldBeEmpty();
            ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false).Problems.ShouldBeEmpty();

            using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
            patch.Races.ShouldHaveSingleItem().ActorEffect!.Select(s => s.FormKey).ShouldBe([added.FormKey]);
        }
        using (var tree = new TempTree())
        {
            var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
            var old = master.Spells.AddNew("Old");
            var added = master.Spells.AddNew("Added");
            var race = master.Races.AddNew("Human");
            race.ActorEffect = [old.ToLink<Fallout4.ISpellRecordGetter>()];
            tree.Dir("game/Data");
            Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(master, tree.Path("game/Data/Base.esm"));
            tree.File("plugins.txt", "*Base.esm\n");
            var session = new ProjectSession(GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))), new Project(Guid.Empty, []), []);
            var races = session.Records.Kind("Race");
            session.Contexts(races, session.Records.Catalog(races).Records).Single().Entries(RecordList.Spells).ShouldBe([old.FormKey]);

            session.Do([new AddRule(new Edit(race.FormKey, new AddEntry(RecordList.Spells, added.FormKey)))]).Problems.ShouldBeEmpty();
            ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false).Problems.ShouldBeEmpty();

            using var patch = Fallout4.Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4.Fallout4Release.Fallout4);
            patch.Races.ShouldHaveSingleItem().ActorEffect!.Select(s => s.FormKey).ShouldBe([old.FormKey, added.FormKey]);
        }
    }

    private static (Npc Npc, FormKey Race, FormKey Class, FormKey Outfit, FormKey Skin, FormKey Faction, FormKey Spell, FormKey Perk, FormKey Package) Npc(SkyrimMod master)
    {
        var race = master.Races.AddNew("NordRace");
        var @class = master.Classes.AddNew("Warrior");
        var outfit = master.Outfits.AddNew("FarmClothes");
        var skin = master.Armors.AddNew("SkinNaked");
        var style = master.CombatStyles.AddNew("Brawler");
        var faction = master.Factions.AddNew("TownFaction");
        var spell = master.Spells.AddNew("Flames");
        var perk = master.Perks.AddNew("Armsman");
        var package = master.Packages.AddNew("Sandbox");
        var npc = master.Npcs.AddNew("Lydia");
        npc.Race.SetTo(race);
        npc.Class.SetTo(@class);
        npc.DefaultOutfit.SetTo(outfit);
        npc.WornArmor.SetTo(skin);
        npc.CombatStyle.SetTo(style);
        npc.Configuration.Flags |= NpcConfiguration.Flag.Female | NpcConfiguration.Flag.Unique;
        npc.Configuration.Level = new NpcLevel { Level = 12 };
        npc.Factions.Add(new RankPlacement { Faction = faction.ToLink(), Rank = 0 });
        npc.ActorEffect = [spell.ToLink<ISpellRecordGetter>()];
        npc.Perks = [new PerkPlacement { Perk = perk.ToLink(), Rank = 1 }];
        npc.Packages.Add(package);
        return (npc, race.FormKey, @class.FormKey, outfit.FormKey, skin.FormKey, faction.FormKey, spell.FormKey, perk.FormKey, package.FormKey);
    }

    private static ProjectSession Open(TempTree tree, SkyrimMod master)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        return new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), new Project(Guid.Empty, []), []);
    }

    private static Dictionary<FormKey, IRecordContext> Contexts(ProjectSession session)
    {
        var npcs = session.Records.Kind("Npc");
        return session.Contexts(npcs, session.Records.Catalog(npcs).Records).ToDictionary(c => c.FormKey);
    }
}
