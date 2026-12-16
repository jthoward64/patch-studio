// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>The records a Recipe run makes, asked for from any thread.</summary>
public sealed class RunRecords : IRecordMaker
{
    private readonly StableAllocator _allocator;

    // the project's records outside the layer run again, by editor ID
    private readonly Dictionary<string, CreateRecord> _existing;
    private readonly ConcurrentDictionary<string, Lazy<CreateRecord>> _made = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<FormKey, byte> _given = new();

    /// <param name="project">The project the run is on.</param>
    /// <param name="release">The project's game.</param>
    /// <param name="again">The layer run again, whose records keep their FormKeys; null for a first run.</param>
    public RunRecords(Project project, Mutagen.Bethesda.GameRelease release, string? again)
    {
        ArgumentNullException.ThrowIfNull(project);
        _allocator = StableAllocator.For(project, release, again);
        _existing = project.Layers.Where(l => l.Id != again).SelectMany(l => l.Created).Where(c => c.EditorId.Length > 0)
            .DistinctBy(c => c.EditorId, StringComparer.Ordinal).ToDictionary(c => c.EditorId, StringComparer.Ordinal);
    }

    /// <summary>What the run made that the project lacked, in editor ID order.</summary>
    public IReadOnlyList<CreateRecord> Created => [.. _made.Values.Select(m => m.Value).Where(c => !_existing.ContainsKey(c.EditorId)).OrderBy(c => c.EditorId, StringComparer.Ordinal)];

    /// <summary>Whether the run asked for the record.</summary>
    public bool Holds(FormKey record) => _given.ContainsKey(record);

    public FormKey Make(string recordType, string editorId)
    {
        ArgumentException.ThrowIfNullOrEmpty(recordType);
        ArgumentException.ThrowIfNullOrEmpty(editorId);
        var made = _made.GetOrAdd(editorId, id => new(() => _existing.TryGetValue(id, out var had)
            ? had
            : new CreateRecord(recordType, _allocator.GetNextFormKey(id), id))).Value;
        _given.TryAdd(made.Record, 0);
        return made.RecordType == recordType
            ? made.Record
            : throw new ArgumentException($"{editorId} is a {made.RecordType}, not a {recordType}", nameof(recordType));
    }
}
