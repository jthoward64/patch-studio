// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests;

/// <summary>A plugin whose name holds a character a rule line is split on cannot be named in one, as the record changed or in the change.</summary>
public sealed class RuleSeparatorTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    [Theory]
    [InlineData("A, B.esp", false)]
    [InlineData("A+B.esp", false)]
    [InlineData("A~B.esp", false)]
    [InlineData("A - B.esp", true)]
    public void SpidNamesOnlyPluginsItsLinesKeepWhole(string plugin, bool written)
    {
        var odd = new SkyrimMod(ModKey.FromFileName(plugin), SkyrimRelease.SkyrimSE);
        var (guard, hermit) = (_master.Npcs.AddNew("Guard"), odd.Npcs.AddNew("Hermit"));
        var (sword, axe) = (_master.Weapons.AddNew("Sword"), odd.Weapons.AddNew("Axe"));
        var (guild, band) = (_master.Factions.AddNew("Guild"), odd.Factions.AddNew("Band"));
        var (tag, spaced) = (odd.Keywords.AddNew("Tag"), odd.Keywords.AddNew("Two Words"));

        Expressed("spid", odd,
        [
            (hermit, new DistributeItem(sword.FormKey)),
            (guard, new DistributeItem(axe.FormKey)),
            (guard, new AddEntry(RecordList.Factions, band.FormKey, 1)),
            (guard, new AddKeyword(new KeywordForm(spaced.FormKey))),
        ]).ShouldAllBe(e => e == written);
        Expressed("spid", odd, [(guard, new AddEntry(RecordList.Factions, guild.FormKey, 1)), (guard, new AddKeyword(new KeywordForm(tag.FormKey)))]).ShouldAllBe(e => e);
    }

    [Theory]
    [InlineData("A, B.esp", false)]
    [InlineData("A+B.esp", false)]
    [InlineData("A - B.esp", true)]
    public void KidNamesOnlyPluginsItsLinesKeepWhole(string plugin, bool written)
    {
        var odd = new SkyrimMod(ModKey.FromFileName(plugin), SkyrimRelease.SkyrimSE);
        var (sword, axe) = (_master.Weapons.AddNew("Sword"), odd.Weapons.AddNew("Axe"));
        var (tag, spaced) = (odd.Keywords.AddNew("Tag"), odd.Keywords.AddNew("Two Words"));

        Expressed("kid", odd, [(axe, new AddKeyword(new KeywordForm(tag.FormKey))), (sword, new AddKeyword(new KeywordForm(spaced.FormKey)))]).ShouldAllBe(e => e == written);
        Expressed("kid", odd, [(sword, new AddKeyword(new KeywordForm(tag.FormKey)))]).ShouldAllBe(e => e);
    }

    [Theory]
    [InlineData("A, B.esp", false)]
    [InlineData("A+B.esp", true)]
    public void FormListManipulatorNamesOnlyPluginsItsLinesKeepWhole(string plugin, bool written)
    {
        var odd = new SkyrimMod(ModKey.FromFileName(plugin), SkyrimRelease.SkyrimSE);
        var (list, oddList) = (_master.FormLists.AddNew("List"), odd.FormLists.AddNew("OddList"));
        var (sword, axe) = (_master.Weapons.AddNew("Sword"), odd.Weapons.AddNew("Axe"));

        Expressed("flm", odd, [(oddList, new AddToFormList(sword.FormKey)), (list, new AddToFormList(axe.FormKey))]).ShouldAllBe(e => e == written);
    }

    [Theory]
    [InlineData("A, B.esp", false)]
    [InlineData("A+B.esp", true)]
    public void SkyPatcherNamesOnlyPluginsItsLinesKeepWhole(string plugin, bool written)
    {
        var odd = new SkyrimMod(ModKey.FromFileName(plugin), SkyrimRelease.SkyrimSE);
        var (sword, axe) = (_master.Weapons.AddNew("Sword"), odd.Weapons.AddNew("Axe"));
        var (list, tag) = (_master.LeveledItems.AddNew("List"), odd.Keywords.AddNew("Tag"));

        Expressed("skypatcher", odd,
        [
            (axe, new SetField(RecordField.Weight, 2)),
            (sword, new AddKeyword(new KeywordForm(tag.FormKey))),
            (list, new DistributeItem(axe.FormKey)),
        ]).ShouldAllBe(e => e == written);
    }

    private List<bool> Expressed(string patcher, SkyrimMod odd, (SkyrimMajorRecord Record, Change Change)[] edits)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, odd);
        var writer = BuiltPatchers.Open(patcher, modlist).Writers.ShouldHaveSingleItem();
        return [.. edits.Select(e => writer.CanExpress(new Edit(e.Record.FormKey, e.Change), modlist.Context(e.Record)))];
    }
}
