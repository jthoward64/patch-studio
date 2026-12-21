// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Health;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Health;

/// <summary>Carries out the fix a health finding offers, in the open project.</summary>
/// <param name="layers">The project's layers.</param>
/// <param name="records">The project's record list; null when it has none.</param>
/// <param name="runRecipesOn">Runs one Recipe type on given records.</param>
/// <param name="act">Takes steps on the project, as one undo step.</param>
/// <param name="problems">Shows why a fix cannot be carried out.</param>
/// <param name="machine">The computer.</param>
/// <param name="showFaceGen">Shows the NPCs flagged for their FaceGen in the NPC workspace, selecting the first of those given.</param>
internal sealed class FindingActions(
    LayersViewModel layers,
    Func<RecordListViewModel?> records,
    ReactiveCommand<(string Type, IReadOnlyList<FormKey> Records), Unit> runRecipesOn,
    ReactiveCommand<IReadOnlyList<Core.Projects.ProjectAction>, Unit> act,
    Action<string[]> problems,
    Machine machine,
    Action<IReadOnlyList<FormKey>> showFaceGen)
{
    /// <summary>Carries out the action, or says it can no longer be when what it names is gone.</summary>
    public async Task CarryOutAsync(FindingAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (!await CarriedOutAsync(action).ConfigureAwait(true))
        {
            problems([Strings.HealthFixGone]);
        }
    }

    private Task<bool> CarriedOutAsync(FindingAction action) => action switch
    {
        OpenRecord open => Task.FromResult(Opened(open)),
        SelectRecords select => Task.FromResult(Selected(select)),
        OpenNpcAppearance open => OpenedAsync(open),
        RerunLayer rerun => layers.Row(rerun.Layer) is { } row ? Ran(layers.Build, row) : Task.FromResult(false),
        MoveLayer move => layers.CanDrop(move.Layer, move.Other)
            ? Ran(layers.Drop, (move.Layer, move.Other, move.Above ? LayerDrop.Above : LayerDrop.Below))
            : Task.FromResult(false),
        OpenLayerSettings settings => layers.OpenSettingsAsync(settings.Layer, settings.Setting),
        AddToolLayer add => Ran(layers.AddTool(add.Tool), Unit.Default),
        ChooseOutfits choose => Ran(layers.ChooseOutfits, [.. choose.Outfits.Select(o => new Core.Projects.OutfitId(o.File, o.Name))]),
        AddGeneratedLayer add => Core.Patching.DerivedGenerator.LayerOf(add.Kind) is { } kind ? Ran(layers.AddDerived(kind), Unit.Default) : Task.FromResult(false),
        RunRecipes run => Ran(runRecipesOn, (run.Type, run.Records)),
        RemoveRule remove => Ran(act, [new Core.Projects.RemoveRule(remove.Rule)]),
        ExcludeFolderHelper => ExcludedAsync(),
    };

    private async Task<bool> ExcludedAsync()
    {
        if (!await machine.ExcludeHelperAsync().ConfigureAwait(true))
        {
            problems([Strings.HealthHelperNotExcluded]);
        }
        return true;
    }

    private bool Opened(OpenRecord open)
    {
        if (records() is not { } list || list.Kinds.FirstOrDefault(k => k.Name == open.RecordType) is not { } kind)
        {
            return false;
        }
        if (list.Kind != kind && list.Kind?.IsAll != true)
        {
            list.Kind = kind;
        }
        list.Reveal(kind, open.Record);
        return true;
    }

    private async Task<bool> OpenedAsync(OpenNpcAppearance open)
    {
        if (layers.Row(open.Layer) is not { } row)
        {
            return false;
        }
        await Ran(layers.Activate, row).ConfigureAwait(true);
        showFaceGen(open.Npcs);
        return true;
    }

    private bool Selected(SelectRecords select)
    {
        if (records() is not { } list)
        {
            return false;
        }
        list.Choose(select.Records.ToHashSet());
        return true;
    }

    private static async Task<bool> Ran<T>(ReactiveCommand<T, Unit> command, T parameter)
    {
        await command.Execute(parameter).DefaultIfEmpty();
        return true;
    }
}
