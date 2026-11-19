// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Games;

namespace PatchStudio.Core.Records;

/// <summary>The kind of armor or weapon a record is, as the member name of Mutagen's armor type or weapon animation type enum.</summary>
public static class ItemTypes
{
    /// <summary>Whether records with this Mutagen getter interface have a type.</summary>
    public static bool On(Type getter) => KnownGames.All.Any(g => g.Typed.Contains(getter));
}
