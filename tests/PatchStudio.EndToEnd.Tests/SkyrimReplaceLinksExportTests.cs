// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>A record exported with forms it links to replaced by others.</summary>
public sealed class SkyrimReplaceLinksExportTests
{
    [Fact]
    public void ReplacingFormsWritesTheirReplacementsInEveryLinkTheRecordHoldsLeavingOtherLinks()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var iron = master.Keywords.AddNew("ArmorMaterialIron");
        var steel = master.Keywords.AddNew("ArmorMaterialSteel");
        var heavy = master.Keywords.AddNew("ArmorHeavy");
        var ironBody = master.ArmorAddons.AddNew("IronBodyAA");
        var steelBody = master.ArmorAddons.AddNew("SteelBodyAA");
        var cuirass = master.Armors.AddNew("ArmorIronCuirass");
        cuirass.Name = "Iron Armor";
        cuirass.Keywords = [iron.ToLink(), heavy.ToLink()];
        cuirass.Armature.Add(ironBody.ToLink());
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Skyrim.esm"));
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.SkyrimSE, tree.Path("game"), tree.File("plugins.txt", "")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);

        session.Do(
        [
            new AddRule(new Edit(cuirass.FormKey, new ReplaceLinks(iron.FormKey, steel.FormKey))),
            new AddRule(new Edit(cuirass.FormKey, new ReplaceLinks(ironBody.FormKey, steelBody.FormKey))),
        ]).Problems.ShouldBeEmpty();
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        using var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var armor = written.Armors.ShouldHaveSingleItem();
        armor.Keywords!.Select(k => k.FormKey).ShouldBe([steel.FormKey, heavy.FormKey], ignoreOrder: true);
        armor.Armature.Select(a => a.FormKey).ShouldBe([steelBody.FormKey]);
        armor.Name!.String.ShouldBe("Iron Armor");
    }
}
