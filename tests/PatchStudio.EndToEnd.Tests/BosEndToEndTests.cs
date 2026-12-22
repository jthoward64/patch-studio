// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

public sealed class BosEndToEndTests
{
    [Fact]
    public async Task AnInstalledSwapShowsAsAPlacedReferencesBaseInGame()
    {
        using var tree = new TempTree();
        var (session, chair, bench) = Session(tree);
        var reference = (await session.ReferencesOf([chair.FormKey])).ShouldHaveSingleItem();
        var context = session.Contexts(session.Records.PlacedKind(reference.Kind), [reference.Summary]).ShouldHaveSingleItem();

        session.Baseline(context).Select(e => e.Edit.Change).ShouldBe([new SetLink(RecordLink.BaseObject, bench.FormKey)]);
    }

    [Fact]
    public async Task ListsTheProjectsOwnRulesOnAReferenceThenTheInstalledLinesThatMatchItWithTheirFrameworkAndMod()
    {
        using var tree = new TempTree();
        var (session, chair, bench) = Session(tree);
        var reference = (await session.ReferencesOf([chair.FormKey])).ShouldHaveSingleItem();
        var context = session.Contexts(session.Records.PlacedKind(reference.Kind), [reference.Summary]).ShouldHaveSingleItem();

        session.Do([new AddRule(new Edit(reference.Reference, new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true)))]);

        session.Rules(context).ShouldBe(
        [
            new RecordRule(null, null, null, [new MatchedChange(new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true))]),
            new RecordRule("Base Object Swapper (BOS)", "Rules", new RuleSource("A_SWAP.ini", 2), [new MatchedChange(new SetLink(RecordLink.BaseObject, bench.FormKey))]),
        ], new RecordRuleComparer());
    }

    [Fact]
    public async Task ASwapTheGameRollsForIsListedAsPossibleButLeavesTheReferenceAndItsHealthAsTheyAre()
    {
        using var tree = new TempTree();
        var (session, chair, bench) = Session(tree, "[Forms]\nChair|Bench|NONE|chanceR(50)\n");
        var reference = (await session.ReferencesOf([chair.FormKey])).ShouldHaveSingleItem();
        var context = session.Contexts(session.Records.PlacedKind(reference.Kind), [reference.Summary]).ShouldHaveSingleItem();

        session.Baseline(context).ShouldBeEmpty();
        session.Rules(context).ShouldBe(
        [
            new RecordRule("Base Object Swapper (BOS)", "Rules", new RuleSource("A_SWAP.ini", 2), [new MatchedChange(new SetLink(RecordLink.BaseObject, bench.FormKey))], Decided: false, Roll: new RuleRoll(50, [])),
        ], new RecordRuleComparer());
        session.BaselineProblems.ShouldBeEmpty();
    }

    private static (ProjectSession Session, Furniture Chair, Furniture Bench) Session(TempTree tree, string swap = "[Forms]\nChair|Bench\n")
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var chair = master.Furniture.AddNew("Chair");
        var bench = master.Furniture.AddNew("Bench");
        var inn = new Cell(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        var placed = new PlacedObject(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { Base = new FormLinkNullable<IPlaceableObjectGetter>(chair.FormKey) };
        inn.Temporary.Add(placed);
        master.Cells.Records.Add(new CellBlock
        {
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [inn] }],
        });
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{mods}/Rules/A_SWAP.ini", swap);
        tree.File($"{mods}/Rules/SKSE/Plugins/po3_Tweaks.dll", "");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Rules\n+Base\n")), Project.Of([]), tree.Path("project"), BuiltPatchers.All);
        return (session, chair, bench);
    }

    [Fact]
    public async Task AProjectEditAFrameworkChangesAgainInGameIsOverriddenByItsLine()
    {
        using var tree = new TempTree();
        var (session, chair, bench) = Session(tree, "[Forms]\nChair|Bench|flagsC(0x00000800)\n");
        var reference = (await session.ReferencesOf([chair.FormKey])).ShouldHaveSingleItem();
        var context = session.Contexts(session.Records.PlacedKind(reference.Kind), [reference.Summary]).ShouldHaveSingleItem();

        session.Do([new AddRule(new Edit(reference.Reference, new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true)))]);

        var line = new RuleSource("A_SWAP.ini", 2);
        session.Rules(context).ShouldBe(
        [
            new RecordRule(null, null, null, [new MatchedChange(new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true), line)]),
            new RecordRule("Base Object Swapper (BOS)", "Rules", line,
                [new MatchedChange(new SetLink(RecordLink.BaseObject, bench.FormKey)), new MatchedChange(new SetRecordFlag(RecordFlagKind.InitiallyDisabled, false))]),
        ], new RecordRuleComparer());
    }

    // a rule's changes are a list, which records compare by reference
    private sealed class RecordRuleComparer : IEqualityComparer<RecordRule>
    {
        public bool Equals(RecordRule? x, RecordRule? y) =>
            x is not null && y is not null && (x.Framework, x.Mod, x.Source, x.Decided) == (y.Framework, y.Mod, y.Source, y.Decided) && x.Roll?.Percent == y.Roll?.Percent && x.Changes.SequenceEqual(y.Changes);

        public int GetHashCode(RecordRule obj) => obj.Changes.Count;
    }
}
