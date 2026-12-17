// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A layer a refused change can go into: an existing one by ID, or a new one of a target.</summary>
/// <param name="Text">What the list shows.</param>
/// <param name="Layer">The existing layer's ID; null for a new one.</param>
/// <param name="Target">The new layer's writer; null for an existing one.</param>
internal sealed record LayerOption(string Text, string? Layer, WriterInfo? Target);

/// <summary>Where to put a change the active layer's writer cannot express: the layers whose writers can, or a new layer of one.</summary>
internal sealed class LayerOfferViewModel : ReactiveObject
{
    /// <param name="refused">The refusal.</param>
    /// <param name="project">The project.</param>
    /// <param name="order">The order the game applies the project's sections in.</param>
    /// <param name="writers">Every writer.</param>
    public LayerOfferViewModel(InexpressibleStepException refused, Project project, LayerOrder order, IReadOnlyList<IWriter> writers)
    {
        var info = writers.Select(w => w.Info).ToDictionary(w => w.Id, StringComparer.Ordinal);
        var active = project.Layers.FirstOrDefault(l => l.Id == refused.Layer);
        Intro = refused.NewLayer
            ? Strings.LayerOfferRun
            : Formats.Format(
                refused.Generated ? Formats.LayerOfferGenerated : Formats.LayerOfferIntro, active?.Name ?? refused.Layer,
                active is not null && info.TryGetValue(active.Target, out var own) ? WriterText.Name(own) : active?.Target ?? "");
        var targets = refused.Targets.Where(info.ContainsKey).ToList();
        List<LayerOption> existing =
        [
            .. project.Enabled(order).Where(l => l.TakesEdits && targets.Contains(l.Target)).OrderBy(l => targets.IndexOf(l.Target))
                .Select(l => new LayerOption(Punctuation.Labeled(l.Name, WriterText.Name(info[l.Target])), l.Id, null)),
        ];
        List<LayerOption> made = [.. targets.Select(t => new LayerOption(Formats.Format(Formats.LayerOfferNew, WriterText.Name(info[t])), null, info[t]))];
        // a generated layer is offered a new layer of its own target first, which goes directly above it
        Options = refused.NewLayer ? made : refused.Generated ? [.. made, .. existing] : [.. existing, .. made];
        Selected = Options.Count > 0 ? Options[0] : null;
    }

    public string Intro { get; }

    public IReadOnlyList<LayerOption> Options { get; }

    public LayerOption? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Makes the chosen layer active, added first when new.</summary>
    public ReplayResult Apply(ProjectSession session, IProgress<ChangeProgress> progress) => Selected switch
    {
        { Layer: { } layer } => session.Activate(layer, progress),
        { Target: { } target } => session.AddLayer(id => new RulesLayer(id, WriterText.Name(target), target.Id), progress),
        _ => session.Replay,
    };
}
