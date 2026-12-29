// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>A run's output copied out of the memory its result owns.</summary>
internal static unsafe class NativeOutput
{
    public static PrevisMade Copy(Native.PvbOutput* output) => new(
        [.. Span(output->Cells, output->CellCount).ToArray().Select(Cell)], [.. Span(output->Kept, output->KeptCount).ToArray().Select(k => k.Text())],
        Span(output->State, output->StateLen).ToArray());

    private static PrevisCellRecords Cell(Native.PvbCellOut c)
    {
        IReadOnlyList<PrevisMesh>? combined = c.HasCombined == 0 ? null
            : [.. Span(c.Meshes, c.MeshCount).ToArray().Select(m => new PrevisMesh(m.Key, Span(m.Refs, m.RefCount).ToArray()))];
        IReadOnlyList<PrevisApart> apart = [.. Span(c.Apart, c.ApartCount).ToArray().Select(a => new PrevisApart(a.FormId, a.Why.Text()))];
        IReadOnlyList<uint>? physics = c.HasPhysics == 0 ? null : Span(c.Physics, c.PhysicsCount).ToArray();
        return new PrevisCellRecords(c.FormId, combined, apart, physics, c.HasTomeOf == 0 ? null : c.InTomeOf);
    }

    private static ReadOnlySpan<T> Span<T>(T* at, nuint count) where T : unmanaged => count == 0 ? [] : new ReadOnlySpan<T>(at, checked((int)count));
}
