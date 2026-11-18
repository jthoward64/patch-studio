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
        var npcs = session.Records.Kinds.Single(k => k.Name == "Npc");
        return session.Contexts(npcs, session.Records.Catalog(npcs).Records).ToDictionary(c => c.FormKey);
    }
}
