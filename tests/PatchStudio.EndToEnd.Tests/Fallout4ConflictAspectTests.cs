// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using Shouldly;
using ObjectModProperty = PatchStudio.Contract.Edits.ObjectModProperty;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>The changes only Fallout 4 records take, exported in a plugin and changed back in game by an installed RobCo Patcher rule.</summary>
public sealed class Fallout4ConflictAspectTests
{
    [Theory]
    [InlineData("attach", true)]
    [InlineData("attach", false)]
    [InlineData("property", true)]
    [InlineData("property", false)]
    public void AnExportedEditRobCoChangesBackInGameIsWarnedOfWithItsRuleAndOneThatAgreesIsNot(string kind, bool undone)
    {
        using var tree = new TempTree();
        var goods = new Fallout4Mod(ModKey.FromFileName("Goods.esp"), Fallout4Release.Fallout4);
        var slot = goods.Keywords.AddNew("ap_Lining");
        var coat = goods.Armors.AddNew("Coat");
        coat.Name = "Coat";
        var lining = new ArmorModification(goods) { EditorID = "Lining" };
        goods.ObjectModifications.Add(lining);
        var weight = ObjectModPropertyIds.Name("ArmorModification", 4)!;
        var (record, recordKind, name, change, aspect, folder, line) = kind switch
        {
            "attach" => (coat.FormKey, "Armor", "Coat", (Change)new AddAttachParentSlot(slot.FormKey), (ConflictAspect)new AttachParentSlotAspect(slot.FormKey), "armor",
                $"filterByArmors=Goods.esp|{coat.FormKey.ID:X}:attachParentSlotKeywordsTo{(undone ? "Remove" : "Add")}=Goods.esp|{slot.FormKey.ID:X}"),
            "property" => (lining.FormKey, "ArmorModification", "Lining", new AddObjectModProperty(new ObjectModProperty(weight, ObjectModValueType.Number, ObjectModFunction.Set, 2)),
                new ObjectModPropertyAspect(weight), "objectModification", $"filterByOMod=Goods.esp|{lining.FormKey.ID:X}:oModPropertiesToAdd=weight~float~set~{(undone ? 5 : 2)}"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        var session = Open(tree, goods, folder, line);
        ListedRecord.Of(session, record, recordKind);
        session.Do([new AddRule(new Edit(record, change))]).Problems.ShouldBeEmpty();

        var conflicts = session.RuntimeConflicts(ExportFormat.Plugin, "Out");

        conflicts.ShouldBe(undone ? [new RuntimeConflict(record, name, aspect, new RuntimeOrigin("RobCo Patcher", new RuleSource(Path(folder), 1), null))] : []);
    }

    // a game folder of an empty Fallout4.esm and the plugin, with RobCo Patcher patching armor and object mods by one rule
    private static ProjectSession Open(TempTree tree, Fallout4Mod plugin, string folder, string line)
    {
        tree.Dir("game/Data");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        plugin.WriteToBinary(tree.Path($"game/Data/{plugin.ModKey.FileName}"));
        tree.File("game/Data/F4SE/Plugins/RobCo_Patcher.ini", "[Patcher]\niEnableArmorPatching=1\niEnableObjectModificationPatching=1\n");
        tree.File($"game/Data/{Path(folder)}", line + "\n");
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", $"*{plugin.ModKey.FileName}\n")));
        return new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);
    }

    private static string Path(string folder) => $"F4SE/Plugins/RobCo_Patcher/{folder}/Rules.ini";
}
