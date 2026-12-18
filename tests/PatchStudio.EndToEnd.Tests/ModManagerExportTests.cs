// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>A trait applied and exported through each mod manager's own layout, as deployed on disk.</summary>
public sealed class ModManagerExportTests
{
    [Fact]
    public void AnAmethystGroupProfileDeployedAsLinksListsTheModsArmorOnceAndExportsAgainstIt()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "creating symlinks needs a privilege on Windows");
        using var tree = new TempTree();
        var (master, plate) = Plugins(tree, "Skyrim Special Edition/profiles/Member/mods/Armory");
        tree.File("Skyrim Special Edition/profiles/P/profile_state.json", $$$"""{"profile_settings": {"game_path": "{{{tree.Path("game")}}}", "profile_specific_mods": true}}""");
        tree.File("Skyrim Special Edition/profiles/P/modlist.txt", "+Armory\n");
        tree.File("Skyrim Special Edition/profiles/P/plugins.txt", "*Armory.esp\n");
        tree.Dir("Skyrim Special Edition/profiles/P/mods");
        tree.Dir("config/games/Skyrim Special Edition");
        Directory.CreateSymbolicLink(tree.Path("Skyrim Special Edition/profiles/P/mods/Armory"), "../../Member/mods/Armory");
        File.CreateSymbolicLink(tree.Path("game/Data/Armory.esp"), tree.Path("Skyrim Special Edition/profiles/Member/mods/Armory/Armory.esp"));

        var session = Open(new AmethystProfile(tree.Path("Skyrim Special Edition"), "P", tree.Path("config")), tree.Path("project"));

        session.Records.Data.Loose.Files.Single(f => f.Path == "Armory.esp").Layer.Kind.ShouldBe(DataLayerKind.Mod);
        Exported(tree, session, master, plate);
    }

    [Fact]
    public void AVortexDeploymentListsTheDeployedArmorAsItsModsAndExportsAgainstIt()
    {
        using var tree = new TempTree();
        var (master, plate) = Plugins(tree, "staging/Armory");
        File.Copy(tree.Path("staging/Armory/Armory.esp"), tree.Path("game/Data/Armory.esp"));
        tree.File("game/Data/vortex.deployment.json", JsonSerializer.Serialize(new
        {
            version = 1,
            stagingPath = tree.Path("staging"),
            files = new[] { new { relPath = "Armory.esp", source = "Armory", target = "", time = 0 } },
        }));

        var session = Open(new VortexDeployment(GameRelease.SkyrimSE, tree.Path("game"), tree.File("plugins.txt", "*Armory.esp\n")), tree.Path("project"));

        session.Records.Data.Loose.Files.Single(f => f.Path == "Armory.esp").Layer.Name.ShouldBe("Armory");
        session.Records.Data.Source.ModsDirectory.ShouldBe(tree.Path("staging"));
        Exported(tree, session, master, plate);
    }

    // Skyrim.esm with the weight keywords in the game's data, and a plugin of one light-keyworded armor in the mod folder given
    private static (SkyrimMod Master, Armor Plate) Plugins(TempTree tree, string modFolder)
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        master.Keywords.AddNew("ArmorHeavy");
        var light = master.Keywords.AddNew("ArmorLight");
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Skyrim.esm"));
        var armory = new SkyrimMod(ModKey.FromFileName("Armory.esp"), SkyrimRelease.SkyrimSE);
        var plate = armory.Armors.AddNew("PlateCuirass");
        plate.Keywords = [light.ToLink()];
        tree.Dir(modFolder);
        armory.WriteToBinary(tree.Path($"{modFolder}/Armory.esp"));
        return (master, plate);
    }

    private static ProjectSession Open(ModlistSource source, string folder)
    {
        var modlist = Modlist.Discovered(source);
        return new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), folder, BuiltPatchers.All);
    }

    // listed once, made heavy, exported against the mod's plugin and read back
    private static void Exported(TempTree tree, ProjectSession session, SkyrimMod master, Armor plate)
    {
        var armor = session.Records.Kind("Armor");
        session.Records.Catalog(armor).Records.Select(r => r.FormKey).ShouldBe([plate.FormKey]);
        ListedRecord.Of(session, plate.FormKey);

        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).Problems.ShouldBeEmpty();
        var result = session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");

        result.Problems.ShouldBeEmpty();
        using var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        written.ModHeader.MasterReferences.Select(m => m.Master.FileName.String).ShouldBe(["Skyrim.esm", "Armory.esp"], ignoreOrder: true);
        written.Armors.Single().Keywords!.Select(k => k.FormKey).ShouldBe([master.Keywords.Single(k => k.EditorID == "ArmorHeavy").FormKey]);
    }
}
