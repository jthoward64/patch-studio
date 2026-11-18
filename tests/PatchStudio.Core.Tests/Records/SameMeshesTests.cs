// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class SameMeshesTests
{
    [Fact]
    public void FindsArmorsBuiltFromTheSameAddons()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirassAddon = master.ArmorAddons.AddNew("IronCuirassAA");
        var bootsAddon = master.ArmorAddons.AddNew("IronBootsAA");
        var plain = master.Armors.AddNew("IronCuirass");
        plain.Armature.Add(cuirassAddon.ToLink());
        var enchanted = master.Armors.AddNew("IronCuirassOfHealth");
        enchanted.Armature.Add(cuirassAddon.ToLink());
        var boots = master.Armors.AddNew("IronBoots");
        boots.Armature.Add(bootsAddon.ToLink());
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var records = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var armor = records.Kinds.Single(k => k.Name == "Armor");

        var same = SameMeshes.As(records, armor, records.Catalog(armor).Records.Where(r => r.FormKey == plain.FormKey));

        same.ShouldBe([plain.FormKey, enchanted.FormKey], ignoreOrder: true);
        var keys = SameMeshes.Keys(records, armor, records.Catalog(armor).Records);
        keys[plain.FormKey].ShouldBe(keys[enchanted.FormKey]);
        keys[boots.FormKey].ShouldNotBe(keys[plain.FormKey]);
        keys.Count.ShouldBe(3);
    }

    [Fact]
    public void AStackIsLedByTheRecordWhosePluginLoadsFirst()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var suitAddon = master.ArmorAddons.AddNew("VaultSuitAA");
        var suit = master.Armors.AddNew("VaultSuit");
        suit.Name = "Vault Suit";
        suit.Armature.Add(suitAddon.ToLink());
        master.Armors.AddNew("Ring");
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        var mod = new SkyrimMod(ModKey.FromFileName("Stats.esp"), SkyrimRelease.SkyrimSE);
        var tough = mod.Armors.AddNew("ToughVaultSuit");
        tough.Name = "A Tough Vault Suit";
        tough.Armature.Add(suitAddon.ToLink());
        tree.Dir($"{mods}/Stats");
        mod.WriteToBinary(tree.Path($"{mods}/Stats/Stats.esp"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Stats.esp\n");
        var records = new RecordResolver(GameData.Load(TestAmethyst.Profile(tree, "+Stats\n+Base\n")), RecordKinds.For(GameRelease.SkyrimSE));
        var armor = records.Kinds.Single(k => k.Name == "Armor");

        var stack = SameMeshes.Stacks(records, armor, records.Catalog(armor).Records).ShouldHaveSingleItem();

        stack.ShouldBe([suit.FormKey, tough.FormKey]);
    }
}
