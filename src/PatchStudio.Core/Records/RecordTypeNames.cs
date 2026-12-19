// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records;

internal static class RecordTypeNames
{
    /// <returns>The name of the first of <paramref name="kinds"/> the record is, else Mutagen's own name for its type.</returns>
    public static string Of(IMajorRecordGetter record, IReadOnlyList<RecordKind> kinds) =>
        kinds.FirstOrDefault(k => k.Getter.IsInstanceOfType(record))?.Name ?? record.Registration.Name;
}
