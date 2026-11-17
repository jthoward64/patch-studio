// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class RecordCatalogTests
{
    [Fact]
    public void ReadsOneTypeAtTheLastPluginToChangeEachRecord()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        cuirass.Name = "Iron Cuirass";
        master.Armors.AddNew("IronBoots").Name = "Iron Boots";
        master.Weapons.AddNew("IronSword").Name = "Iron Sword";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        patch.Armors.GetOrAddAsOverride(cuirass).Name = "Rusty Cuirass";
        tree.Dir($"{mods}/Patch");
        patch.WriteToBinary(tree.Path($"{mods}/Patch/Patch.esp"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n");
        var armor = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Armor");

        var catalog = RecordCatalog.Read(GameData.Load(TestAmethyst.Profile(tree, "+Patch\n+Base\n")), armor);

        catalog.Unreadable.ShouldBeEmpty();
        catalog.Records.Select(r => (r.EditorId, r.Name, r.Plugin.FileName.String, r.Origin.FileName.String)).ShouldBe(
        [
            ("IronCuirass", "Rusty Cuirass", "Patch.esp", "Base.esm"),
            ("IronBoots", "Iron Boots", "Base.esm", "Base.esm"),
        ]);
        catalog.Records[0].Overrides.Select(p => p.FileName.String).ShouldBe(["Base.esm", "Patch.esp"]);
    }
}
