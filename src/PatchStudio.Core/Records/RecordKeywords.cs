// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.Records;

internal static class RecordKeywords
{
    /// <summary>Whether records with this Mutagen getter interface carry keywords, a Fallout 4 object mod's being those its properties add.</summary>
    public static bool Carried(Type getter) => getter.IsAssignableTo(typeof(IKeywordedGetter)) || Games.Fallout4.ObjectModKeywords.On(getter);

    /// <returns>A record's keywords, a Fallout 4 object mod's those its properties add; null for a record type without keywords.</returns>
    public static IReadOnlySet<FormKey>? Of(IMajorRecordGetter record) =>
        record is IKeywordedGetter keyworded ? keyworded.Keywords?.Select(k => k.FormKey).ToHashSet() ?? [] : KnownGames.Of(record).PropertyKeywords(record);
}
