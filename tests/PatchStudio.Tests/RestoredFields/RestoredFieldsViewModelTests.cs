// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records.Regressions;
using PatchStudio.ViewModels.RestoredFields;
using Shouldly;

namespace PatchStudio.Tests.RestoredFields;

public sealed class RestoredFieldsViewModelTests
{
    private static readonly ModKey Patch = ModKey.FromFileName("Patch.esp");
    private static readonly ModKey Lighting = ModKey.FromFileName("Lighting.esp");
    private static readonly FormKey Hall = FormKey.Factory("000801:Skyrim.esm");
    private static readonly FormKey Field = FormKey.Factory("000802:Skyrim.esm");
    private static readonly FormKey Tune = FormKey.Factory("000901:Skyrim.esm");

    private static readonly RestoreCandidate[] Candidates =
    [
        new(new(Hall, "Music"), "Cell", "Hall", Patch, Lighting, true, RecordLink.Music, null, Tune),
        new(new(Hall, "PublicArea"), "Cell", "Hall", Patch, Lighting, false, RecordFlagKind.PublicArea, false, true),
        new(new(Field, "Regions"), "Cell", null, Patch, Lighting, false, RecordList.Regions, new List<object?> { Tune }, new List<object?> { Tune, Field }),
    ];

    [Fact]
    public void FieldsStartGivenBackByTheirTagGroupedByWinnerAndRecordWithTheirValuesInWords()
    {
        var picker = new RestoredFieldsViewModel(Candidates, FieldPicks.Default);

        var winner = picker.Winners.ShouldHaveSingleItem();
        (winner.Label, winner.IsOn).ShouldBe(("Patch.esp", null));
        var hall = (GroupPickNode)winner.Children[1];
        hall.Label.ShouldBe("Hall (000801:Skyrim.esm)");
        winner.Children[0].Label.ShouldBe("000802:Skyrim.esm");
        hall.Children.Cast<FieldPickNode>().Select(f => (f.Label, f.IsOn, f.Glyph, f.Now, f.Restored)).ShouldBe(
        [
            ("Music", true, "⚠", "Now: none", "Lighting.esp gave: 000901:Skyrim.esm"),
            ("Public area", false, "ℹ", "Now: off", "Lighting.esp gave: on"),
        ]);
        ((FieldPickNode)((GroupPickNode)winner.Children[0]).Children.Single()).Restored.ShouldBe("Lighting.esp gave: 000901:Skyrim.esm, 000802:Skyrim.esm");
        (picker.Summary, picker.Picks).ShouldBe(("3 fields in 2 records, 1 given back", FieldPicks.Default));
    }

    [Fact]
    public void TickingAGroupTicksItsFieldsAndThePicksKeepOnlyWhatDiffersFromTheDefault()
    {
        var picker = new RestoredFieldsViewModel(Candidates, FieldPicks.Default.With(new(Hall, "Music"), tagged: true, picked: false));
        var winner = picker.Winners.Single();
        var hall = (GroupPickNode)winner.Children[1];
        hall.IsOn.ShouldBe(false);

        hall.IsOn = true;

        (hall.IsOn, winner.IsOn, picker.Summary).ShouldBe((true, null, "3 fields in 2 records, 2 given back"));
        (picker.Picks.On.Single(), picker.Picks.Off.Count).ShouldBe((new FieldPick(Hall, "PublicArea"), 0));
        winner.IsOn = false;
        (picker.Picks.On.Count, picker.Picks.Off.Single(), picker.Summary).ShouldBe((0, new FieldPick(Hall, "Music"), "3 fields in 2 records, 0 given back"));
    }

    [Fact]
    public void SearchListsOnlyMatchingPluginsRecordsAndFields()
    {
        var picker = new RestoredFieldsViewModel(Candidates, FieldPicks.Default) { Search = "public" };
        var winner = picker.Winners.Single();
        var (field, hall) = ((GroupPickNode)winner.Children[0], (GroupPickNode)winner.Children[1]);

        (winner.IsShown, hall.IsShown, field.IsShown, hall.Children[0].IsShown, hall.Children[1].IsShown).ShouldBe((true, true, false, false, true));
        picker.Search = "hall";
        (field.IsShown, hall.Children.All(c => c.IsShown)).ShouldBe((false, true));
        picker.Search = "";
        winner.Children.All(c => c.IsShown).ShouldBeTrue();
        new RestoredFieldsViewModel([], FieldPicks.Default).IsEmpty.ShouldBeTrue();
    }
}
