// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.Records;

/// <summary>Copies of records out of their plugins.</summary>
public static class RecordCopy
{
    /// <summary>A record's own fields, without the records nested in it: a cell's placed references, navmeshes and landscape, a worldspace's cells.</summary>
    public static IMajorRecordGetter WithoutChildren(IMajorRecordGetter record) => KnownGames.Of(record).WithoutChildren(record);
}
