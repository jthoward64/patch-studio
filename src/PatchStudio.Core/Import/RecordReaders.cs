// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.Import;

internal static class RecordReaders
{
    public static IRecordReader For(GameRelease release) => release.ToCategory() switch
    {
        GameCategory.Skyrim => new SkyrimRecordReader(),
        GameCategory.Fallout4 => new Fallout4RecordReader(),
        var other => throw new NotSupportedException($"Unsupported game: {other}"),
    };
}
