// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class ReplaceLinksTests
{
    [Fact]
    public Task ReplacesAFormTheRowsLinkToWithOneOfATypeTheirLinksTake() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var mod = game.Mod("Smithy");
        var iron = mod.Keywords.AddNew("ArmorMaterialIron");
        var steel = mod.Keywords.AddNew("ArmorMaterialSteel");
        var cuirass = mod.Armors.AddNew("IronCuirass");
        var boots = mod.Armors.AddNew("IronBoots");
        mod.Armors.AddNew("Robe");
        foreach (var armor in new[] { cuirass, boots })
        {
            armor.Keywords = [iron.ToLink()];
        }
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        var asked = new List<IReadOnlyList<FormKey?>>();
        using var handler = project.Links.AskForm.RegisterHandler(context =>
        {
            asked.Add([.. context.Input.Choices.Select(c => c.Form)]);
            context.Input.Picked = context.Input.Choices.Single(c => c.Form == (asked.Count == 1 ? iron.FormKey : steel.FormKey));
            context.SetOutput(true);
        });
        var rows = project.Records!.Rows.Where(r => r.Record.FormKey != project.Records.Rows.Single(x => x.Record.EditorId == "Robe").Record.FormKey).ToArray();
        ProjectSetup.Select(project, rows);

        await project.ReplaceLinksIn.Execute(rows).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Replay.Edits.Count == 2, "both armors' links replaced").ConfigureAwait(true);

        asked[0].ShouldBe([iron.FormKey]);
        asked[1].ShouldBe([steel.FormKey], "only keywords fit a keyword link, and the form replaced is left out");
        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldBe(
            [new Edit(cuirass.FormKey, new ReplaceLinks(iron.FormKey, steel.FormKey)), new Edit(boots.FormKey, new ReplaceLinks(iron.FormKey, steel.FormKey))], ignoreOrder: true);
    });

    [Fact]
    public Task ReplacesARecordInTheRecordsAndPlacedReferencesLinkingToIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var mod = game.Mod("Hamlet");
        var chair = mod.Furniture.AddNew("Chair");
        var bench = mod.Furniture.AddNew("Bench");
        var seats = mod.FormLists.AddNew("Seats");
        seats.Items.Add(new FormLink<ISkyrimMajorRecordGetter>(chair.FormKey));
        var inn = new Cell(mod) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        var placed = Enumerable.Range(0, 2).Select(_ => new PlacedObject(mod) { Base = new FormLinkNullable<IPlaceableObjectGetter>(chair.FormKey) }).ToArray();
        inn.Temporary.AddRange(placed);
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [inn] }] });
        using var project = ProjectSetup.Open(game.Write());
        project.Records!.Kind = null;
        await Ui.Until(() => project.Session is not null && project.Records.Kinds.Count > 0, "the record types").ConfigureAwait(true);
        project.Records.Kind = project.Records.Kinds.Single(k => k.Name == "Furniture");
        await Ui.Until(() => project.Records.Rows.Count == 2, "the furniture to be listed").ConfigureAwait(true);
        string[]? scopes = null;
        using var scope = project.Links.AskScope.RegisterHandler(context =>
        {
            scopes = [context.Input.BasedLabel, context.Input.EverythingLabel];
            context.SetOutput(context.Input.CanReplace);
        });
        using var form = project.Links.AskForm.RegisterHandler(context =>
        {
            context.Input.Picked = context.Input.Choices.Single(c => c.Form == bench.FormKey);
            context.SetOutput(true);
        });
        IReadOnlyList<string>? notice = null;
        using var shown = project.ShowNotice.RegisterHandler(context =>
        {
            notice = [.. context.Input.Rows.Select(r => r.Text)];
            context.SetOutput(Unit.Default);
        });

        await project.ReplaceEverywhere.Execute(project.Records.Rows.Single(r => r.Record.FormKey == chair.FormKey)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Replay.Edits.Count == 3, "the list and both placed chairs changed").ConfigureAwait(true);

        scopes.ShouldNotBeNull().ShouldAllBe(s => s.Contains("(3)"));
        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldBe(
            [.. new[] { seats.FormKey }.Concat(placed.Select(p => p.FormKey)).Select(f => new Edit(f, new ReplaceLinks(chair.FormKey, bench.FormKey)))], ignoreOrder: true);
        notice.ShouldBeNull();
    });
}
