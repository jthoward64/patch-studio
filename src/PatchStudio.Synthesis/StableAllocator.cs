// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Allocators;
using PatchStudio.Core.Patching;

namespace PatchStudio.Synthesis;

/// <summary>Gives a record a patcher creates the FormKey the last run gave the record of its editor ID, and others the project's next free IDs.</summary>
/// <param name="kept">The FormKey each editor ID had in the last run.</param>
/// <param name="taken">The project's IDs already in use.</param>
internal sealed class StableAllocator(IReadOnlyDictionary<string, FormKey> kept, IReadOnlySet<uint> taken) : IFormKeyAllocator
{
    private readonly Lock _lock = new();
    private readonly HashSet<uint> _used = [.. taken, .. kept.Values.Select(k => k.ID)];
    private uint _next = ProjectRecords.FirstId;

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
