// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.RobCo;

public sealed class RobCoRuntimeLayerTests
{
    [Fact]
    public void ChangesBipedSlotsByTheirBitAddingBeforeRemovingLineByLine()
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var vest = master.Armors.AddNew("Vest");
        vest.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([33]) };
        var modlist = new TestModlist(GameRelease.Fallout4, master);
        modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableArmorPatching=1\n";
        modlist.Files["F4SE/Plugins/RobCo_Patcher/armor/a.ini"] = $"""
            filterByArmors=Fallout4.esm|{vest.FormKey.ID:X}:bipedSlotsToAdd=11, 15x,abc,32,-1
            filterByArmors=Fallout4.esm|{vest.FormKey.ID:X}:bipedSlotsToAdd=1:bipedSlotsToRemove=1,3
            """;

        var layer = BuiltPatchers.Open("robco", modlist).RuntimeLayers.ShouldHaveSingleItem();

        const string File = "F4SE/Plugins/RobCo_Patcher/armor/a.ini";
        layer.ExpandDeclared(modlist.Context(vest)).ShouldBe(
        [
            new Edit(vest.FormKey, new AddBipedSlot(41)),
            new Edit(vest.FormKey, new AddBipedSlot(45)),
            new Edit(vest.FormKey, new RemoveBipedSlot(33)),
        ], ignoreOrder: true);
        layer.Expand(modlist.Context(vest)).ShouldBe(
        [
            new RuntimeEdit(new Edit(vest.FormKey, new AddBipedSlot(41)), new RuleSource(File, 1)),
            new RuntimeEdit(new Edit(vest.FormKey, new AddBipedSlot(45)), new RuleSource(File, 1)),
            new RuntimeEdit(new Edit(vest.FormKey, new RemoveBipedSlot(33)), new RuleSource(File, 2)),
        ]);
        layer.Info.Changes.ShouldContain(typeof(AddBipedSlot));
        layer.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void AppliesTheItemLinesInOrderAsRobCoDoes()
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var a = master.Keywords.AddNew("A");
        var b = master.Keywords.AddNew("B");
        var c = master.Keywords.AddNew("C");
        var vest = master.Armors.AddNew("Vest");
        var coat = master.Armors.AddNew("Coat");
        coat.Name = "Coat";
        var junk = master.MiscItems.AddNew("Junk");
        var modlist = new TestModlist(GameRelease.Fallout4, master);
        static string Pipe(IFallout4MajorRecordGetter r) => $"Fallout4.esm|{r.FormKey.ID:X}";
        const string Root = "F4SE/Plugins/RobCo_Patcher";
        modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableArmorPatching=1\niEnableMiscPatching=0\n";
        modlist.Files[$"{Root}/armor/a.ini"] = $"""
            filterByArmors={Pipe(vest)}:keywordsToAdd={Pipe(a)}
            filterByKeywords={Pipe(a)}:keywordsToAdd={Pipe(b)}
            ;filterByArmors={Pipe(coat)}:weight=7
            // filterByArmors={Pipe(vest)}:weight=1
            filterByArmors={Pipe(coat)}:fullName=~Long: Coat~
            filterByBipedSlots=33:keywordsToAdd={Pipe(a)}
            filterByArmors={Pipe(vest)}:weightMult=2
            filterByWeapons={Pipe(vest)}:keywordsToAdd={Pipe(c)}
            """;
        modlist.Files[$"{Root}/armor/0/z.ini"] = $"filterByArmors={Pipe(vest)}:weight=9";
        modlist.Files[$"{Root}/armor/Missing.esp.ini"] = $"filterByArmors={Pipe(coat)}:keywordsToAdd={Pipe(b)}";
        modlist.Files[$"{Root}/misc/m.ini"] = $"filterByMiscs={Pipe(junk)}:weight=3";

        var layer = BuiltPatchers.Open("robco", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(vest)).ShouldBe(
        [
            new Edit(vest.FormKey, new AddKeyword(new KeywordForm(a.FormKey))),
            new Edit(vest.FormKey, new AddKeyword(new KeywordForm(b.FormKey))),
            new Edit(vest.FormKey, new AddKeyword(new KeywordForm(c.FormKey))),
            new Edit(vest.FormKey, new SetField(RecordField.Weight, 9)),
        ], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(coat)).ShouldBe(
        [
            new Edit(coat.FormKey, new AddKeyword(new KeywordForm(c.FormKey))),
            new Edit(coat.FormKey, new SetName("Long: Coat")),
            new Edit(coat.FormKey, new SetField(RecordField.Weight, 7)),
        ], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(junk)).ShouldBeEmpty();
        layer.Problems.Count.ShouldBe(3);
        layer.Info.Changes.ShouldNotContain(typeof(AddBipedSlot));
        layer.Problems.ShouldContain(p => p.StartsWith("filter keys RobCo Patcher does not read for armor", StringComparison.Ordinal));
        layer.Problems.ShouldContain(p => p.Contains("filterByBipedSlots", StringComparison.Ordinal));
        layer.Problems.ShouldContain(p => p.Contains("weightMult", StringComparison.Ordinal));
    }
}
