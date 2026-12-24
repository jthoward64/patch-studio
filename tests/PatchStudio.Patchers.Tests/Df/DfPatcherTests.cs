// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging.Abstractions;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Df;

public sealed class DfPatcherTests
{
    private const string Dll = "SKSE/Plugins/DescriptionFramework.dll";

    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void AfterLinesChangeARecordExpandsAsBeforeUnlessItsOwnLineOrOneOfItsKeywordsChanged()
    {
        var sharp = _master.Keywords.AddNew("PS_Sharp");
        var plate = _master.Armors.AddNew("Plate");
        var sword = _master.Weapons.AddNew("Sword");
        sword.Keywords = [sharp.ToLink()];
        var coin = _master.MiscItems.AddNew("Coin");
        var rock = _master.MiscItems.AddNew("Rock");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Dll] = [];
        string Id(Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter record) => $"0x{record.FormKey.ID:X}~Skyrim.esm";
        modlist.Files["A_DESC.ini"] = $"{Id(plate)}|Plain\n{Id(coin)}|Gold\nPS_Sharp|Cuts\n";
        var before = BuiltPatchers.Open("df", modlist).RuntimeLayers.ShouldHaveSingleItem();
        modlist.Files["A_DESC.ini"] = $"{Id(plate)}|Polished\n{Id(coin)}|Gold\nPS_Sharp|Slices\n{Id(rock)}|Grey\n";
        var after = BuiltPatchers.Open("df", modlist).RuntimeLayers.ShouldHaveSingleItem();

        bool Alike(Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter record)
        {
            var context = modlist.Context(record);
            var alike = after.ExpandsAsBefore(before, context, before.Outcome(context));
            if (alike)
            {
                after.Expand(context).ShouldBe(before.Expand(context));
            }
            return alike;
        }

        (Alike(plate), Alike(sword), Alike(coin), Alike(rock)).ShouldBe((false, false, true, false));
    }

    [Fact]
    public void GivesRecordsTheDescriptionsTheFilesGiveThemOrTheirKeywordsAsDescriptionFrameworkReadsThem()
    {
        var sharp = _master.Keywords.AddNew("PS_Sharp");
        var blunt = _master.Keywords.AddNew("PS_Blunt");
        var plate = _master.Armors.AddNew("Plate");
        var coin = _master.MiscItems.AddNew("Coin");
        var sword = _master.Weapons.AddNew("Sword");
        sword.Keywords = [sharp.ToLink()];
        var mace = _master.Weapons.AddNew("Mace");
        mace.Keywords = [sharp.ToLink(), blunt.ToLink()];
        var rock = _master.MiscItems.AddNew("Rock");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Dll] = [];
        string Id(MiscItem item) => $"0x{item.FormKey.ID:X}~Skyrim.esm";
        modlist.Files["b_DESC.ini"] = $"0x{plate.FormKey.ID:x}~skyrim.esm|Later|5\n{Id(coin)}|Gold|1";
        modlist.Files["A_DESC.ini"] = $"""
             ; comment
            0x{plate.FormKey.ID:X}~Skyrim.esm|First|5
            {Id(coin)}|Copper|abc
            {Id(rock)}|
            Nothing|Here
            PS_Sharp|Cuts
            PS_Blunt|Crushes
            """;
        modlist.Files["Sub/C_DESC.ini"] = $"{Id(rock)}|Deep";
        modlist.Files["D_desc.ini"] = $"{Id(rock)}|Lower";
        modlist.Files["E_DESC.ini"] = $"{Id(rock)}|Packed";
        modlist.Archived.Add("E_DESC.ini");
        var layer = BuiltPatchers.Open("df", modlist).RuntimeLayers.ShouldHaveSingleItem();

        IEnumerable<Change> Described(IRecordContext record) => layer.ExpandDeclared(record).Select(e => e.Change);
        Described(modlist.Context(plate)).ShouldBe([new SetDescription("First")]);
        layer.Expand(modlist.Context(plate)).ShouldHaveSingleItem().Source.ShouldBe(new RuleSource("A_DESC.ini", 2));
        Described(modlist.Context(coin)).ShouldBe([new SetDescription("Gold")]);
        Described(modlist.Context(sword)).ShouldBe([new SetDescription("Cuts")]);
        Described(modlist.Context(mace)).ShouldBeEmpty();
        layer.Matches(modlist.Context(mace)).Count().ShouldBe(2);
        layer.Matches(modlist.Context(mace)).ShouldAllBe(m => !m.Decided);
        Described(modlist.Context(rock)).ShouldBeEmpty();
        layer.Rules.Count.ShouldBe(5);
        layer.Info.Stage.ShouldBe(new RuntimeStage(ExtenderMessage.SkseItemShown, "DescriptionFramework.dll"));
    }

    [Fact]
    public void ACrlfFilesLinesGiveTheirTextWithoutTheCarriageReturnAsDescriptionFrameworkReadsThemOnWindows()
    {
        var gem = _master.MiscItems.AddNew("Gem");
        var cup = _master.MiscItems.AddNew("Cup");
        var rock = _master.MiscItems.AddNew("Rock");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Dll] = [];
        static string Id(MiscItem item) => $"0x{item.FormKey.ID:X}~Skyrim.esm";
        modlist.Files["A_DESC.ini"] = $"{Id(gem)}|Gold\r\n{Id(cup)}|Silver|3\r\n{Id(rock)}|\r\n";
        var layer = BuiltPatchers.Open("df", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(gem)).Select(e => e.Change).ShouldBe([new SetDescription("Gold")]);
        layer.ExpandDeclared(modlist.Context(cup)).Select(e => e.Change).ShouldBe([new SetDescription("Silver")]);
        layer.ExpandDeclared(modlist.Context(rock)).ShouldBeEmpty();
    }

    [Fact]
    public void ADescriptionOverOneAtTheHighestPriorityCannotBeWritten()
    {
        var plate = _master.Armors.AddNew("Plate");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Dll] = [];
        modlist.Files["A_DESC.ini"] = $"0x{plate.FormKey.ID:X}~Skyrim.esm|Installed|2147483647";
        var writer = BuiltPatchers.Open("df", modlist).Writers.ShouldHaveSingleItem();

        writer.CanExpress(new Edit(plate.FormKey, new SetDescription("Mine")), modlist.Context(plate)).ShouldBeFalse();
    }

    [Fact]
    public void WritesDescriptionsAboveThePriorityOfTheLineStandingForTheirFormAndTheLayerReadsThemBack()
    {
        var plate = _master.Armors.AddNew("Plate");
        var coin = _master.MiscItems.AddNew("Coin");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Dll] = [];
        modlist.Files["A_DESC.ini"] = $"0x{plate.FormKey.ID:X}~Skyrim.esm|Installed|7";
        var writer = BuiltPatchers.Open("df", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits = [new Edit(plate.FormKey, new SetDescription("Mine")), new Edit(coin.FormKey, new SetDescription("Shiny"))];
        var records = new IRecordContext[] { modlist.Context(plate), modlist.Context(coin) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();

        writer.CanExpress(new Edit(coin.FormKey, new SetDescription("a|b")), records[coin.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(coin.FormKey, new SetDescription("")), records[coin.FormKey]).ShouldBeFalse();
        writer.CanExpress(edits[1], records[coin.FormKey]).ShouldBeTrue();
        var result = writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Out"));

        result.Files.ShouldBe(["Out_DESC.ini"]);
        output.Lines("Out_DESC.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            $"0x{plate.FormKey.ID:X}~Skyrim.esm|Mine|8",
            $"0x{coin.FormKey.ID:X}~Skyrim.esm|Shiny",
        ]);
        modlist.Files["Out_DESC.ini"] = File.ReadAllText(Path.Combine(output.Root, "Out_DESC.ini"));
        var layer = BuiltPatchers.Open("df", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.ExpandDeclared(modlist.Context(plate)).ShouldBe([edits[0]]);
        layer.ExpandDeclared(modlist.Context(coin)).ShouldBe([edits[1]]);
    }

    [Fact]
    public void DoesNotOpenWithoutItsDll() =>
        BuiltPatchers.Get("df").Open(new TestModlist(GameRelease.SkyrimSE, _master), NullLogger.Instance).Session.ShouldBeNull();

    [Fact]
    public void AKeywordTheItemMayCarryMakesItsDescriptionPossibleButNotOverTheItemsOwn()
    {
        var sharp = _master.Keywords.AddNew("PS_Sharp");
        var sword = _master.Weapons.AddNew("Sword");
        var plate = _master.Armors.AddNew("Plate");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Dll] = [];
        modlist.Files["A_DESC.ini"] = $"PS_Sharp|Cuts\n0x{plate.FormKey.ID:X}~Skyrim.esm|Plain\n";
        var layer = BuiltPatchers.Open("df", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.Lines(modlist.MayCarry(sword, sharp.FormKey)).ShouldBe([(1, 100)]);
        layer.Expand(modlist.MayCarry(sword, sharp.FormKey)).ShouldBeEmpty();
        layer.Lines(modlist.MayCarry(plate, sharp.FormKey)).ShouldBe([(2, null)]);
    }
}
