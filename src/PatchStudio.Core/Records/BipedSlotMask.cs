// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.Records;

/// <summary>The biped slots armors and armor addons take, in each game's record shape.</summary>
public static class BipedSlotMask
{
    /// <returns>Null for a record without biped slots.</returns>
    public static IReadOnlySet<int>? Of(IMajorRecordGetter record) => KnownGames.Of(record).BipedSlotFlags(record) is { } flags ? BipedSlotFlags.Slots(flags) : null;

    /// <summary>Whether records with this Mutagen getter interface carry biped slots.</summary>
    public static bool On(Type getter) => KnownGames.All.Any(g => g.Slotted.Contains(getter));
}
