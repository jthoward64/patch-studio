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
    public void APathNamingMeshesIsNotPrefixedTwice()
    {
        var armor = _mod.Armors.AddNew("Armor");
        foreach (var (male, female) in new[] { (@"meshes\Raider\M_Torso.nif", "MESHES/Raider/F_Torso.nif"), (@"Raider\M_Legs.nif", @"\Raider\F_Legs.nif") })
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
        ]);
    }
}
