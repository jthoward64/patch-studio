// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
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
        var result = ExportRun.Write(session, [ExportPresets.Plugin], tree.Path("out"), "Out", zip: false);

        replay.Problems.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe(["Out.esp"]);
        using var written = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        var exported = written.Armors.ShouldHaveSingleItem();
        exported.FormKey.ShouldBe(coat.FormKey);
        exported.Keywords!.Select(k => k.FormKey).ShouldBe([armorType.FormKey]);
    }
}
