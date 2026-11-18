// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Import;

internal static class RecordReaders
{
    /// <summary>The reader for the game a record is from.</summary>
    public static IRecordReader Of(IMajorRecordGetter record) => record switch
    {
        ISkyrimMajorRecordGetter => Skyrim,
        IFallout4MajorRecordGetter => Fallout4,
        _ => throw new NotSupportedException($"Unsupported record: {record.GetType().Name}"),
    };

    private static readonly SkyrimRecordReader Skyrim = new();
    private static readonly Fallout4RecordReader Fallout4 = new();

    public static IRecordReader For(GameRelease release) => release.ToCategory() switch
    {
        GameCategory.Skyrim => new SkyrimRecordReader(),
        GameCategory.Fallout4 => new Fallout4RecordReader(),
        var other => throw new NotSupportedException($"Unsupported game: {other}"),
    };
}
