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
    public void AfterLinesChangeARecordExpandsAsBeforeUnlessAChangedLineCanMatchIt()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var mark = master.Keywords.AddNew("Mark");
        var helmet = master.Armors.AddNew("IronHelmet");
        var boots = master.Armors.AddNew("IronBoots");
        var sword = master.Weapons.AddNew("IronSword");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        static string Pipe(FormKey k) => $"Skyrim.esm|{k.ID:X}";
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableArmorPatching=1\n";
        var lines = $"filterByArmors={Pipe(boots.FormKey)}:keywordsToAdd={Pipe(mark.FormKey)}\n";
        modlist.Files["SKSE/Plugins/SkyPatcher/armor/a.ini"] = lines;
        var before = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();
        modlist.Files["SKSE/Plugins/SkyPatcher/armor/a.ini"] = lines + $"filterByArmors={Pipe(helmet.FormKey)}:weight=3\n";
        var formScoped = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();
        modlist.Files["SKSE/Plugins/SkyPatcher/armor/a.ini"] = lines + "filterByModNames=Skyrim.esm:value=5\n";
        var scanned = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();

        bool Alike(IRuntimeLayer after, Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter record)
        {
            var context = modlist.Context(record);
            var alike = after.ExpandsAsBefore(before, context, [.. before.Expand(context)]);
            if (alike)
            {
                after.Expand(context).ShouldBe(before.Expand(context));
            }
            return alike;
        }

        (Alike(formScoped, helmet), Alike(formScoped, boots), Alike(formScoped, sword)).ShouldBe((false, true, true));
        (Alike(scanned, helmet), Alike(scanned, boots)).ShouldBe((false, false));
    }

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
        modlist.Binary["SKSE/Plugins/po3_Tweaks.dll"] = [];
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
            new Edit(helmet.FormKey, new AddKeyword(new KeywordForm(a.FormKey))),
            new Edit(helmet.FormKey, new AddKeyword(new KeywordForm(b.FormKey))),
            new Edit(helmet.FormKey, new AddKeyword(new KeywordForm(c.FormKey))),
            new Edit(helmet.FormKey, new SetField(RecordField.Weight, 3)),
        ], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(boots)).ShouldBe(
        [
            new Edit(boots.FormKey, new AddKeyword(new KeywordForm(b.FormKey))),
            new Edit(boots.FormKey, new AddKeyword(new KeywordForm(c.FormKey))),
        ], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(hood)).ShouldBe(
        [
            new Edit(hood.FormKey, new AddKeyword(new KeywordForm(c.FormKey))),
            new Edit(hood.FormKey, new SetName("Hooded")),
        ], ignoreOrder: true);
        layer.Problems.ShouldBeEmpty();
        layer.Info.Changes.ShouldNotContain(typeof(AddBipedSlot));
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
            new Edit(cuirass.FormKey, new AddBipedSlot(37)),
            new Edit(cuirass.FormKey, new AddBipedSlot(52)),
            new Edit(cuirass.FormKey, new RemoveBipedSlot(32)),
        ], ignoreOrder: true);
        layer.Expand(modlist.Context(cuirass)).ShouldBe(
        [
            new RuntimeEdit(new Edit(cuirass.FormKey, new AddBipedSlot(37)), new RuleSource(File, 1)),
            new RuntimeEdit(new Edit(cuirass.FormKey, new AddBipedSlot(52)), new RuleSource(File, 1)),
            new RuntimeEdit(new Edit(cuirass.FormKey, new RemoveBipedSlot(32)), new RuleSource(File, 2)),
        ]);
        layer.Info.Changes.ShouldContain(typeof(AddBipedSlot));
        layer.ExpandDeclared(modlist.Context(ring)).ShouldBeEmpty();
        layer.Problems.ShouldBeEmpty();
    }
}
