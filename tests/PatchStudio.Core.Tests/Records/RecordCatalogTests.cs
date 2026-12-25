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

    [Fact]
    public void OneRecordAloneKeepsItsTypeInACatalogOfSeveral()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("IronCuirass");
        master.Weapons.AddNew("IronSword");
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        List<RecordKind> kinds = [.. RecordKinds.For(GameRelease.SkyrimSE).Where(k => k.Name is "Armor" or "Weapon")];
        var read = RecordCatalog.ReadAll(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), kinds);
        var all = RecordCatalog.Of(RecordKinds.All("All"), read.Values);
        var sword = all.Records.Single(r => r.EditorId == "IronSword");

        var alone = all.Only(sword);

        alone.Records.ShouldBe([sword]);
        alone.KindOf(sword).Name.ShouldBe("Weapon");
        alone.Kinds.Select(k => k.Name).ShouldBe(["Weapon"]);
        read[kinds.Single(k => k.Name == "Weapon")].Only(sword).KindOf(sword).Name.ShouldBe("Weapon");
    }

    [Fact]
    public void ReadsSeveralTypesTogetherAsEachAlone()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        cuirass.Name = "Iron Cuirass";
        master.Weapons.AddNew("IronSword").Name = "Iron Sword";
        master.MiscItems.AddNew("Coin");
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        patch.Armors.GetOrAddAsOverride(cuirass).Name = "Rusty Cuirass";
        tree.Dir($"{mods}/Patch");
        patch.WriteToBinary(tree.Path($"{mods}/Patch/Patch.esp"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Patch\n+Base\n"));
        List<RecordKind> kinds = [.. RecordKinds.For(GameRelease.SkyrimSE).Where(k => k.Name is "Armor" or "Weapon" or "MiscItem" or "Static")];

        var together = RecordCatalog.ReadAll(data, kinds);

        together.Keys.ShouldBe(kinds, ignoreOrder: true);
        foreach (var kind in kinds)
        {
            static string Shown(RecordSummary r) => $"{r.FormKey} {r.EditorId} {r.Name} {string.Join(',', r.Overrides)}";
            together[kind].Records.Select(Shown).ShouldBe(RecordCatalog.Read(data, kind).Records.Select(Shown));
        }
        together[kinds.Single(k => k.Name == "Armor")].Records.Single().Name.ShouldBe("Rusty Cuirass");
        together[kinds.Single(k => k.Name == "Static")].Records.ShouldBeEmpty();
    }

    [Fact]
    public void ReadsEachArmorsAndWeaponsTypeFromTheWinningPlugin()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor };
        master.Armors.AddNew("Ring");
        master.Weapons.AddNew("Bow").Data = new WeaponData { AnimationType = WeaponAnimationType.Bow };
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        patch.Armors.GetOrAddAsOverride(cuirass).BodyTemplate!.ArmorType = ArmorType.LightArmor;
        tree.Dir($"{mods}/Patch");
        patch.WriteToBinary(tree.Path($"{mods}/Patch/Patch.esp"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Patch\n+Base\n"));
        var kinds = RecordKinds.For(GameRelease.SkyrimSE);

        RecordCatalog.Read(data, kinds.Single(k => k.Name == "Armor")).Records.Select(r => (r.EditorId, r.Type)).ShouldBe([("Cuirass", "LightArmor"), ("Ring", null)]);
        RecordCatalog.Read(data, kinds.Single(k => k.Name == "Weapon")).Records.ShouldHaveSingleItem().Type.ShouldBe("Bow");
    }
}
