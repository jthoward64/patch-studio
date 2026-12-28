// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Serialization.Yaml;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.RecordFiles.Skyrim;

/// <summary>Records as YAML, a file each in a folder, read back as they were written.</summary>
public static class SkyrimRecordFiles
{
    private static readonly ModKey Holder = ModKey.FromFileName("PatchStudioRecords.esp");

    /// <summary>Writes the records into the folder, which must not exist yet.</summary>
    /// <param name="release">The game release the records are of.</param>
    /// <param name="records">The records, of any plugins.</param>
    /// <param name="folder">Where to write them.</param>
    public static void Write(GameRelease release, IEnumerable<IMajorRecordGetter> records, string folder)
    {
        var mod = new SkyrimMod(Holder, release.ToSkyrimRelease());
        var cells = new CellSubBlock();
        foreach (var record in records)
        {
            if (record is ICellGetter cell)
            {
                cells.Cells.Add(cell.DeepCopy());
                continue;
            }
            mod.GetTopLevelGroup(record.Registration.GetterType).AddUntyped(record.DeepCopy());
        }
        if (cells.Cells.Count > 0)
        {
            mod.Cells.Records.Add(new CellBlock { SubBlocks = [cells] });
        }
        MutagenYamlConverter.Instance.Serialize(mod, folder).GetAwaiter().GetResult();
    }

    /// <summary>The records a folder holds, as <see cref="Write"/> wrote them.</summary>
    public static IReadOnlyList<IMajorRecordGetter> Read(string folder)
    {
        var mod = (ISkyrimModGetter)MutagenYamlConverter.Instance.Deserialize(folder).GetAwaiter().GetResult();
        return [.. mod.EnumerateMajorRecords()];
    }
}
