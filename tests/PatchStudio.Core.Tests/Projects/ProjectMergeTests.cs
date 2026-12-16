// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

public sealed class ProjectMergeTests
{
    private static readonly FormKey Made = new(ProjectRecords.Plugin, 0x800);
    private static readonly FormKey Here = new(ProjectRecords.Plugin, 0x800);
    private static readonly FormKey Cuirass = FormKey.Factory("000801:Base.esm");

    [Fact]
    public void ChosenLayersComeInUnderNewIdsInAFolderPerSectionTheirRecordsAtFreeIdsWithEveryReferenceFollowing()
    {
        var stored = new Keyword(Made, SkyrimRelease.SkyrimSE) { EditorID = "PS_Made" };
        RulesLayer[] layers =
        [
            new RulesLayer("1", "Makes", EspWriter.Id, [Rule.For(new Edit(Made, new SetName("Made"))), new Rule(new FormIs(Made), [new CarryField("EditorID")])],
                [new CreateRecord("Keyword", Made, "PS_Made")]) { Carried = [stored], Mask = [new MaskEntry(Made, new SetName("x"))] },
            new RulesLayer("2", "Uses", "kid", [Rule.For(new Edit(Cuirass, new AddKeyword(new KeywordForm(Made)))), Linking(Made)], []),
            new RulesLayer("3", "Left", EspWriter.Id, [Rule.For(new Edit(Cuirass, new SetName("Left")))], []),
        ];
        var source = new Project("Source", null, layers, [.. layers.Select(l => new LayerItem(l.Id))], "1")
        {
            Flags = new Dictionary<FormKey, FlagKind> { [Made] = FlagKind.Suspect },
        };
        var target = Project.Of([new CreateRecord("Keyword", Here, "PS_Here")], "Target");

        var merged = ProjectMerge.Merge(target, source, new HashSet<string> { "1", "2" }, GameRelease.SkyrimSE, annotations: true);

        var moved = new FormKey(ProjectRecords.Plugin, ProjectRecords.First(GameRelease.SkyrimSE, null));
        merged.Layers.Select(l => l.Id).ShouldBe(["1", "2", "3"]);
        var makes = merged.Layers.Single(l => l.Name == "Makes");
        makes.Created.ShouldHaveSingleItem().Record.ShouldBe(moved);
        makes.Rules.Select(r => r.Filter).ShouldAllBe(f => f == new FormIs(moved));
        makes.Rules[1].Changes.ShouldBe([new CarryField("EditorID")]);
        (makes.Mask.Single().Record, makes.Carried.Single().FormKey).ShouldBe((moved, moved));
        merged.Layers.Single(l => l.Name == "Uses").Rules.ShouldBe([Rule.For(new Edit(Cuirass, new AddKeyword(new KeywordForm(moved)))), Linking(moved)]);
        var folders = merged.Stack.OfType<FolderItem>().ToList();
        folders.Select(f => (f.Name, string.Join(',', f.Items.OfType<LayerItem>().Select(i => i.Layer)))).ShouldBe([("Source", makes.Id), ("Source", "3")]);
        merged.Flags.ShouldBe(new Dictionary<FormKey, FlagKind> { [moved] = FlagKind.Suspect });
        ProjectMerge.Merge(target, source, new HashSet<string> { "2" }, GameRelease.SkyrimSE).Flags.ShouldBeEmpty();
        ProjectMerge.Gaps(source, new HashSet<string> { "2", "3" }).ShouldBe([new MergeGap("Uses", 1)]);
        ProjectMerge.Gaps(source, new HashSet<string> { "1", "2" }).ShouldBeEmpty();
    }

    [Fact]
    public void ARunLayerBroughtInKeepsTheRecordsItWasAskedAboutUnderTheirIdsHereAndLinksInItsStoredRecordsCountAsGaps()
    {
        var stored = new Armor(Cuirass, SkyrimRelease.SkyrimSE) { EditorID = "Cuirass", Keywords = [new FormLink<IKeywordGetter>(Made)] };
        RulesLayer[] layers =
        [
            new RulesLayer("1", "Makes", EspWriter.Id, [], [new CreateRecord("Keyword", Made, "PS_Made")]),
            new RulesLayer("2", "Carries", EspWriter.Id, [new Rule(new FormIs(Cuirass), [new CarryField("Keywords")])], [])
            {
                Carried = [stored],
                Run = new LayerRun("making", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch)
                {
                    Inputs = RunInputs.None with { Asked = new Dictionary<FormKey, string> { [Made] = "made", [Cuirass] = "cuirass" } },
                },
            },
        ];
        var source = new Project("Source", null, layers, [.. layers.Select(l => new LayerItem(l.Id))], "1");

        var merged = ProjectMerge.Merge(Project.Of([new CreateRecord("Keyword", Here, "PS_Here")], "Target"), source, new HashSet<string> { "1", "2" }, GameRelease.SkyrimSE);

        var moved = new FormKey(ProjectRecords.Plugin, ProjectRecords.First(GameRelease.SkyrimSE, null));
        merged.Layers.Single(l => l.Name == "Carries").Run!.Inputs.Asked.ShouldBe(new Dictionary<FormKey, string> { [moved] = "made", [Cuirass] = "cuirass" }, ignoreOrder: true);
        ProjectMerge.Gaps(source, new HashSet<string> { "2" }).ShouldBe([new MergeGap("Carries", 1)]);
        ProjectMerge.Gaps(source, new HashSet<string> { "1", "2" }).ShouldBeEmpty();
    }

    [Fact]
    public void RecordsOnlyLayersLeftOutCreateNameNothingHereWhileTheChosenOnesTakeIdsNoSourceRecordHad()
    {
        static FormKey Local(uint id) => new(ProjectRecords.Plugin, id);
        var (left, chosen) = (Local(1), Local(2));
        RulesLayer[] layers =
        [
            new RulesLayer("1", "Left", EspWriter.Id, [], [new CreateRecord("Keyword", left, "PS_Left")]),
            new RulesLayer("2", "Makes", EspWriter.Id, [], [new CreateRecord("Keyword", chosen, "PS_Chosen")]),
            new RulesLayer("3", "Uses", EspWriter.Id, [Rule.For(new Edit(Cuirass, new AddKeyword(new KeywordForm(left)))), Rule.For(new Edit(Cuirass, new AddKeyword(new KeywordForm(chosen))))], [])
            {
                Run = new LayerRun("making", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch)
                {
                    Inputs = RunInputs.None with { Asked = new Dictionary<FormKey, string> { [left] = "left", [chosen] = "chosen" } },
                },
            },
        ];
        var source = new Project("Source", null, layers, [.. layers.Select(l => new LayerItem(l.Id))], "1");
        HashSet<string> picked = ["2", "3"];

        var empty = ProjectMerge.Merge(Project.New("Target", null), source, picked, GameRelease.SkyrimSE);
        var holding = ProjectMerge.Merge(Project.Of([new CreateRecord("Keyword", left, "PS_Here")], "Target"), source, picked, GameRelease.SkyrimSE);

        var made = empty.Layers.Single(l => l.Name == "Makes").Created.ShouldHaveSingleItem().Record;
        made.ID.ShouldBe(3u);
        var uses = empty.Layers.Single(l => l.Name == "Uses");
        uses.Rules.ShouldBe([Rule.For(new Edit(Cuirass, new AddKeyword(new KeywordForm(left)))), Rule.For(new Edit(Cuirass, new AddKeyword(new KeywordForm(made))))]);
        uses.Run!.Inputs.Asked.ShouldBe(new Dictionary<FormKey, string> { [made] = "chosen" });
        var named = holding.Layers.Single(l => l.Name == "Uses").Rules[0].Changes.Single().ShouldBeOfType<AddKeyword>().Keyword.ShouldBeOfType<KeywordForm>().FormKey;
        named.ShouldNotBe(left);
        holding.Layers.SelectMany(l => l.Created).Select(c => c.Record).ShouldNotContain(named);
    }

    // a rule naming the form in nested filters, a form list pair and a condition
    private static Rule Linking(FormKey form) => new(
        new AllOf([new HasKeyword(new KeywordForm(form)), new Negated(new LinksTo(RecordLink.Location, form))]),
        [new AddToFormList(Cuirass, new FormListEntry(form, form)), new AddCondition(new PatchStudio.Contract.RecordCondition("HasKeyword", form, "Equal", 1))]);
}
