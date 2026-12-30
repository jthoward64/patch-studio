// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records.Merges;
using Shouldly;
using static PatchStudio.Core.Tests.Records.Merges.MergeChain;

namespace PatchStudio.Core.Tests.Records.Merges;

public sealed class InventoryMergeTests
{
    private static IReadOnlyList<E> Merge(params MergeVersion<E>[] chain) => InventoryMerge.Of(chain, e => e.Form).Entries;

    [Fact]
    public void WhatAnyPluginAddsComesBackOnTheWinner()
    {
        var merged = Merge(
            Origin(new E(1)),
            V("Adds.esp", ["Skyrim.esm"], [], new E(1), new E(2)),
            V("Winner.esp", ["Skyrim.esm"], [], new E(1), new E(3)));

        merged.ShouldBe([new E(1), new E(3), new E(2)]);
    }

    [Fact]
    public void AnAdditionTheWinnerKeepsIsNotDoubled()
    {
        var merged = Merge(
            Origin(new E(1)),
            V("Adds.esp", ["Skyrim.esm"], [], new E(1), new E(2)),
            V("Winner.esp", ["Skyrim.esm", "Adds.esp"], [], new E(1), new E(2)));

        merged.ShouldBe([new E(1), new E(2)]);
    }

    [Fact]
    public void ARemovalOrChangeCountsOnlyFromAPluginTaggedForIt()
    {
        static MergeVersion<E>[] Chain(params string[] tags) =>
        [
            Origin(new E(1), new E(2)),
            V("Edits.esp", ["Skyrim.esm"], tags, new E(2, Count: 9)),
            V("Winner.esp", ["Skyrim.esm"], [], new E(1), new E(2), new E(3)),
        ];

        Merge(Chain()).ShouldBe([new E(1), new E(2), new E(3)]);
        Merge(Chain(InventoryMerge.Remove)).ShouldBe([new E(2), new E(3)]);
        Merge(Chain(InventoryMerge.Change)).ShouldBe([new E(1), new E(2, Count: 9), new E(3)]);
        InventoryMerge.Of(Chain(InventoryMerge.Remove), e => e.Form).RemovedBy.ShouldBe(new Dictionary<FormKey, ModKey> { [new E(1).Form] = ModKey.FromFileName("Edits.esp") }, ignoreOrder: true);
    }

    [Fact]
    public void APluginAddingAFormTwiceGetsBothBack()
    {
        var merged = Merge(
            Origin(),
            V("Twice.esp", ["Skyrim.esm"], [], new E(5), new E(5)),
            V("Winner.esp", ["Skyrim.esm"], []));

        merged.ShouldBe([new E(5), new E(5)]);
    }

    [Fact]
    public void APluginsChangesAreReadAgainstItsMastersAsTheirOwnChangesLeaveThem()
    {
        var merged = Merge(
            Origin(new E(1)),
            V("Base.esp", ["Skyrim.esm"], [], new E(1), new E(2)),
            V("Patch.esp", ["Skyrim.esm", "Base.esp"], [], new E(1), new E(2), new E(3)),
            V("Winner.esp", ["Skyrim.esm"], []));

        merged.ShouldBe([new E(2), new E(3)]);
    }
}
