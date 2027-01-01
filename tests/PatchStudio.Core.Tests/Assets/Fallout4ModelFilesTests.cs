// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class Fallout4ModelFilesTests
{
    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
    private readonly Dictionary<FormKey, IMajorRecordGetter> _records = [];

    [Fact]
    public void APathNamingMeshesOrItsAuthorsDataFolderIsReadBelowMeshes()
    {
        var armor = _mod.Armors.AddNew("Armor");
        // on Windows Mutagen takes no such path
        var rooted = OperatingSystem.IsWindows() ? @"Raider\F_Legs.nif" : @"\Raider\F_Legs.nif";
        foreach (var (male, female) in new[] { (@"meshes\Raider\M_Torso.nif", "MESHES/Raider/F_Torso.nif"), (@"Raider\M_Legs.nif", rooted), (@"C:\Projects\Fallout4\Build\PC\Data\MESHES\Raider\M_Arms.nif", @"Data\Meshes\Raider\F_Arms.nif") })
        {
            var addon = _mod.ArmorAddons.AddNew();
            addon.WorldModel = new GenderedItem<Model?>(new Model { File = male }, new Model { File = female });
            _records[addon.FormKey] = addon;
            var model = new ArmorAddonModel();
            model.ArmorAddon.SetTo(addon);
            armor.Armatures.Add(model);
        }

        ModelFiles.Of(armor, key => _records.GetValueOrDefault(key)).Select(f => f.Path).ShouldBe([
            "Meshes/Raider/M_Torso.nif",
            "Meshes/Raider/F_Torso.nif",
            "Meshes/Raider/M_Legs.nif",
            "Meshes/Raider/F_Legs.nif",
            "Meshes/Raider/M_Arms.nif",
            "Meshes/Raider/F_Arms.nif",
        ]);
    }

    [Fact]
    public void AnAddonsMaterialSwapGivesEveryShapeDrawnWithTheOriginalMaterialTheReplacementAndItsTextures()
    {
        var swap = _mod.MaterialSwaps.AddNew("RaiderSheer");
        swap.Substitutions.Add(new MaterialSubstitution { OriginalMaterial = @"Armor\Raider\Raider.bgsm", ReplacementMaterial = @"Armor\Raider\RaiderSheer.bgsm" });
        _records[swap.FormKey] = swap;
        var addon = _mod.ArmorAddons.AddNew();
        addon.WorldModel = new GenderedItem<Model?>(null, new Model { File = @"Raider\F_Torso.nif" });
        addon.WorldModel.Female!.MaterialSwap.SetTo(swap);
        _records[addon.FormKey] = addon;
        var armor = _mod.Armors.AddNew("Armor");
        var model = new ArmorAddonModel();
        model.ArmorAddon.SetTo(addon);
        armor.Armatures.Add(model);

        var swapped = ModelFiles.Of(armor, key => _records.GetValueOrDefault(key)).Single().Swaps.Single();

        var torso = swapped.Apply(new NifShape("Torso", ["raider_d.dds"], "Materials/armor/raider/raider.bgsm"));
        torso.Material.ShouldBe(@"Armor\Raider\RaiderSheer.bgsm");
        torso.Textures.ShouldBeEmpty();
        swapped.Apply(new NifShape("Belt", ["belt_d.dds"], "Materials/Armor/Raider/Belt.bgsm")).Material.ShouldBe("Materials/Armor/Raider/Belt.bgsm");
    }
}
