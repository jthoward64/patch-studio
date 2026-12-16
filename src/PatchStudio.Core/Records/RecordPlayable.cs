// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.Records;

/// <summary>Whether records are flagged playable, in each game's record shape.</summary>
public static class RecordPlayable
{
    /// <returns>Null for a record without the flag.</returns>
    public static bool? Of(IMajorRecordGetter record) => KnownGames.Of(record).Playable(record);

    /// <summary>Whether records with this Mutagen getter interface are flagged playable or not.</summary>
    public static bool On(Type getter) => KnownGames.All.Any(g => g.PlayableFlagged.Contains(getter));
}
