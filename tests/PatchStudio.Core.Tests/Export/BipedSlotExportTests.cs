// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Export;

public sealed class BipedSlotExportTests
{
    [Fact]
    public void ASkyrimArmorsSlotsChangeOnItAndEveryAddonItIsBuiltFromWhichGatherTheChangesOfEachArmorSharingThem()
    {
        using var tree = new TempTree();
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Base.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var addon = master.ArmorAddons.AddNew("PlateAA");
        addon.BodyTemplate = new Skyrim.BodyTemplate { FirstPersonFlags = Flags(32) };
        var plate = master.Armors.AddNew("Plate");
        plate.BodyTemplate = new Skyrim.BodyTemplate { FirstPersonFlags = Flags(32), ArmorType = Skyrim.ArmorType.HeavyArmor };
        plate.Armature.Add(addon.ToLink());
        var dress = master.Armors.AddNew("Dress");
        dress.BodyTemplate = new Skyrim.BodyTemplate { FirstPersonFlags = Flags(32) };
        dress.Armature.Add(addon.ToLink());
        var (writer, records, modlist) = Open(tree, master, GameRelease.SkyrimSE, [plate.FormKey, dress.FormKey]);

        var result = writer.Write(new WriteRequest(
            [new Edit(plate.FormKey, new AddBipedSlot(52)), new Edit(plate.FormKey, new RemoveBipedSlot(32)), new Edit(dress.FormKey, new AddBipedSlot(49))], records, modlist, tree.Path("out"), "Studio"));

        result.Problems.ShouldBeEmpty();
        using var patch = Skyrim.SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Studio.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var armors = patch.Armors.ToDictionary(a => a.EditorID!);
        BipedSlotMask.Of(armors["Plate"])!.Order().ShouldBe([52]);
        armors["Plate"].BodyTemplate!.ArmorType.ShouldBe(Skyrim.ArmorType.HeavyArmor);
        BipedSlotMask.Of(armors["Dress"])!.Order().ShouldBe([32, 49]);
        BipedSlotMask.Of(patch.ArmorAddons.ShouldHaveSingleItem())!.Order().ShouldBe([49, 52]);
    }

    [Fact]
    public void AFallout4ArmorsAddonsTakeTheSlotItIsGiven()
    {
        using var tree = new TempTree();
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var addon = master.ArmorAddons.AddNew("VestAA");
        addon.BodyTemplate = new Fallout4.BodyTemplate { FirstPersonFlags = (Fallout4.BipedObjectFlag)BipedSlotFlags.Of([33]) };
        var vest = master.Armors.AddNew("Vest");
        vest.BipedBodyTemplate = new Fallout4.BipedBodyTemplate { FirstPersonFlags = (Fallout4.BipedObjectFlag)BipedSlotFlags.Of([33]) };
        vest.Armatures.Add(new Fallout4.ArmorAddonModel { ArmorAddon = new FormLinkNullable<Fallout4.IArmorAddonGetter>(addon.FormKey) });
        var (writer, records, modlist) = Open(tree, master, GameRelease.Fallout4, [vest.FormKey]);

        writer.Write(new WriteRequest([new Edit(vest.FormKey, new AddBipedSlot(41))], records, modlist, tree.Path("out"), "Studio")).Problems.ShouldBeEmpty();

        using var patch = Fallout4.Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Studio.esp"), Fallout4.Fallout4Release.Fallout4);
        BipedSlotMask.Of(patch.Armors.ShouldHaveSingleItem())!.Order().ShouldBe([33, 41]);
        BipedSlotMask.Of(patch.ArmorAddons.ShouldHaveSingleItem())!.Order().ShouldBe([33, 41]);
    }

    private static Skyrim.BipedObjectFlag Flags(params int[] slots) => (Skyrim.BipedObjectFlag)BipedSlotFlags.Of(slots);

    private static (EspWriter Writer, IReadOnlyDictionary<FormKey, IRecordContext> Records, ModlistContext Modlist) Open(
        TempTree tree, Mutagen.Bethesda.Plugins.Records.IMod master, GameRelease release, FormKey[] targets)
    {
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        tree.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(release, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(release));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kinds.Single(k => k.Name == "Keyword")));
        var records = resolver.Resolve(targets, [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var addons = resolver.Kinds.Single(k => k.Name == "ArmorAddon");
        return (new EspWriter(release, data.LoadOrder, GameLanguage.Of(data.Source), keys => resolver.Resolve(keys, [addons])), records, modlist);
    }
}
