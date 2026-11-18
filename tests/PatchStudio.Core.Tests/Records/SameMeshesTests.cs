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
        var cuirassAddon = Addon(master, "IronCuirassAA", "armor/iron/cuirass.nif");
        var bootsAddon = Addon(master, "IronBootsAA", "armor/iron/boots.nif");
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

        var same = SameMeshes.As(records, armor, records.Catalog(armor).Records.Where(r => r.FormKey == plain.FormKey), textures: true);

        same.ShouldBe([plain.FormKey, enchanted.FormKey], ignoreOrder: true);
        var keys = SameMeshes.Keys(records, armor, records.Catalog(armor).Records, textures: true);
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
        var suitAddon = Addon(master, "VaultSuitAA", "armor/vault/suit.nif");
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

        var stack = SameMeshes.Stacks(records, armor, records.Catalog(armor).Records, textures: true).ShouldHaveSingleItem();

        stack.ShouldBe([suit.FormKey, tough.FormKey]);
    }

    [Fact]
    public void AddonsOfTheirOwnWithTheSameModelsMatchAndTextureOverridesSplitThemWhenAsked()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var red = master.TextureSets.AddNew("RedTextures");
        var plain = master.Armors.AddNew("Plain");
        plain.Armature.Add(Addon(master, "PlainAA", "Armor/Dress.nif").ToLink());
        var copy = master.Armors.AddNew("Copy");
        copy.Armature.Add(Addon(master, "CopyAA", "armor\\dress.nif").ToLink());
        var tinted = master.Armors.AddNew("Tinted");
        var tintedAddon = Addon(master, "TintedAA", "armor/dress.nif");
        tintedAddon.WorldModel!.Female!.AlternateTextures = [new AlternateTexture { Name = "Dress", Index = 0, NewTexture = red.ToLink() }];
        tinted.Armature.Add(tintedAddon.ToLink());
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var records = new RecordResolver(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), RecordKinds.For(GameRelease.SkyrimSE));
        var armor = records.Kinds.Single(k => k.Name == "Armor");
        var all = records.Catalog(armor).Records;

        SameMeshes.Stacks(records, armor, all, textures: true).ShouldHaveSingleItem().ShouldBe([plain.FormKey, copy.FormKey], ignoreOrder: true);
        SameMeshes.Stacks(records, armor, all, textures: false).ShouldHaveSingleItem().ShouldBe([plain.FormKey, copy.FormKey, tinted.FormKey], ignoreOrder: true);
    }

    private static ArmorAddon Addon(SkyrimMod mod, string editorId, string model)
    {
        var addon = mod.ArmorAddons.AddNew(editorId);
        addon.WorldModel = new Mutagen.Bethesda.Plugins.Records.GenderedItem<Model?>(null, new Model { File = model });
        return addon;
    }
}
