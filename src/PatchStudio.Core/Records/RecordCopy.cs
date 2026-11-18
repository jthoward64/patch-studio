// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Records;

/// <summary>Copies of records out of their plugins.</summary>
public static class RecordCopy
{
    /// <summary>A record's own fields, without the records nested in it: a cell's placed references, navmeshes and landscape, a worldspace's cells.</summary>
    public static IMajorRecordGetter WithoutChildren(IMajorRecordGetter record) => record switch
    {
        Skyrim.ICellGetter cell => cell.DeepCopy(SkyrimCell),
        Skyrim.IWorldspaceGetter world => world.DeepCopy(SkyrimWorldspace),
        Fallout4.ICellGetter cell => cell.DeepCopy(Fallout4Cell),
        Fallout4.IWorldspaceGetter world => world.DeepCopy(Fallout4Worldspace),
        _ => record.DeepCopy(),
    };

    // a null sub-mask copies the child; onOverall false leaves it null
    private static readonly Skyrim.Cell.TranslationMask SkyrimCell = new(defaultOn: true)
    {
        Persistent = false,
        Temporary = false,
        NavigationMeshes = new(false, false),
        Landscape = new(false, false),
    };

    private static readonly Skyrim.Worldspace.TranslationMask SkyrimWorldspace = new(defaultOn: true)
    {
        TopCell = new(false, false),
        SubCells = new(false, false),
    };

    private static readonly Fallout4.Cell.TranslationMask Fallout4Cell = new(defaultOn: true)
    {
        Persistent = false,
        Temporary = false,
        NavigationMeshes = new(false, false),
        Landscape = new(false, false),
    };

    private static readonly Fallout4.Worldspace.TranslationMask Fallout4Worldspace = new(defaultOn: true)
    {
        TopCell = new(false, false),
        SubCells = new(false, false),
    };
}
