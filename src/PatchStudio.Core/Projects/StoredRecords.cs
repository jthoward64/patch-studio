// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.RecordFiles.Fallout4;
using PatchStudio.RecordFiles.Skyrim;

namespace PatchStudio.Core.Projects;

/// <summary>Records a generated layer stores, as YAML, a file per record, in a folder of the game's own serializer.</summary>
internal static class StoredRecords
{
    private const string Data = "RecordData.yaml";

    /// <summary>Writes the records, all of one game, into the folder, which must not exist yet.</summary>
    public static void Write(IReadOnlyList<IMajorRecordGetter> records, string folder)
    {
        if (records is [ISkyrimMajorRecordGetter, ..])
        {
            SkyrimRecordFiles.Write(GameRelease.SkyrimSE, records, folder);
        }
        else if (records is [IFallout4MajorRecordGetter, ..])
        {
            Fallout4RecordFiles.Write(GameRelease.Fallout4, records, folder);
        }
    }

    /// <summary>The records a folder holds, as <see cref="Write"/> wrote them; none when it holds none.</summary>
    public static IReadOnlyList<IMajorRecordGetter> Read(string folder)
    {
        var data = Path.Combine(folder, Data);
        if (!File.Exists(data))
        {
            return [];
        }
        var release = File.ReadLines(data).Select(l => l.Split(':', 2)).FirstOrDefault(p => p is ["GameRelease", _])?[1].Trim();
        return Enum.TryParse<GameRelease>(release, out var game) && game.ToCategory() == GameCategory.Fallout4 ? Fallout4RecordFiles.Read(folder) : SkyrimRecordFiles.Read(folder);
    }
}
