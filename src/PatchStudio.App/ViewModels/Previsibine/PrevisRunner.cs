// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Previsibine;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.Previsibine;

/// <summary>Adds previs layers, sets which cells they build, and runs them.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="layers">Runs them into layers.</param>
/// <param name="ask">Asks which cells to build: true to use them.</param>
/// <param name="cache">Where runs' folders are made.</param>
internal sealed class PrevisRunner(Func<ProjectSession?> session, ToolLayers layers, Interaction<PrevisViewModel, bool> ask, Func<string> cache) : ILayerBuilder
{
    /// <summary>Where previs runs are made unless told otherwise.</summary>
    public static string DefaultCache => Path.Combine(CacheFolder.Root, "previsibine");

    bool ILayerBuilder.Unattended => true;

    bool ILayerBuilder.Builds(RulesLayer layer) => Made(layer);

    async Task<bool> ILayerBuilder.BuildAsync(RulesLayer layer, CancellationToken batch)
    {
        await RunAsync(layer.Id, CellsOf(layer), batch).ConfigureAwait(true);
        return false;
    }

    /// <summary>Whether previsibine takes the project's game.</summary>
    public static bool Builds(ProjectSession open) => open.Records.Data.Source.Release == GameRelease.Fallout4;

    /// <summary>Whether previsibine made the layer.</summary>
    public static bool Made(RulesLayer layer) => layer.Run?.Generator == PrevisTool.Made;

    /// <summary>Asks which cells to build, then builds them into a new layer.</summary>
    public async Task AddAsync()
    {
        var asked = new PrevisViewModel(PrevisCells.Project) { Saving = new SaveChoice(adding: true) };
        if (session() is not null && await ask.Handle(asked).ConfigureAwait(true))
        {
            await RunAsync(null, asked.Cells, CancellationToken.None).ConfigureAwait(true);
        }
    }

    /// <summary>Asks again which cells a layer builds, and builds it again when they change.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="highlight">The anchor key of the setting to focus.</param>
    public async Task ChooseAsync(string layer, string? highlight = null)
    {
        if (session()?.Project.Layers.FirstOrDefault(l => l.Id == layer) is not { } found || !Made(found))
        {
            return;
        }
        var before = CellsOf(found);
        var asked = new PrevisViewModel(before) { Saving = new SaveChoice(adding: false, highlight) };
        if (await ask.Handle(asked).ConfigureAwait(true) && asked.Cells != before)
        {
            await RunAsync(layer, asked.Cells, CancellationToken.None).ConfigureAwait(true);
        }
    }

    /// <summary>The cells a layer builds, as it last ran.</summary>
    public static PrevisCells CellsOf(RulesLayer layer) =>
        Enum.TryParse<PrevisCells>(layer.Run?.Settings.GetValueOrDefault(PrevisTool.CellsSetting) as string, out var cells) ? cells : PrevisCells.Project;

    private Task RunAsync(string? again, PrevisCells cells, CancellationToken batch) =>
        layers.RunAsync(Strings.PrevisName, again, _ => Task.FromResult<ITool?>(new PrevisTool(Strings.PrevisName, cells)), cache(), batch);
}
