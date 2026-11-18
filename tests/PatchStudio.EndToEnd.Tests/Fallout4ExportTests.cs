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
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

public sealed class Fallout4ExportTests
{
    [Fact]
    public void ATraitOnAGameFolderModlistExportsToAPluginTheGameCanLoad()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var armorType = master.Keywords.AddNew("ObjectTypeArmor");
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        var mod = new Fallout4Mod(ModKey.FromFileName("Outfitter.esp"), Fallout4Release.Fallout4);
        var coat = mod.Armors.AddNew("FieldCoat");
        coat.Name = "Field Coat";
        mod.WriteToBinary(tree.Path("game/Data/Outfitter.esp"));
        var modlist = Modlist.Discovered("Test", new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Outfitter.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);
        var armor = session.Records.Kinds.Single(k => k.Name == "Armor");
        session.Contexts(armor, session.Records.Catalog(armor).Records);

        var replay = session.Do([new ApplyTrait("vanilla:ObjectTypeArmor", [coat.FormKey])]);
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        replay.Problems.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe(["Out.esp"]);
        using var written = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        var exported = written.Armors.ShouldHaveSingleItem();
        exported.FormKey.ShouldBe(coat.FormKey);
        exported.Keywords!.Select(k => k.FormKey).ShouldBe([armorType.FormKey]);
    }

    [Fact]
    public void SlotsExportedToRobCoReadBackAsTheSameSlotsOnceInstalled()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var vest = master.Armors.AddNew("Vest");
        vest.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([33]) };
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        tree.File("game/Data/F4SE/Plugins/RobCo_Patcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var modlist = Modlist.Discovered("Test", new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "")));
        var session = Open(modlist);
        session.Do([new AddManualEdit(new Edit(vest.FormKey, new AddBipedSlot(41))), new AddManualEdit(new Edit(vest.FormKey, new RemoveBipedSlot(33)))]);
        session.ChooseFormat(new EditType(nameof(AddBipedSlot), "Armor"), "robco");
        session.ChooseFormat(new EditType(nameof(RemoveBipedSlot), "Armor"), "robco");
        const string Path = "F4SE/Plugins/RobCo_Patcher/armor/Manual/Fallout4.esm.ini";

        var result = ExportRun.Write(session, ExportFormat.PatcherConfig, tree.Path("out"), "Out", zip: false);
        result.Problems.ShouldBeEmpty();
        tree.Lines($"out/{Path}").ShouldContain($"filterByArmors=Fallout4.esm|{vest.FormKey.ID:X}:bipedSlotsToAdd=11:bipedSlotsToRemove=3");
        tree.File($"game/Data/{Path}", File.ReadAllText(tree.Path($"out/{Path}")));
        var installed = Open(modlist);
        var armor = installed.Records.Kinds.Single(k => k.Name == "Armor");

        installed.EffectiveSlots(armor, installed.Records.Catalog(armor).Records)[vest.FormKey]!.ShouldBe([41]);
    }

    private static ProjectSession Open(Modlist modlist)
    {
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);
        var armor = session.Records.Kinds.Single(k => k.Name == "Armor");
        session.Contexts(armor, session.Records.Catalog(armor).Records);
        return session;
    }
}
