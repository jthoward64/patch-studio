// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>One of a zip's layers, to bring in or leave.</summary>
internal sealed class LayerChoice(RulesLayer layer, string type, Action changed) : ReactiveObject
{
    public RulesLayer Layer => layer;

    public string Name => layer.Name;

    public string Type => type;

    public bool IsChosen
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            changed();
        }
    } = true;
}

/// <summary>Which of a zip's layers to bring into the open project, and whether its review flags and dismissals come too.</summary>
internal sealed class ImportLayersViewModel : ReactiveObject
{
    private readonly Project _source;
    private readonly GameRelease _release;

    /// <param name="source">The zip's project.</param>
    /// <param name="release">The open project's game.</param>
    /// <param name="type">What a layer's target is called.</param>
    public ImportLayersViewModel(Project source, GameRelease release, Func<string, string> type)
    {
        (_source, _release) = (source, release);
        Title = Formats.Format(Formats.ImportLayersTitle, source.Name);
        Layers = [.. StackOrder.Layers(source.Stack).Select(i => source.Layers.First(l => l.Id == i.Layer)).Select(l => new LayerChoice(l, type(l.Target), Rechoose))];
        Rechoose();
    }

    public string Title { get; }

    public IReadOnlyList<LayerChoice> Layers { get; }

    /// <summary>Whether the zip's review flags and dismissals come too.</summary>
    public bool Annotations
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Chosen layers editing records a layer left out creates, which the project will not have.</summary>
    public IReadOnlyList<string> Gaps
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasGaps));
        }
    } = [];

    public bool HasGaps => Gaps.Count > 0;

    public bool CanImport => Chosen.Count > 0;

    /// <summary>The IDs of the layers chosen.</summary>
    public IReadOnlySet<string> Chosen => Layers.Where(l => l.IsChosen).Select(l => l.Layer.Id).ToHashSet(StringComparer.Ordinal);

    /// <summary>The project with the chosen layers in.</summary>
    public Project Apply(Project project) => ProjectMerge.Merge(project, _source, Chosen, _release, Annotations);

    private void Rechoose()
    {
        Gaps = [.. ProjectMerge.Gaps(_source, Chosen).Select(g => Formats.Format(Formats.ImportLayersGap, g.Layer, g.Records))];
        this.RaisePropertyChanged(nameof(CanImport));
    }
}
