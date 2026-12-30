// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Core.Projects;

namespace PatchStudio.Resources;

/// <summary>The words for a kind of derived layer.</summary>
/// <param name="Name">A new layer's name.</param>
/// <param name="Building">What a build says while it runs.</param>
/// <param name="Detail">A built layer's state: when it was built, then how many records it holds.</param>
/// <param name="Preview">What it would make of a record, while the project has no such layer.</param>
internal sealed record DerivedLayerTexts(string Name, string Building, CompositeFormat Detail, string Preview)
{
    public static DerivedLayerTexts For(DerivedLayer kind) => kind switch
    {
        DerivedLayer.MergedLists => new(Strings.MergedListsName, Strings.MergedListsBuilding, Formats.MergedListsDetail, Strings.CompareMergePreview),
        DerivedLayer.RestoredFields => new(Strings.RestoredFieldsName, Strings.RestoredFieldsBuilding, Formats.RestoredFieldsDetail, Strings.CompareRestorePreview),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}
