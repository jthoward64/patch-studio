// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Noggog;
using PatchStudio.Core.Records.Merges;
using Shouldly;
using static PatchStudio.Core.Tests.Records.Merges.MergeChain;

namespace PatchStudio.Core.Tests.Records.Merges;

public sealed class ListMergeTests
{
    private static IReadOnlyList<E> Merge(params MergeVersion<E>[] chain) => ListMerge.Of(chain, e => e.Form, e => e.Level).Entries;

    [Fact]
    public void AnUntaggedPluginAddsFormsNotListedButItsChangesToListedOnesAreLost()
    {
        var merged = Merge(
            Origin(new E(1), new E(2)),
            V("A.esp", ["Skyrim.esm"], [], new E(1, Count: 5), new E(2), new E(3)),
            V("B.esp", ["Skyrim.esm"], [], new E(1), new E(4)));

        merged.ShouldBe([new E(1), new E(2), new E(3), new E(4)]);
    }

    [Fact]
    public void ADelevPluginTakesOutWhatItsMastersListAndItDoesNotAndNoLaterPluginPutsItBack()
    {
        var merged = Merge(
            Origin(new E(1), new E(2)),
            V("Loot.esp", ["Skyrim.esm"], [ListMerge.Delev], new E(1)),
            V("Later.esp", ["Skyrim.esm"], [], new E(1), new E(2), new E(3)));

        merged.ShouldBe([new E(1), new E(3)]);
    }

    [Fact]
    public void AFormTakenOutIsPutDownToTheLastDelevPluginTakingItOut()
    {
        MergeVersion<E>[] chain =
        [
            Origin(new E(1), new E(2), new E(3)),
            V("First.esp", ["Skyrim.esm"], [ListMerge.Delev], new E(1), new E(3)),
            V("Second.esp", ["Skyrim.esm"], [ListMerge.Delev], new E(1), new E(2)),
            V("Winner.esp", ["Skyrim.esm"], [], new E(1), new E(2), new E(3)),
        ];

        ListMerge.Of(chain, e => e.Form, e => e.Level).RemovedBy.ShouldBe(
            new Dictionary<FormKey, ModKey> { [new E(2).Form] = ModKey.FromFileName("First.esp"), [new E(3).Form] = ModKey.FromFileName("Second.esp") }, ignoreOrder: true);
    }

    [Fact]
    public void ADelevPluginLeavesFormsItsMastersDoNotList()
    {
        var merged = Merge(
            Origin(new E(1)),
            V("Other.esp", ["Skyrim.esm"], [], new E(1), new E(2)),
            V("Loot.esp", ["Skyrim.esm"], [ListMerge.Delev], new E(1)));

        merged.ShouldBe([new E(1), new E(2)]);
    }

    [Fact]
    public void ARelevPluginsEntriesReplaceThoseOfTheSameForms()
    {
        var merged = Merge(
            Origin(new E(1, Level: 1), new E(2)),
            V("Levels.esp", ["Skyrim.esm"], [ListMerge.Relev], new E(1, Level: 10, Count: 3)));

        merged.ShouldBe([new E(2), new E(1, Level: 10, Count: 3)]);
    }

    [Fact]
    public void AddedEntriesAreSortedByLevelKeepingTheirOrderWithinOne()
    {
        var merged = Merge(
            Origin(new E(1, Level: 5), new E(2, Level: 20)),
            V("A.esp", ["Skyrim.esm"], [], new E(3, Level: 10), new E(4, Level: 5)));

        merged.Select(e => e.Id).ShouldBe([1u, 4u, 3u, 2u]);
    }

    [Fact]
    public void FieldsAreTakenFromEachPluginThatSetsThemWithAllTheirFlagsUntilARelevPluginReplacesThemWhole()
    {
        var global = new FormKey(E.Base, 0x99);
        ListFields Of(MergeVersion<E> v) => v.Plugin.FileName.String switch
        {
            "Skyrim.esm" => new(new Percent(0.10), null, null, 1),
            "A.esp" => new(new Percent(0.25), null, global, 2),
            _ => new(Percent.Zero, null, null, 4),
        };
        MergeVersion<E>[] untagged = [Origin(), V("A.esp", ["Skyrim.esm"], []), V("B.esp", ["Skyrim.esm"], [])];
        MergeVersion<E>[] relev = [Origin(), V("A.esp", ["Skyrim.esm"], []), V("B.esp", ["Skyrim.esm"], [ListMerge.Relev])];

        ListMerge.Fields(untagged, Of).ShouldBe(new ListFields(Percent.Zero, null, global, 7));
        ListMerge.Fields(relev, Of).ShouldBe(new ListFields(Percent.Zero, null, null, 4));
    }
}
