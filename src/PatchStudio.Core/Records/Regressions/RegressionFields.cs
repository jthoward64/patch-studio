// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>The fields a game's regression scan can report, by Mutagen's name for each.</summary>
public static class RegressionFields
{
    public static IReadOnlySet<string> Of(GameRelease release) => RegressionKind.For(release).SelectMany(k => k.Fields).Select(f => f.Field.Name).ToHashSet(StringComparer.Ordinal);
}
