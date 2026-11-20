// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.Resources;

internal static class NewRecordText
{
    /// <returns>What making a record of the type is called, such as "New Outfit"; null for a type a project does not create.</returns>
    public static string? Of(RecordKind kind) => kind.Name switch
    {
        "Location" => Strings.NewRecordKindLocation,
        "Outfit" => Strings.NewRecordKindOutfit,
        "LeveledItem" => Strings.NewRecordKindLeveledItem,
        "Keyword" => Strings.NewRecordKindKeyword,
        "FormList" => Strings.NewRecordKindFormList,
        _ => null,
    };
}
