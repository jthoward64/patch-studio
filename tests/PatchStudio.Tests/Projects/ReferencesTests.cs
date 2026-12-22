// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class ReferencesTests
{
    // the first two are placed
    private static readonly string[] Furnishings = ["Chair", "Stool", "Red", "Green", "Blue", "Bench"];

    [Fact]
    public Task ListsTheCurrentTabsBaseObjectsReferencesAndDisablesSwapsAndOpensThem() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var mod = game.Mod("Hamlet");
        var chair = mod.Furniture.AddNew("Chair");
        chair.Name = "Chair";
        var bench = mod.Furniture.AddNew("Bench");
        var inn = new Cell(mod) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        var seats = Enumerable.Range(0, 2).Select(_ => new PlacedObject(mod) { Base = new FormLinkNullable<IPlaceableObjectGetter>(chair.FormKey) }).ToArray();
        inn.Temporary.AddRange(seats);
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [inn] }] });
        mod.Armors.AddNew("Filler");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        using var handler = project.References!.AskBase.RegisterHandler(context =>
        {
            context.Input.Picked = context.Input.Choices.Single(c => c.Form == bench.FormKey);
            context.SetOutput(true);
        });
        project.Records!.Kind = project.Records.Kinds.Single(k => k.Name == "Furniture");
        await Ui.Until(() => project.Records.Rows.Any(r => r.Record.FormKey == chair.FormKey), "the furniture to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records.Rows.Single(r => r.Record.FormKey == chair.FormKey));
        var references = project.References;
        references.IsShown = true;
        await Ui.Until(() => references.Rows.Count == 2, "the chair's two placed references").ConfigureAwait(true);

        references.Rows.Select(r => $"{r.Base} {r.Cell} {r.Plugin}").ShouldBe(["Chair Inn Hamlet.esp", "Chair Inn Hamlet.esp"]);
        references.SelectedRows = references.Rows;
        await references.Disable.Execute().ToTask().ConfigureAwait(true);
        await references.Swap.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Replay.Edits.Count == 4, "both disabled and swapped").ConfigureAwait(true);

        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldBe(
        [
            .. seats.Select(s => new Edit(s.FormKey, new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true))),
            .. seats.Select(s => new Edit(s.FormKey, new SetLink(RecordLink.BaseObject, bench.FormKey))),
        ], ignoreOrder: true);
        await references.Open.Execute().ToTask().ConfigureAwait(true);
        var kept = project.Kept.ShouldHaveSingleItem();
        project.CurrentTraits = kept;
        await Ui.Until(() => references.Rows.Count == 0 && references.Status == Strings.ReferencesNone, "no references for a tab of references").ConfigureAwait(true);
        var record = kept.Traits.Record;
        await Ui.Until(() => record.Flags.Single(f => f.Flag == RecordFlagKind.InitiallyDisabled) is { Applies: true, IsChecked: true }, "both shown as starting disabled").ConfigureAwait(true);
        record.Links.Single(l => l.Link == RecordLink.BaseObject).Selected!.Form.ShouldBe(bench.FormKey);
    });

    [Fact]
    public Task ReferencesTheGameRollsABaseForSayHowManyTheyMayHaveAndListEachWithItsLinesChance() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var mod = game.Mod("Hamlet");
        var furniture = Furnishings.ToDictionary(n => n, n => mod.Furniture.AddNew(n));
        var inn = new Cell(mod) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        inn.Temporary.AddRange(Furnishings.Take(2).Select(n => new PlacedObject(mod) { Base = new FormLinkNullable<IPlaceableObjectGetter>(furniture[n].FormKey) }));
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [inn] }] });
        game.Files("Swaps", "Hamlet_SWAP.ini", "[Forms]\nStool|Bench\nChair|Green,Blue|NONE|chanceR(40)\nChair|Red|NONE|chanceR(50)\n");
        game.Files("Swaps", "SKSE/Plugins/po3_Tweaks.dll", "");
        using var project = ProjectSetup.Open(game.Write(), kind: "Furniture", patchers: [BuiltPatchers.Get("bos")]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 6, "the furniture to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records!.Rows.Where(r => r.Record.EditorId is "Chair" or "Stool")]);
        var references = project.References!;
        references.IsShown = true;
        await Ui.Until(() => references.Rows.Count == 2, "both references").ConfigureAwait(true);

        var chair = references.Rows.Single(r => r.Base == "Chair");
        chair.RuntimeBase.ShouldBe("4 possible");
        chair.PossibleBases!.Split('\n').ShouldBe(
        [
            "Red (50% chance)",
            "Green (one of 2, 40% chance, if no earlier line applies)",
            "Blue (one of 2, 40% chance, if no earlier line applies)",
            "Unchanged",
        ], ignoreOrder: true);
        var stool = references.Rows.Single(r => r.Base == "Stool");
        (stool.RuntimeBase, stool.PossibleBases).ShouldBe(("Bench", null));
    });
}
