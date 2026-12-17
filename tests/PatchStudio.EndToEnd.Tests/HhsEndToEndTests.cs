// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>A heel height HHS reads beside an armor's mesh shows on the armor, and one the project sets exports as HHS's text and reads back.</summary>
public sealed class HhsEndToEndTests
{
    [Fact]
    public void AnInstalledHeightShowsAndOneSetInAnHhsLayerExportsBesideTheMeshAndReadsBack()
    {
        using var tree = new TempTree();
        var heels = Heels(tree);
        var session = Open(tree);

        Height(session).ShouldBe((7.5, new RuleSource("Meshes/Shoes/Heels.txt", 1)));
        session.Edit(p => LayerOperations.Add(p, new RulesLayer("heels", "Heels", "hhs")));
        session.Do([new AddRule(new Edit(heels, new SetField(RecordField.HeelHeight, 9.25)))]).Problems.ShouldBeEmpty();
        var result = session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        result.Files.ShouldContain("Meshes/Shoes/Heels.txt");
        File.ReadAllText(tree.Path("out/Meshes/Shoes/Heels.txt")).ShouldBe("Height = 9.25");
        File.Copy(tree.Path("out/Meshes/Shoes/Heels.txt"), tree.Path("game/Data/Meshes/Shoes/Heels.txt"), overwrite: true);
        Height(Open(tree)).ShouldBe((9.25, new RuleSource("Meshes/Shoes/Heels.txt", 1)));
    }

    [Fact]
    public async Task TheHeelHeightTraitShowsTheInstalledHeightAndAnotherSetThereShowsExportsAndCanLowerTheShoeToTheGround()
    {
        using var tree = new TempTree();
        var heels = Heels(tree);
        var session = Open(tree);
        TraitState State() => session.TraitStates(session.Contexts(session.Records.Kind("Armor"), [session.Records.Catalog(session.Records.Kind("Armor")).Records.Single()]))
            .Single(s => s.Trait.QualifiedName == "hhs:HeelHeight");

        (State().Value, State().Applied, State().GivenBy!.Single().Rule).ShouldBe((TraitValue.Of(7.5), 0, new RuleSource("Meshes/Shoes/Heels.txt", 1)));
        session.Edit(p => LayerOperations.Add(p, new RulesLayer("heels", "Heels", "hhs")));
        session.Do([new ApplyTrait("hhs:HeelHeight", [heels], Value: TraitValue.Of(9.25))]).Problems.ShouldBeEmpty();
        await session.Settled();
        (State().Value, State().Applied).ShouldBe((TraitValue.Of(9.25), 1));
        session.Do([new ApplyTrait("hhs:HeelHeight", [heels], Value: TraitValue.Of(0))]).Problems.ShouldBeEmpty();
        await session.Settled();
        State().Value.ShouldBe(TraitValue.Of(0));
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out", zip: false).Problems.ShouldBeEmpty();

        (await File.ReadAllTextAsync(tree.Path("out/Meshes/Shoes/Heels.txt"), TestContext.Current.CancellationToken)).ShouldBe("Height = 0");
        File.Copy(tree.Path("out/Meshes/Shoes/Heels.txt"), tree.Path("game/Data/Meshes/Shoes/Heels.txt"), overwrite: true);
        session = Open(tree);
        State().Value.ShouldBeNull();
    }

    // heels of one mesh HHS lifts by 7.5
    private static FormKey Heels(TempTree tree)
    {
        var shoes = new Fallout4Mod(ModKey.FromFileName("Shoes.esp"), Fallout4Release.Fallout4);
        var addon = new ArmorAddon(shoes) { EditorID = "HeelsAA", WorldModel = new GenderedItem<Model?>(null, new Model { File = "Shoes\\Heels.nif" }) };
        shoes.ArmorAddons.Add(addon);
        var heels = shoes.Armors.AddNew("Heels");
        heels.Armatures.Add(new ArmorAddonModel { ArmorAddon = addon.ToNullableLink() });
        tree.Dir("game/Data/F4SE/Plugins");
        tree.Dir("game/Data/Meshes/Shoes");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        shoes.WriteToBinary(tree.Path("game/Data/Shoes.esp"));
        File.WriteAllBytes(tree.Path("game/Data/F4SE/Plugins/HHS.dll"), []);
        File.WriteAllText(tree.Path("game/Data/Meshes/Shoes/Heels.txt"), "Height=7.5");
        return heels.FormKey;
    }

    private static ProjectSession Open(TempTree tree)
    {
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Shoes.esp\n")));
        return new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), BuiltPatchers.All);
    }

    // the height the frameworks give the armor, with the file giving it
    private static (double Height, RuleSource Source) Height(ProjectSession session)
    {
        var kind = session.Records.Kind("Armor");
        var armor = session.Contexts(kind, session.Records.Catalog(kind).Records).Single();
        var edit = session.Baseline(armor).ShouldHaveSingleItem();
        return (((SetField)edit.Edit.Change).Value, edit.Origin.ShouldBeOfType<RuntimeOrigin>().Rule);
    }
}
