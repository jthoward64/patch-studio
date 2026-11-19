// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.Records;

/// <summary>The placed reference types whose base object can be swapped: placed objects and placed NPCs.</summary>
public static class PlacedKinds
{
    public const string ObjectReference = "PlacedObject";

    public const string Npc = "PlacedNpc";

    public static IReadOnlyList<RecordKind> For(GameRelease release) => KnownGames.For(release).PlacedReferenceKinds;
}
