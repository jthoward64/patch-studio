// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.Records;

/// <summary>The placed reference types whose base object can be swapped: placed objects and placed NPCs.</summary>
public static class PlacedKinds
{
    public const string ObjectReference = "PlacedObject";

    public const string Npc = "PlacedNpc";

    public static IReadOnlyList<RecordKind> For(GameRelease release) => release.ToCategory() switch
    {
        GameCategory.Skyrim => [new(typeof(Mutagen.Bethesda.Skyrim.IPlacedObjectGetter), ObjectReference, null), new(typeof(Mutagen.Bethesda.Skyrim.IPlacedNpcGetter), Npc, null)],
        GameCategory.Fallout4 => [new(typeof(Mutagen.Bethesda.Fallout4.IPlacedObjectGetter), ObjectReference, null), new(typeof(Mutagen.Bethesda.Fallout4.IPlacedNpcGetter), Npc, null)],
        _ => throw new NotSupportedException($"Unsupported game: {release}"),
    };
}
