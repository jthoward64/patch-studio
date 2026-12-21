// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.InteropServices;
using System.Text;

namespace PatchStudio.Previsibine;

/// <summary>Native copies of a call's inputs, freed together once it returns.</summary>
internal sealed unsafe class NativeArena : IDisposable
{
    private readonly List<nint> _blocks = [];

    public Native.PvbStr Str(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        return new Native.PvbStr { Ptr = Array<byte>(bytes), Len = (nuint)bytes.Length };
    }

    /// <returns>Null for no items.</returns>
    public T* Array<T>(IReadOnlyList<T> items) where T : unmanaged
    {
        if (items.Count == 0)
        {
            return null;
        }
        var block = (T*)NativeMemory.Alloc((nuint)items.Count, (nuint)sizeof(T));
        _blocks.Add((nint)block);
        for (var i = 0; i < items.Count; i++)
        {
            block[i] = items[i];
        }
        return block;
    }

    public void Dispose()
    {
        foreach (var block in _blocks)
        {
            NativeMemory.Free((void*)block);
        }
        _blocks.Clear();
    }
}
