// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tools;

namespace PatchStudio.ViewModels.Tools;

/// <summary>Adds the layers a tool makes, changes their settings, and runs it for them.</summary>
/// <typeparam name="TSettings">What such a layer sets.</typeparam>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="change">Runs a change to the project as the project view does.</param>
/// <param name="builds">Runs it into the project's mod.</param>
internal abstract class ToolRunner<TSettings>(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds) : ILayerBuilder
    where TSettings : class, ILayerSettings
{
    bool ILayerBuilder.Unattended => true;

    /// <summary>The name a new layer gets.</summary>
    protected abstract string Name { get; }

    protected ProjectSession? Session => session();

    bool ILayerBuilder.Builds(RulesLayer layer) => layer.Settings is TSettings;

    Task<bool> ILayerBuilder.BuildAsync(RulesLayer layer, CancellationToken batch) => BuildAsync(layer.Id, batch);

    /// <summary>Asks for the settings, then adds a layer with them.</summary>
    /// <returns>The new layer's ID when the user asked for it to be built as well; null otherwise.</returns>
    public async Task<string?> AddAsync()
    {
        var saving = new SaveChoice(adding: true);
        if (session() is not { } open || await AskAsync(open, null, null, saving).ConfigureAwait(true) is not { } settings)
        {
            return null;
        }
        string? added = null;
        await change((s, p) => s.AddLayer(id => new RulesLayer(added = id, Name, EspWriter.Id) { Settings = settings }, p)).ConfigureAwait(true);
        return saving.Build ? added : null;
    }

    /// <summary>Asks again for the settings of a layer.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="highlight">The anchor key of the setting to focus.</param>
    public async Task ChooseAsync(string layer, string? highlight = null)
    {
        if (session() is { } open && open.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Settings is TSettings before
            && await AskAsync(open, layer, before, new SaveChoice(adding: false, highlight)).ConfigureAwait(true) is { } settings && !settings.Equals(before))
        {
            await change((s, p) => s.Edit(project => LayerOperations.Choose(project, layer, settings), p)).ConfigureAwait(true);
        }
    }

    /// <summary>Asks the user for settings; null when they do not go on.</summary>
    /// <param name="open">The project.</param>
    /// <param name="layer">The layer; null for a new one.</param>
    /// <param name="before">What the layer sets so far; null for a new one.</param>
    /// <param name="saving">Told how the window was left.</param>
    protected abstract Task<TSettings?> AskAsync(ProjectSession open, string? layer, TSettings? before, SaveChoice saving);

    /// <summary>Runs the tool for a layer.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    /// <returns>As <see cref="ILayerBuilder.BuildAsync"/>.</returns>
    protected abstract Task<bool> BuildAsync(string layer, CancellationToken batch);

    /// <summary>Words for why a run gave nothing.</summary>
    protected virtual string Said(RunFailedException failed) => RunFailureText.Of(failed);

    protected Task<bool> RunAsync(string layer, LayerBuilds.Program run, CancellationToken batch) => builds.RunAsync(layer, run, Said, batch);
}
