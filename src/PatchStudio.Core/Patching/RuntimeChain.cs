// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>Runtime layers run in turn on a record, each handed it as the project's Edits and the earlier layers leave it.</summary>
/// <param name="layers">The layers in the order their frameworks patch in game.</param>
/// <param name="modlist">Resolves keywords named by editor ID.</param>
/// <param name="modOf">The mod that installs a data file, null for none.</param>
public sealed class RuntimeChain(IReadOnlyList<IRuntimeLayer> layers, IModlistContext modlist, Func<string, string?> modOf)
{
    private readonly ConcurrentDictionary<FormKey, Run> _runs = [];

    public IReadOnlyList<IRuntimeLayer> Layers => layers;

    /// <summary>What the first <paramref name="count"/> layers do to the record.</summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="project">The project's Edits to it, which the game has from the project's plugin before any layer runs.</param>
    /// <param name="count">How many layers to run, from the first.</param>
    public IReadOnlyList<AppliedEdit> Effects(IRecordContext record, IReadOnlyList<Edit> project, int count) =>
        [.. Outputs(record, project, count).SelectMany(o => o)];

    /// <summary>What each of the first <paramref name="count"/> layers does to the record, by layer.</summary>
    /// <inheritdoc cref="Effects" path="/param"/>
    private IReadOnlyList<IReadOnlyList<AppliedEdit>> Outputs(IRecordContext record, IReadOnlyList<Edit> project, int count)
    {
        var run = _runs.TryGetValue(record.FormKey, out var cached) && cached.Project.SequenceEqual(project) ? cached : new Run(project);
        lock (run)
        {
            while (run.Outputs.Count < count)
            {
                var layer = layers[run.Outputs.Count];
                var handed = new EffectiveContext(record, EffectiveRecord.Of(record, [.. project, .. run.Outputs.SelectMany(o => o).Select(e => e.Edit)]), modlist);
                run.Outputs.Add(Untrusted.Try(() => layer.Expand(handed)
                    .Where(e => layer.Info.Changes.Contains(e.Edit.Change.GetType()))
                    .Select(e => new AppliedEdit(e.Edit, new RuntimeOrigin(layer.Info.Name, e.Source, modOf(e.Source.Path))))
                    .ToList()) ?? []);
            }
            _runs[record.FormKey] = run;
            return [.. run.Outputs.Take(count)];
        }
    }

    // a record's run: the project's Edits it was handed, and each layer's Edits as far as it has gone
    private sealed class Run(IReadOnlyList<Edit> project)
    {
        public IReadOnlyList<Edit> Project => project;

        public List<IReadOnlyList<AppliedEdit>> Outputs { get; } = [];
    }
}
