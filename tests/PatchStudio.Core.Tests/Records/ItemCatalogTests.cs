// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class ItemCatalogTests
{
    [Fact]
    public void TheLastPluginToChangeAnItemWinsIt()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        cuirass.Name = "Iron Cuirass";
        master.Weapons.AddNew("IronSword").Name = "Iron Sword";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        patch.Armors.GetOrAddAsOverride(cuirass).Name = "Rusty Cuirass";
        tree.Dir($"{mods}/Patch");
        patch.WriteToBinary(tree.Path($"{mods}/Patch/Patch.esp"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n");

        var catalog = ItemCatalog.Read(GameData.Load(TestAmethyst.Profile(tree, "+Patch\n+Base\n")));

        catalog.Unreadable.ShouldBeEmpty();
        catalog.Items.Select(i => (i.EditorId, i.Name, i.Kind, i.Plugin.FileName.String, i.Origin.FileName.String)).ShouldBe(
        [
            ("IronCuirass", "Rusty Cuirass", ItemKind.Armor, "Patch.esp", "Base.esm"),
            ("IronSword", "Iron Sword", ItemKind.Weapon, "Base.esm", "Base.esm"),
        ]);
    }
}
