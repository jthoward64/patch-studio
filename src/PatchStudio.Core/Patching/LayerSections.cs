// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A section of the project's layer stack: one target's layers, where the game applies them.</summary>
/// <param name="Target">The writer ID; <see cref="EspWriter.Id"/> for the plugin's section.</param>
/// <param name="Writer">The target's writer; null when none is installed.</param>
/// <param name="Patcher">The ID of the patcher whose framework reads the target's files; null for the plugin, or a target no framework reads in game.</param>
/// <param name="Items">The stack's items holding the section's layers, lowest first, each folder with only those.</param>
public sealed record LayerSection(string Target, WriterInfo? Writer, string? Patcher, IReadOnlyList<StackItem> Items);

public static class LayerSections
{
    /// <summary>The plugin's section, then one for each target the project's layers have and each framework whose DLL the modlist has, in the
    /// order the game applies them: frameworks by the stage they patch at, then targets no framework reads in game.</summary>
    /// <param name="project">The project.</param>
    /// <param name="patchers">The installed patchers; null when they are not open, every framework section then in target order.</param>
    /// <param name="writers">Every writer.</param>
    /// <param name="installed">Whether the modlist has a data file, by path; null lists only the project's own targets.</param>
    public static IReadOnlyList<LayerSection> Of(Project project, PatcherSessions? patchers, IReadOnlyList<IWriter> writers, Func<string, bool>? installed = null)
    {
        var byId = project.Layers.ToDictionary(l => l.Id, StringComparer.Ordinal);
        var frameworks = patchers is null || installed is null ? []
            : patchers.Sessions.Where(s => Reads(s.Session) && s.Session.RuntimeLayers.Any(l => installed(l.Info.Stage.Path))).SelectMany(s => s.Session.Writers.Select(w => w.Info.Id));
        var targets = project.Layers.Select(LayerOperations.SectionOf).Concat(frameworks).Prepend(EspWriter.Id).Distinct(StringComparer.Ordinal);
        return
        [
            .. targets.Order(Order(patchers)).Select(target =>
            {
                var patcher = target == EspWriter.Id || patchers is null ? null
                    : patchers.Sessions.FirstOrDefault(s => s.Session.Writers.Any(w => w.Info.Id == target) && Reads(s.Session)).Patcher;
                var items = Within(project.Stack, id => byId.TryGetValue(id, out var layer) && LayerOperations.SectionOf(layer) == target);
                return new LayerSection(target, writers.FirstOrDefault(w => w.Info.Id == target)?.Info, patcher?.Id, items);
            }),
        ];
    }

    /// <summary>The order the game applies the sections in, by the stage each framework the patchers apply in the editor patches at.</summary>
    /// <param name="patchers">The installed patchers; null when they are not open, every framework section then in target order.</param>
    public static LayerOrder Order(PatcherSessions? patchers) => new(
        patchers is null ? []
        : patchers.Sessions.Where(s => Reads(s.Session))
            .SelectMany(s => s.Session.Writers.Select(w => (w.Info.Id, Stage: s.Session.RuntimeLayers.Select(l => l.Info.Stage).Min(RuntimeStage.GameOrder)!)))
            .OrderBy(w => w.Stage, RuntimeStage.GameOrder).Select(w => w.Id).Distinct(StringComparer.Ordinal));

    // a framework PatchStudio applies in the editor
    private static bool Reads(IPatcherSession session) => (Untrusted.Try(() => session.RuntimeLayers) ?? []).Count > 0;

    /// <summary>The installed files read before the project's own and those read after, as a framework reading files in path order reads them.</summary>
    /// <param name="installed">The framework's installed files.</param>
    /// <param name="ours">The data paths of the files the project's layers are written to; with none, every installed file is before.</param>
    public static (IReadOnlyList<RuleFile> Below, IReadOnlyList<RuleFile> Above) Around(IReadOnlyList<RuleFile> installed, IReadOnlyCollection<string> ours)
    {
        if (ours.Count == 0)
        {
            return (installed, []);
        }
        var first = ours.Select(DataPath.Normalize).Min(StringComparer.OrdinalIgnoreCase);
        bool Before(RuleFile file) => StringComparer.OrdinalIgnoreCase.Compare(DataPath.Normalize(file.Path), first) < 0;
        return ([.. installed.Where(Before)], [.. installed.Where(f => !Before(f))]);
    }

    private static IReadOnlyList<StackItem> Within(IReadOnlyList<StackItem> stack, Func<string, bool> holds) =>
    [
        .. stack.SelectMany(i => i switch
        {
            LayerItem l when holds(l.Layer) => [l],
            FolderItem f when Within(f.Items, holds) is { Count: > 0 } inside => [f with { Items = inside }],
            _ => (IEnumerable<StackItem>)[],
        }),
    ];
}
