// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Tools;

/// <summary>Says which layers need building and builds them, each by the builder of its kind.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="builders">One for each kind of layer that is built, the first that builds a layer building it.</param>
/// <param name="synth">The one of them for xVASynth layers.</param>
/// <param name="below">Asks about the layers below a run that need building.</param>
/// <param name="running">Told of a run of builds, with the way to stop it; null once it is over.</param>
/// <param name="notices">Holds what the builds of a run tell until it is over.</param>
internal sealed class LayerBuilders(Func<ProjectSession?> session, IReadOnlyList<ILayerBuilder> builders, VoiceSynth.SynthRunner synth, Interaction<BuildBelow, bool?> below, IObserver<BusyWork?> running,
    Notices notices)
{
    /// <summary>How the files of each enabled layer a program builds into the project's mod stand, by ID.</summary>
    /// <remarks>Reads files; not for the UI thread.</remarks>
    public IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open) =>
        BodySlide.BodySlideRunner.States(open).Concat(PgPatcher.PgPatcherRunner.States(open)).Concat(Pandora.PandoraRunner.States(open)).Concat(NpcAppearance.NpcAppearanceRunner.States(open)).Concat(DerivedLayerRunner.States(open))
            .Concat(DynDolod.LodRunner.States(open)).Concat(LipSync.LipRunner.States(open)).Concat(synth.States(open)).ToDictionary(StringComparer.Ordinal);

    /// <summary>Whether a layer is built by any of them.</summary>
    public bool Builds(RulesLayer layer) => Of(layer) is not null;

    /// <summary>The enabled layers that need building, the lowest first.</summary>
    /// <param name="open">The open project.</param>
    /// <param name="upTo">The layer to stop at; null for all of them.</param>
    /// <param name="including">Whether <paramref name="upTo"/> is among them.</param>
    /// <remarks>Reads files; not for the UI thread.</remarks>
    public IReadOnlyList<LayerNeed> Needed(ProjectSession open, string? upTo = null, bool including = false)
    {
        var states = States(open);
        List<LayerNeed> needed = [];
        foreach (var layer in open.Project.Enabled(open.LayerOrder))
        {
            if (layer.Id == upTo && !including)
            {
                break;
            }
            if (Of(layer) is { } builder
                && (states.GetValueOrDefault(layer.Id) is { Needed: true } state ? state.Tag : open.StalenessOf(layer.Id).Stale ? Strings.LayersStale : null) is { } why)
            {
                needed.Add(new LayerNeed(layer.Id, layer.Name, why, builder.Unattended));
            }
            if (layer.Id == upTo)
            {
                break;
            }
        }
        return needed;
    }

    /// <summary>Builds a layer, asking first about the layers below it that need building.</summary>
    public async Task BuildAsync(string layer)
    {
        await using var run = notices.Hold().ConfigureAwait(true);
        if (await ReadyAsync(layer).ConfigureAwait(true) && Find(layer) is { } found && Of(found) is { } builder)
        {
            notices.Part(found.Name);
            await builder.BuildAsync(found, CancellationToken.None).ConfigureAwait(true);
        }
    }

    /// <summary>Runs something into a layer once the layers below it are as the user wants them.</summary>
    /// <param name="layer">The layer; null for a new one, which goes above the active layer.</param>
    /// <param name="run">The run.</param>
    public async Task GuardAsync(string? layer, Func<Task> run)
    {
        if (await ReadyAsync(layer).ConfigureAwait(true))
        {
            await run().ConfigureAwait(true);
        }
    }

    /// <summary>Asks about the layers below a run that need building, and builds them when asked to.</summary>
    /// <param name="layer">The layer the run goes into; null for a new one, which goes above the active layer.</param>
    /// <returns>Whether the run goes on.</returns>
    public async Task<bool> ReadyAsync(string? layer)
    {
        if (session() is not { } open)
        {
            return true;
        }
        var (upTo, including) = layer is null ? (open.ActiveLayer, true) : (layer, false);
        var needed = await Task.Run(() => Needed(open, upTo, including)).ConfigureAwait(true);
        if (needed.Count == 0)
        {
            return true;
        }
        return await below.Handle(new BuildBelow(needed)).ConfigureAwait(true) switch
        {
            null => false,
            false => true,
            true => await BuildAllAsync(upTo, including).ConfigureAwait(true),
        };
    }

    // a layer below another can leave it needing building, so what needs it is worked out again after each build; stops at one a build leaves as it was
    /// <summary>Builds every enabled layer that needs it and is built unattended, the lowest first.</summary>
    /// <param name="upTo">The layer to stop at; null for all of them.</param>
    /// <param name="including">Whether <paramref name="upTo"/> is built too.</param>
    /// <returns>Whether every one was built.</returns>
    public async Task<bool> BuildAllAsync(string? upTo = null, bool including = false)
    {
        using var cancel = new CancellationTokenSource();
        using var stop = ReactiveCommand.Create(cancel.Cancel);
        await using var run = notices.Hold().ConfigureAwait(true);
        running.OnNext(new BusyWork(Strings.BuildingLayers, null, stop));
        try
        {
            HashSet<string> done = [with(StringComparer.Ordinal)];
            while (!cancel.IsCancellationRequested && await NeededAsync().ConfigureAwait(true) is { } now && now.FirstOrDefault(n => n.Unattended && !done.Contains(n.Id)) is { } next)
            {
                done.Add(next.Id);
                notices.Part(next.Name);
                if (Find(next.Id) is { } layer && Of(layer) is { } builder)
                {
                    await builder.BuildAsync(layer, cancel.Token).ConfigureAwait(true);
                }
                if (cancel.IsCancellationRequested || await NeededAsync().ConfigureAwait(true) is not { } after || after.Any(n => n.Id == next.Id))
                {
                    return false;
                }
            }
            return !cancel.IsCancellationRequested;
        }
        finally
        {
            running.OnNext(null);
        }

        // asked of the session open then, which a build may have replaced
        Task<IReadOnlyList<LayerNeed>?> NeededAsync() =>
            session() is { } open ? Task.Run<IReadOnlyList<LayerNeed>?>(() => Needed(open, upTo, including)) : Task.FromResult<IReadOnlyList<LayerNeed>?>(null);
    }

    private ILayerBuilder? Of(RulesLayer layer) => builders.FirstOrDefault(b => b.Builds(layer));

    private RulesLayer? Find(string layer) => session()?.Project.Layers.FirstOrDefault(l => l.Id == layer);
}
