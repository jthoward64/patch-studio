// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Allocators;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Gives a record a run creates the FormKey the last run gave the record of its editor ID, and others the project's next free IDs.</summary>
/// <param name="kept">The FormKey each editor ID had in the last run.</param>
/// <param name="taken">The project's IDs already in use.</param>
public sealed class StableAllocator(IReadOnlyDictionary<string, FormKey> kept, IReadOnlySet<uint> taken) : IFormKeyAllocator
{
    private readonly Lock _lock = new();
    private readonly HashSet<uint> _used = [.. taken, .. kept.Values.Select(k => k.ID)];
    private uint _next = ProjectRecords.FirstId;

    /// <summary>For a run into a layer: the records it created keep their FormKeys; those of other layers and any ID the project has exported are taken.</summary>
    /// <param name="project">The project.</param>
    /// <param name="again">The layer run again; null for a first run.</param>
    public static StableAllocator For(Project project, string? again)
    {
        ArgumentNullException.ThrowIfNull(project);
        var kept = project.Layers.FirstOrDefault(l => l.Id == again)?.Created.Where(c => c.EditorId.Length > 0).ToDictionary(c => c.EditorId, c => c.Record, StringComparer.Ordinal)
            ?? [];
        return new(kept, project.Layers.Where(l => l.Id != again).SelectMany(l => l.Created).Select(c => c.Record.ID).Concat(project.Ids.Records.Keys).ToHashSet());
    }

    public FormKey GetNextFormKey() => GetNextFormKey(null);

    public FormKey GetNextFormKey(string? editorID)
    {
        if (editorID is not null && kept.TryGetValue(editorID, out var again))
        {
            return again;
        }
        lock (_lock)
        {
            while (_used.Contains(_next))
            {
                _next++;
            }
            _used.Add(_next);
            return new FormKey(ProjectRecords.Plugin, _next);
        }
    }
}
