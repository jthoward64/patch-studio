// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.Import;

internal static class RecordReaders
{
    /// <summary>The reader for the game a record is from.</summary>
    public static IRecordReader Of(IMajorRecordGetter record) => KnownGames.Of(record).Reader;

    public static IRecordReader For(GameRelease release) => KnownGames.For(release).Reader;
}
