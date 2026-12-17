// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using Mutagen.Bethesda;
using PatchStudio.BodySlide;
using PatchStudio.Core;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.PgPatcher;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Tools;
using PatchStudio.VirtualFolder;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.PgPatcher;

/// <summary>Adds PGPatcher layers to a project, changes how they patch, and runs PGPatcher for them.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="change">Runs a change to the project.</param>
/// <param name="working">Where the work reports how far it is, and null once it ends.</param>
/// <param name="problems">Shows what went wrong.</param>
/// <param name="watch">Moves the project to the modlist as it is now.</param>
/// <param name="questions">What it asks the user.</param>
/// <param name="folder">Finds the mod the files go into.</param>
/// <param name="setup">What it runs with.</param>
/// <param name="bodySlide">Finds BodySlide, and where its runs' folders are made.</param>
/// <param name="built">Told once files were built.</param>
internal sealed class PgPatcherRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    IObserver<BusyWork?> working,
    Action<string[]> problems,
    ModlistWatch watch,
    PgPatcherQuestions questions,
    BuiltModFolder folder,
    Func<PgPatcherSetup> setup,
    Func<(BodySlideProgram? Program, string Cache)> bodySlide,
    Action built)
{
    /// <summary>Whether PGPatcher patches the project's game.</summary>
    public static bool Patches(ProjectSession open) => open.Records.Data.Source.Release is GameRelease.SkyrimSE or GameRelease.SkyrimSEGog;

    /// <summary>Asks how to patch, then adds a layer for it.</summary>
    public async Task AddAsync()
    {
        if (await ChosenAsync(MeshPatching.Default).ConfigureAwait(true) is { } patching)
        {
            await change((s, p) => s.Edit(
                project => LayerOperations.Add(project, new RulesLayer(LayerOperations.NewId(project), "PGPatcher", EspWriter.Id) { Patching = patching }), p)).ConfigureAwait(true);
        }
    }

    /// <summary>Asks again how a layer patches.</summary>
    public async Task ChooseAsync(string layer)
    {
        if (session()?.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Patching is { } before && await ChosenAsync(before).ConfigureAwait(true) is { } patching && patching != before)
        {
            await change((s, p) => s.Edit(project => LayerOperations.Choose(project, layer, patching), p)).ConfigureAwait(true);
        }
    }

    /// <summary>Runs PGPatcher for a layer, and puts what it gives into the layer and the project's mod.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="fresh">Whether to start from nothing, also when the last run could be updated.</param>
    public async Task BuildAsync(string layer, bool fresh)
    {
        if (await ProgramAsync().ConfigureAwait(true) is not { } program || session() is not { } asked || await folder.FindAsync(asked).ConfigureAwait(true) is not { } mod)
        {
            return;
        }
        using var cancel = new CancellationTokenSource();
        using var stop = ReactiveCommand.Create(cancel.Cancel);
        var work = new ToolWork(text => working.OnNext(text is null ? null : new BusyWork(text, null, stop)), cancel.Token);
        try
        {
            if (!await watch.FollowAsync(work).ConfigureAwait(true) || session() is not { } open)
            {
                return;
            }
            var running = true;
            void Say((PatchStage Stage, double? Share) now)
            {
                // a report can come after the end
                if (running)
                {
                    working.OnNext(new BusyWork(PgPatcherText.Of(now.Stage), now.Share, stop));
                }
            }
            var (with, outfits) = (setup(), bodySlide());
            PatchOutcome outcome;
            try
            {
                var patcher = new MeshPatcher(open, program, outfits.Program, with.Cache, outfits.Cache, with.Host);
                outcome = await Task.Run(() => patcher.Run(layer, mod, fresh, new Progress<(PatchStage, double?)>(Say), cancel.Token), CancellationToken.None).ConfigureAwait(true);
            }
            finally
            {
                running = false;
            }
            work.Say(null);
            await change((s, p) => s.Rerun(layer, outcome.Step, p)).ConfigureAwait(true);
            string[] lines = [.. outcome.LeftOut.Select(m => Formats.Format(Formats.PgPatcherLeftOut, m)), .. outcome.Errors];
            if (lines.Length > 0)
            {
                await questions.Notice.Handle(new NoticeList(Strings.PgPatcherNoticeTitle, Formats.Format(Formats.PgPatcherNoticeIntro, outcome.Files), lines)).ConfigureAwait(true);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (PatchFailedException failed)
        {
            problems([PgPatcherText.Of(failed)]);
        }
        catch (ProblemException failed)
        {
            problems([ProblemText.Of(failed.Problem)]);
        }
        catch (BuildFailedException failed)
        {
            problems([BodySlideText.Of(failed)]);
        }
        catch (MountException failed)
        {
            problems([MountText.Of(failed)]);
        }
        finally
        {
            work.Say(null);
            built();
        }
    }

    /// <summary>How each enabled PGPatcher layer stands, by ID.</summary>
    /// <remarks>Reads the files it built; not for the UI thread.</remarks>
    public IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open)
    {
        List<RulesLayer> layers = [.. open.Project.Enabled(open.LayerOrder).Where(l => l.Patching is not null)];
        return layers.ToDictionary(l => l.Id, l => StateOf(open, l, PatchStatus.Of(open, l, bodySlide().Program)), StringComparer.Ordinal);
    }

    private static LayerBuild StateOf(ProjectSession open, RulesLayer layer, PatchStatus status)
    {
        (bool Holds, string Tag, string? Reason)[] wrong =
        [
            (!status.Built, Strings.LayerNotBuilt, null),
            (status.Settings, Strings.PgPatcherOutOfDate, Strings.PgPatcherSettingsChanged),
            (status.Outfits, Strings.PgPatcherOutOfDate, Strings.PgPatcherOutfitsChanged),
            (status.Broken, Strings.PgPatcherOutOfDate, Strings.PgPatcherBroken),
            (status.Edited is not null, Strings.PgPatcherEdited, status.Edited is { } path ? ProblemText.Of(new BuiltFileEdited(path)) : null),
            (status.Hidden, Strings.PgPatcherHidden, Strings.PgPatcherHiddenReason),
        ];
        var found = wrong.Where(w => w.Holds).ToList();
        var reasons = found.Select(w => w.Reason).OfType<string>().ToList();
        return new(
            status.Built ? Formats.Format(Formats.PgPatcherDetail, layer.Run!.Ran.LocalDateTime, status.Files, open.ContentOf(layer.Id).Records.Count) : null,
            found.Count > 0 ? found[0].Tag : null,
            reasons.Count > 0 ? string.Join('\n', reasons) : null);
    }

    private async Task<MeshPatching?> ChosenAsync(MeshPatching before)
    {
        if (session() is not { } open)
        {
            return null;
        }
        var asked = new PgPatcherViewModel(open.Records.Data.Source.Mods.Select(m => m.Name), before);
        return await questions.Settings.Handle(asked).ConfigureAwait(true) ? asked.Patching : null;
    }

    private async Task<PgPatcherProgram?> ProgramAsync()
    {
        var known = setup();
        if (await Task.Run(known.Find).ConfigureAwait(true) is { } found)
        {
            return found;
        }
        if (await questions.Program.Handle(Unit.Default).ConfigureAwait(true) is not { } path)
        {
            return null;
        }
        known.Programs.Keep(path);
        return new(path);
    }
}
