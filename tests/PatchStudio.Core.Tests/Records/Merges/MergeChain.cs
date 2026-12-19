// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records.Merges;

namespace PatchStudio.Core.Tests.Records.Merges;

/// <summary>An entry of a test chain: a form of Skyrim.esm by its ID, with a level and count.</summary>
internal sealed record E(uint Id, int Level = 1, int Count = 1)
{
    public FormKey Form => new(Base, Id);

    public static readonly ModKey Base = ModKey.FromFileName("Skyrim.esm");
}

internal static class MergeChain
{
    public static MergeVersion<E> V(string plugin, string[] masters, string[] tags, params E[] entries) =>
        new(ModKey.FromFileName(plugin), masters.Select(m => ModKey.FromFileName(m)).ToHashSet(), tags.ToHashSet(), entries);

    public static MergeVersion<E> Origin(params E[] entries) => V("Skyrim.esm", [], [], entries);
}
