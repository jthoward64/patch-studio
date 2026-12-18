// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records.Placement;
using Shouldly;
using static PatchStudio.Core.Tests.Records.SetArmors;

namespace PatchStudio.Core.Tests.Records;

public sealed class OutfitWearersTests
{
    [Fact]
    public void AnOutfitIsSuggestedTheFactionsWearingLikeOutfitsAtTheirMembersLevelsAndTheWornOutfitsMostLikeItToJoin()
    {
        using var tree = new TempTree();
        var mod = new SkyrimMod(ModKey.FromFileName("People.esp"), SkyrimRelease.SkyrimSE);
        var light = mod.Keywords.AddNew("ArmorLight");
        var heavy = mod.Keywords.AddNew("ArmorHeavy");
        Armor Make(string editorId, string name, Keyword kind, string model, int slot)
        {
            var armor = Piece(mod, editorId, name, model, slot);
            armor.Keywords = [kind.ToLink()];
            return armor;
        }
        var leatherCuirass = Make("ArmorLeatherCuirass", "Leather Armor", light, "armor/leather/cuirass.nif", 32);
        var leatherBoots = Make("ArmorLeatherBoots", "Leather Boots", light, "armor/leather/boots.nif", 37);
        var steelCuirass = Make("ArmorSteelCuirass", "Steel Armor", heavy, "armor/steel/cuirass.nif", 32);
        var steelBoots = Make("ArmorSteelBoots", "Steel Boots", heavy, "armor/steel/boots.nif", 37);
        var studdedCuirass = Make("ArmorStuddedLeatherCuirass", "Studded Leather Armor", light, "armor/studded/cuirass.nif", 32);
        var studdedBoots = Make("ArmorStuddedLeatherBoots", "Studded Leather Boots", light, "armor/studded/boots.nif", 37);
        var cuirasses = mod.LeveledItems.AddNew("LItemBanditCuirass");
        cuirasses.Entries = [new LeveledItemEntry { Data = new LeveledItemEntryData { Reference = leatherCuirass.ToLink<IItemGetter>(), Level = 1, Count = 1 } }];
        var banditOutfit = mod.Outfits.AddNew("BanditOutfit");
        banditOutfit.Items = [cuirasses.ToLink<IOutfitTargetGetter>(), leatherBoots.ToLink<IOutfitTargetGetter>()];
        var guardOutfit = mod.Outfits.AddNew("GuardOutfit");
        guardOutfit.Items = [steelCuirass.ToLink<IOutfitTargetGetter>(), steelBoots.ToLink<IOutfitTargetGetter>()];
        var bandits = mod.Factions.AddNew("BanditFaction");
        var guards = mod.Factions.AddNew("GuardFaction");
        void Npc(string editorId, Outfit outfit, Faction faction, short level)
        {
            var npc = mod.Npcs.AddNew(editorId);
            npc.DefaultOutfit.SetTo(outfit);
            npc.Factions.Add(new RankPlacement { Faction = faction.ToLink(), Rank = 0 });
            npc.Configuration.Level = new NpcLevel { Level = level };
        }
        Npc("Bandit1", banditOutfit, bandits, 5);
        Npc("Bandit2", banditOutfit, bandits, 10);
        Npc("Bandit3", banditOutfit, bandits, 18);
        Npc("Guard1", guardOutfit, guards, 20);
        Npc("Guard2", guardOutfit, guards, 25);
        var records = Load(tree, mod);
        var made = new FormKey(ModKey.FromFileName("Project.esp"), 0x800);

        var found = OutfitWearers.Of(records, new ItemPlaces(records), [made], k => k == made ? [studdedCuirass.FormKey, studdedBoots.FormKey] : null);

        found.Groups.Select(g => (g.Group, g.Levels, g.Like.Single())).ShouldBe(
        [
            (new NpcGroup(NpcGroupKind.Faction, bandits.FormKey), new LevelRange(5, 18), banditOutfit.FormKey),
            (new NpcGroup(NpcGroupKind.Faction, guards.FormKey), new LevelRange(20, 25), guardOutfit.FormKey),
        ]);
        found.Outfits.ShouldBe([new LikeOutfit(banditOutfit.FormKey, 3), new LikeOutfit(guardOutfit.FormKey, 2)]);
        OutfitWearers.Of(records, new ItemPlaces(records), [made], _ => null).ShouldBe(OutfitSuggestions.None);
    }
}
