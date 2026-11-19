// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.Export;

internal static class RecordMutators
{
    public static IRecordMutator For(GameRelease release) => KnownGames.For(release).Mutator;
}
