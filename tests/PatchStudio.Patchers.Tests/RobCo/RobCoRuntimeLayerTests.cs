// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.RobCo;

public sealed class RobCoRuntimeLayerTests
{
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
            new AddKeyword(vest.FormKey, new KeywordForm(a.FormKey)),
            new AddKeyword(vest.FormKey, new KeywordForm(b.FormKey)),
            new AddKeyword(vest.FormKey, new KeywordForm(c.FormKey)),
            new SetField(vest.FormKey, RecordField.Weight, 9),
        ], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(coat)).ShouldBe(
        [
            new AddKeyword(coat.FormKey, new KeywordForm(c.FormKey)),
            new SetName(coat.FormKey, "Long: Coat"),
            new SetField(coat.FormKey, RecordField.Weight, 7),
        ], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(junk)).ShouldBeEmpty();
        layer.Problems.Count.ShouldBe(3);
        layer.Problems.ShouldContain(p => p.StartsWith("filter keys RobCo Patcher does not read for armor", StringComparison.Ordinal));
        layer.Problems.ShouldContain(p => p.Contains("filterByBipedSlots", StringComparison.Ordinal));
        layer.Problems.ShouldContain(p => p.Contains("weightMult", StringComparison.Ordinal));
    }
}
