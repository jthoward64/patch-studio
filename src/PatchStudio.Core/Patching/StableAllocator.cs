// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Allocators;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Gives a record the project creates the FormKey its editor ID keeps, and others the project's lowest free IDs.</summary>
/// <param name="kept">The FormKey each editor ID keeps.</param>
/// <param name="taken">The project's IDs already in use.</param>
/// <param name="first">The lowest ID given.</param>
public sealed class StableAllocator(IReadOnlyDictionary<string, FormKey> kept, IReadOnlySet<uint> taken, uint first) : IFormKeyAllocator
{
    private readonly Lock _lock = new();
    private readonly HashSet<uint> _used = [.. taken, .. kept.Values.Select(k => k.ID)];
    private uint _next = first;

    /// <summary>For records created in the project, by hand, by a run or by a merge: an editor ID the layer run again creates keeps its FormKey there,
    /// and failing that one an export placed and no layer creates any more keeps that one; the IDs of every layer's records, enabled or not, and every ID
    /// an export placed are taken.</summary>
    /// <param name="project">The project.</param>
    /// <param name="release">Its game, which with <see cref="Project.LowerRange"/> decides the lowest ID.</param>
    /// <param name="again">The layer run again; null for anything else.</param>
    public static StableAllocator For(Project project, GameRelease release, string? again = null)
    {
        ArgumentNullException.ThrowIfNull(project);
        var created = project.Layers.SelectMany(l => l.Created).Select(c => c.Record.ID).ToHashSet();
        var kept = project.Ids.Retired(created).ToDictionary(r => r.Key, r => new FormKey(ProjectRecords.Plugin, r.Value), StringComparer.Ordinal);
        foreach (var made in project.Layers.FirstOrDefault(l => l.Id == again)?.Created.Where(c => c.EditorId.Length > 0) ?? [])
        {
            kept[made.EditorId] = made.Record;
        }
        return new(
            kept, project.Layers.Where(l => l.Id != again).SelectMany(l => l.Created).Select(c => c.Record.ID).Concat(project.Ids.Records.Keys).ToHashSet(),
            ProjectRecords.First(release, project.LowerRange));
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
