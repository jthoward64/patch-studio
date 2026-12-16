// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Export;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Responsiveness.Tests;

/// <summary>What a user does to a whole project as the harness times it: edits in each framework's layer, a Trait on every record, the layers panel,
/// saving and the export preview.</summary>
internal static class ProjectSteps
{
    private static bool Settled(ProjectViewModel project, RecordListViewModel records) =>
        !project.Busy!.Working && records.ListSettled && project.Session!.Settled().IsCompleted;

    /// <summary>For each framework other than KID whose layer can hold a Trait on an unchanged record: a layer of it added, the Trait applied to one
    /// record in it, then both undone.</summary>
    public static async Task FrameworkEdits(ProjectViewModel project, RecordListViewModel records, Steps steps)
    {
        var session = project.Session!;
        var kind = records.Kind!;
        foreach (var writer in session.Writers.Where(w => w.Info.Id is not ("esp" or "spriggit" or "kid")))
        {
            if (records.Rows.FirstOrDefault(r => !r.Edited) is not { } row)
            {
                return;
            }
            var context = session.Contexts(kind, [row.Record]).Single();
            var trait = session.Patchers.Traits.FirstOrDefault(t =>
            {
                try
                {
                    return t.Trait.AppliesTo(context) && !t.Trait.IsPresent(context) && t.Trait.Expand(context).ToList() is [_, ..] edits
                        && edits.All(e => writer.CanExpress(e, context));
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    return false;
                }
            });
            if (trait is null)
            {
                continue;
            }
            var (undos, layers) = (session.Actions.Count, session.Project.Layers.Count);
            Task? adding = null;
            await steps.Run($"add a {writer.Info.Id} layer", () => adding = project.EditAsync(p => LayerOperations.Add(p, new RulesLayer(LayerOperations.NewId(p), writer.Info.Id, writer.Info.Id))),
                () => adding is { IsCompleted: true } && Settled(project, records)).ConfigureAwait(true);
            await steps.Run($"apply a Trait to 1 in a {writer.Info.Id} layer", () => project.Act.Execute([new ApplyTrait(trait.QualifiedName, [row.Record.FormKey])]).Subscribe(),
                () => row.Edited && Settled(project, records)).ConfigureAwait(true);
            await UndoBack(project, records, steps, undos, layers).ConfigureAwait(true);
        }
    }

    /// <summary>A Trait applied to every record listed, then undone.</summary>
    public static async Task EveryRecord(ProjectViewModel project, RecordListViewModel records, Steps steps, string trait)
    {
        var all = records.Rows.Select(r => r.Record.FormKey).ToList();
        var undos = project.Session!.Actions.Count;
        await steps.Run($"apply a Trait to all {all.Count}", () => project.Act.Execute([new ApplyTrait(trait, all)]).Subscribe(),
            () => project.Session.Actions.Count > undos && Settled(project, records)).ConfigureAwait(true);
        await steps.Run($"undo it on all {all.Count}", () => project.Undo.Execute().Subscribe(), () => project.Session.Actions.Count == undos && Settled(project, records))
            .ConfigureAwait(true);
    }

    /// <summary>The layers panel in view: an edit and its undo, then a layer added, moved down and up, switched off and on, made active, then deleted,
    /// each until the project shows it.</summary>
    public static async Task LayerPanel(ProjectViewModel project, RecordListViewModel records, Steps steps)
    {
        var panel = project.Layers;
        var session = project.Session!;
        var (undos, layers) = (session.Actions.Count, session.Project.Layers.Count);
        var target = panel.Targets.First(t => t.Target == "esp");
        panel.IsShown = true;
        if (records.Rows.FirstOrDefault(r => !r.Edited) is { } row && session.Patchers.Traits.FirstOrDefault(t => t.Patcher.Id == "vanilla") is { } trait)
        {
            var before = session.Actions.Count;
            await steps.Run("edit with the Layers panel shown", () => project.Act.Execute([new ApplyTrait(trait.QualifiedName, [row.Record.FormKey])]).Subscribe(),
                () => session.Actions.Count > before && Settled(project, records)).ConfigureAwait(true);
            var replay = session.Replay;
            await steps.Run("undo with the Layers panel shown", () => project.Undo.Execute().Subscribe(), () => !ReferenceEquals(session.Replay, replay) && Settled(project, records))
                .ConfigureAwait(true);
        }
        Task? doing = null;
        bool Done() => doing is { IsCompleted: true } && Settled(project, records);
        await steps.Run("layers: add a layer", () => doing = panel.Add.Execute(target).ToTask(), Done).ConfigureAwait(true);
        var added = session.Project.Layers[^1].Id;
        LayerRow Row() => panel.Sections.SelectMany(Rows).Single(r => r.Id == added);
        await steps.Run("layers: move it down", () => doing = panel.MoveDown.Execute(Row()).ToTask(), Done).ConfigureAwait(true);
        await steps.Run("layers: move it up", () => doing = panel.MoveUp.Execute(Row()).ToTask(), Done).ConfigureAwait(true);
        await steps.Run("layers: switch it off", () => Row().IsEnabled = false, () => !Row().IsEnabled && Settled(project, records)).ConfigureAwait(true);
        await steps.Run("layers: switch it on", () => Row().IsEnabled = true, () => Row().IsEnabled && Settled(project, records)).ConfigureAwait(true);
        var active = session.Project.ActiveLayer;
        await steps.Run("layers: make another active", () => doing = panel.Activate.Execute(panel.Sections.SelectMany(Rows).First(r => r.Id != active)).ToTask(), Done)
            .ConfigureAwait(true);
        await steps.Run("layers: delete the layer", () => doing = panel.Delete.Execute(Row()).ToTask(), Done).ConfigureAwait(true);
        await UndoBack(project, records, steps, undos, layers).ConfigureAwait(true);
        panel.IsShown = false;
    }

    /// <summary>A Trait applied to one record and the project saved into a new folder, saved again unchanged, then saved after the Trait is taken off
    /// again; both undone after.</summary>
    public static async Task Save(MainWindowViewModel main, ProjectViewModel project, RecordListViewModel records, Steps steps, string folder, string trait)
    {
        var path = Path.Combine(folder, "saved");
        using var picking = main.PickProjectToSave.RegisterHandler(context => context.SetOutput(path));
        Task? saving = null;
        bool Saved() => saving is { IsCompleted: true } && !project.IsDirty && Settled(project, records);
        var undos = project.Session!.Actions.Count;
        var row = records.Rows.First(r => !r.Edited);
        await steps.Run("apply a Trait to 1 to save", () => project.Act.Execute([new ApplyTrait(trait, [row.Record.FormKey])]).Subscribe(),
            () => project.IsDirty && Settled(project, records)).ConfigureAwait(true);
        await steps.Run("save into a new folder", () => saving = main.SaveProject.Execute().ToTask(), Saved).ConfigureAwait(true);
        await steps.Run("save again unchanged", () => saving = main.SaveProject.Execute().ToTask(), () => saving is { IsCompleted: true } && Settled(project, records))
            .ConfigureAwait(true);
        await steps.Run("take it off to save", () => project.Act.Execute([new RemoveTrait(trait, [row.Record.FormKey])]).Subscribe(),
            () => project.IsDirty && Settled(project, records)).ConfigureAwait(true);
        await steps.Run("save after an edit", () => saving = main.SaveProject.Execute().ToTask(), Saved).ConfigureAwait(true);
        await UndoBack(project, records, steps, undos, project.Session.Project.Layers.Count).ConfigureAwait(true);
    }

    /// <summary>A Trait applied to 100 records, the export dialog opened again and its preview shown, then the Trait undone.</summary>
    /// <param name="project">The project.</param>
    /// <param name="records">Its record list.</param>
    /// <param name="steps">Times them.</param>
    /// <param name="trait">The Trait applied.</param>
    /// <param name="open">Opens the dialog, returning it once shown.</param>
    public static async Task Preview(ProjectViewModel project, RecordListViewModel records, Steps steps, string trait, Func<Task<ExportViewModel>> open)
    {
        var undos = project.Session!.Actions.Count;
        var hundred = records.Rows.Take(100).Select(r => r.Record.FormKey).ToList();
        await steps.Run("apply a Trait to 100 to preview", () => project.Act.Execute([new ApplyTrait(trait, hundred)]).Subscribe(),
            () => project.Session.Actions.Count > undos && Settled(project, records)).ConfigureAwait(true);
        Task<ExportViewModel>? opening = null;
        await steps.Run("export dialog", () => opening = open(), () => opening is { IsCompleted: true } && opening.Result.Plan.Lines.Count > 0).ConfigureAwait(true);
        var export = await opening!.ConfigureAwait(true);
        await steps.Run("export preview shown", () => export.ShowPreview = true, () => !export.Working && (export.Output.Count > 0 || export.Result is not null)).ConfigureAwait(true);
        export.ShowPreview = false;
        await UndoBack(project, records, steps, undos, project.Session.Project.Layers.Count).ConfigureAwait(true);
    }

    // undoes back to as many undo steps and layers as there were
    private static async Task UndoBack(ProjectViewModel project, RecordListViewModel records, Steps steps, int undos, int layers)
    {
        var session = project.Session!;
        while (session.Actions.Count > undos || session.Project.Layers.Count > layers)
        {
            // undoing a Trait taken off where the load order gave it leaves as many actions
            var replay = session.Replay;
            await steps.Run("  undo them", () => project.Undo.Execute().Subscribe(), () => !ReferenceEquals(session.Replay, replay) && Settled(project, records))
                .ConfigureAwait(true);
        }
    }

    private static IEnumerable<LayerRow> Rows(LayerTreeRow row) => row is LayerRow layer ? [layer] : row.Children.SelectMany(Rows);
}
