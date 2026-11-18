// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

public sealed class SkyPatcherRuntimeLayerTests
{
    [Fact]
    public void AppliesItemLinesAsSkyPatcherMatchesThem()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var a = master.Keywords.AddNew("A");
        var b = master.Keywords.AddNew("MarkB");
        var c = master.Keywords.AddNew("C");
        var helmet = master.Armors.AddNew("IronHelmet");
        var boots = master.Armors.AddNew("IronBoots");
        var hood = master.Armors.AddNew("Cowl");
        hood.Name = "Black Hood";
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        static string Pipe(FormKey k) => $"Skyrim.esm|{k.ID:X}";
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableArmorPatching=1\n";
        modlist.Files["SKSE/Plugins/SkyPatcher/armor/a.ini"] = $"""
            filterByArmors={Pipe(helmet.FormKey)}:keywordsToAdd={Pipe(a.FormKey)}
            filterByKeywords={Pipe(a.FormKey)}:filterByEditorIdContains=boots:keywordsToAdd=MarkB
            filterByNameContains=HOOD:fullName=~Hooded~ ;a comment:keywordsToAdd={Pipe(a.FormKey)}
            filterByBipedSlots=32:keywordsToAdd={Pipe(a.FormKey)}
            filterByArmors={Pipe(helmet.FormKey)}:filterByKeywords=Skyrim.esm|FFFFF:weight=3
            filterByKeywords=Skyrim.esm|FFFFF:value=99
            filterByModNames=skyrim.esm:value=5
            filterByAnimationTypeOr=Bow:keywordsToAdd={Pipe(c.FormKey)}
            """;

        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(helmet)).ShouldBe(
        [
            new AddKeyword(helmet.FormKey, new KeywordForm(a.FormKey)),
            new AddKeyword(helmet.FormKey, new KeywordForm(b.FormKey)),
            new AddKeyword(helmet.FormKey, new KeywordForm(c.FormKey)),
            new SetField(helmet.FormKey, RecordField.Weight, 3),
        ], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(boots)).ShouldBe(
        [
            new AddKeyword(boots.FormKey, new KeywordForm(b.FormKey)),
            new AddKeyword(boots.FormKey, new KeywordForm(c.FormKey)),
        ], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(hood)).ShouldBe(
        [
            new AddKeyword(hood.FormKey, new KeywordForm(c.FormKey)),
            new SetName(hood.FormKey, "Hooded"),
        ], ignoreOrder: true);
        layer.Problems.Count.ShouldBe(2);
        layer.Info.Edits.ShouldNotContain(typeof(AddBipedSlot));
    }

    [Fact]
    public void ChangesBipedSlotsByTheirBitAddingBeforeRemovingLineByLine()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        var ring = master.Armors.AddNew("Ring");
        ring.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Ring };
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableArmorPatching=1\n";
        modlist.Files["SKSE/Plugins/SkyPatcher/armor/a.ini"] = $"""
            filterByArmors=Skyrim.esm|{cuirass.FormKey.ID:X}:bipedSlotsToAdd=22, 7x,abc,40,-1
            filterByArmors=Skyrim.esm|{cuirass.FormKey.ID:X}:bipedSlotsToAdd=1:bipedSlotsToRemove=1,2
            """;

        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();

        const string File = "SKSE/Plugins/SkyPatcher/armor/a.ini";
        layer.ExpandDeclared(modlist.Context(cuirass)).ShouldBe(
        [
            new AddBipedSlot(cuirass.FormKey, 37),
            new AddBipedSlot(cuirass.FormKey, 52),
            new RemoveBipedSlot(cuirass.FormKey, 32),
        ], ignoreOrder: true);
        layer.Expand(modlist.Context(cuirass)).ShouldBe(
        [
            new RuntimeEdit(new AddBipedSlot(cuirass.FormKey, 37), new RuleSource(File, 1)),
            new RuntimeEdit(new AddBipedSlot(cuirass.FormKey, 52), new RuleSource(File, 1)),
            new RuntimeEdit(new RemoveBipedSlot(cuirass.FormKey, 32), new RuleSource(File, 2)),
        ]);
        layer.Info.Edits.ShouldContain(typeof(AddBipedSlot));
        layer.ExpandDeclared(modlist.Context(ring)).ShouldBeEmpty();
        layer.Problems.ShouldBeEmpty();
    }
}
