// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.Export;

internal static class RecordMutators
{
    public static IRecordMutator For(GameRelease release) => release.ToCategory() switch
    {
        GameCategory.Skyrim => new SkyrimRecordMutator(),
        GameCategory.Fallout4 => new Fallout4RecordMutator(),
        var other => throw new NotSupportedException($"Unsupported game: {other}"),
    };
}
