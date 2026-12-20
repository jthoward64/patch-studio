// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>A record type whose overrides are checked for fields put back.</summary>
/// <param name="RecordType">The type, by PatchStudio's name for it.</param>
/// <param name="Class">The record's class, which a restored version is made as.</param>
/// <param name="Getter">The getter its records are read as.</param>
/// <param name="Partial">Whether a version is a partial form, which overrides none of the fields.</param>
/// <param name="Fields">The fields checked.</param>
internal sealed record RegressionKind(string RecordType, Type Class, Type Getter, Func<IMajorRecordGetter, bool> Partial, IReadOnlyList<RegressionField> Fields)
{
    public static IReadOnlyList<RegressionKind> For(GameRelease release) => release.ToCategory() switch
    {
        GameCategory.Skyrim => [CellRegressions.Skyrim(release), .. SkyrimRegressions.Kinds()],
        GameCategory.Fallout4 => [CellRegressions.Fallout4(release), .. Fallout4Regressions.Kinds(CellRegressions.Partial)],
        _ => [],
    };
}
