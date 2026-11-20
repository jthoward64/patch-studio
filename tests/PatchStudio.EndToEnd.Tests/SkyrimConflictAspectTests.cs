// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>Each kind of change a Skyrim framework can make, exported in a plugin and changed back in game by an installed rule.</summary>
public sealed class SkyrimConflictAspectTests
{
    private const string SkyPatcherSettings = "[Patcher]\niEnableArmorPatching=1\niEnableNPCPatching=1\niEnableConstructibleObjectPatching=1\n";

    [Theory]
    [InlineData("name", true)]
    [InlineData("name", false)]
    [InlineData("weight", true)]
    [InlineData("weight", false)]
    [InlineData("slot", true)]
    [InlineData("description", true)]
    [InlineData("link", true)]
    [InlineData("link", false)]
    [InlineData("flag", true)]
    [InlineData("flag", false)]
    [InlineData("entry", true)]
    public void AnExportedEditARuleChangesBackInGameIsWarnedOfWithThatRuleAndOneThatAgreesIsNot(string kind, bool undone)
    {
        using var game = new SkyrimMo2("ArmorHeavy", "CraftingSmithingForge", "CraftingSmithingSharpeningWheel");
        var armory = game.Mod("Armory");
        var change = Case(game, armory, kind, undone);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        ListedRecord.Of(session, change.Record, change.Kind);
        session.Do([new AddRule(new Edit(change.Record, change.Change))]).Problems.ShouldBeEmpty();

        var conflicts = session.RuntimeConflicts(ExportFormat.Plugin, "Out");

        conflicts.ShouldBe(undone ? [new RuntimeConflict(change.Record, change.Name, change.Aspect, new RuntimeOrigin(change.Framework, new RuleSource(change.File, 1), "Rules"))] : []);
    }

    private sealed record Undoing(FormKey Record, string Kind, string Name, Change Change, ConflictAspect Aspect, string Framework, string File);

    // the record, the project's Edit of it, and the installed rule setting it back, or setting what the Edit sets
    private static Undoing Case(SkyrimMo2 game, SkyrimMod armory, string kind, bool undone)
    {
        var plate = armory.Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        plate.Weight = 10;
        plate.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor, FirstPersonFlags = BipedObjectFlag.Body };
        var town = armory.Factions.AddNew("TownFaction");
        var guard = armory.Npcs.AddNew("Guard");
        guard.Name = "Guard";
        guard.Factions.Add(new RankPlacement { Faction = town.ToLink() });
        var recipe = armory.ConstructibleObjects.AddNew("RecipePlate");
        recipe.WorkbenchKeyword.SetTo(game.Keyword("CraftingSmithingForge"));
        var wheel = game.Keyword("CraftingSmithingSharpeningWheel");
        string Plate(string actions) => SkyPatcher(game, "armor", $"filterByArmors=Armory.esp|{plate.FormKey.ID:X}:{actions}");
        return kind switch
        {
            "name" => new(plate.FormKey, "Armor", "Plate Cuirass", new SetName("Fine Plate"), new NameAspect(), "SkyPatcher",
                Plate(undone ? "fullName=~Plate Cuirass~" : "fullName=~Fine Plate~")),
            // a multiply touches the weight the export sets
            "weight" => new(plate.FormKey, "Armor", "Plate Cuirass", new SetField(RecordField.Weight, 20), new FieldAspect(RecordField.Weight), "SkyPatcher",
                Plate(undone ? "weightMult=2" : "weight=20")),
            "slot" => new(plate.FormKey, "Armor", "Plate Cuirass", new AddBipedSlot(52), new SlotAspect(52), "SkyPatcher", Plate("bipedSlotsToRemove=22")),
            "description" => new(plate.FormKey, "Armor", "Plate Cuirass", new SetDescription("Forged in the project."), new DescriptionAspect(), "Description Framework",
                Description(game, $"0x{plate.FormKey.ID:X}~Armory.esp|Forged elsewhere.")),
            "link" => new(recipe.FormKey, "ConstructibleObject", "RecipePlate", new SetLink(RecordLink.WorkbenchKeyword, wheel), new LinkAspect(RecordLink.WorkbenchKeyword),
                "SkyPatcher", SkyPatcher(game, "constructibleObject",
                    $"filterByCobjs=Armory.esp|{recipe.FormKey.ID:X}:workbenchKeyword=Skyrim.esm|{(undone ? game.Keyword("CraftingSmithingForge") : wheel).ID:X}")),
            "flag" => new(guard.FormKey, "Npc", "Guard", new SetRecordFlag(RecordFlagKind.Essential, true), new FlagAspect(RecordFlagKind.Essential), "SkyPatcher",
                SkyPatcher(game, "npc", $"filterByNpcs=Armory.esp|{guard.FormKey.ID:X}:{(undone ? "removeFlags" : "setFlags")}=essential")),
            "entry" => new(guard.FormKey, "Npc", "Guard", new RemoveEntry(RecordList.Factions, town.FormKey), new EntryAspect(RecordList.Factions, town.FormKey),
                "Spell Perk Item Distributor (SPID)", Rule(game, "Guards_DISTR.ini", $"Faction = 0x{town.FormKey.ID:X}~Armory.esp|NONE|0x{guard.FormKey.ID:X}~Armory.esp")),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
    }

    private static string SkyPatcher(SkyrimMo2 game, string folder, string line)
    {
        game.Files("Rules", "SKSE/Plugins/SkyPatcher.ini", SkyPatcherSettings);
        return Rule(game, $"SKSE/Plugins/SkyPatcher/{folder}/Rules.ini", line);
    }

    private static string Description(SkyrimMo2 game, string line)
    {
        game.Files("Rules", "SKSE/Plugins/DescriptionFramework.dll", "");
        return Rule(game, "Plate_DESC.ini", line);
    }

    private static string Rule(SkyrimMo2 game, string path, string line)
    {
        game.Files("Rules", path, line + "\n");
        return path;
    }
}
