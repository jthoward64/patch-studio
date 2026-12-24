// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.Core.Games;

internal static class NpcFields
{
    /// <summary>The named fields, then each other top-level field of the NPC class, off.</summary>
    public static IReadOnlyList<CopiedField> Table(Type npcClass, params CopiedField[] named) =>
    [
        .. named,
        .. FieldCopy.Names(npcClass).Where(n => n != "EditorID" && !named.Any(f => f.Name == n)).Select(n => new CopiedField(n, On: false)),
    ];

    /// <summary>The folder every FaceGen mesh is under, in either game.</summary>
    public const string FaceGenMeshes = "meshes/actors/character/facegendata/facegeom";

    /// <summary>A FaceGen file's folder and name part for an NPC: its defining plugin and its eight-digit local ID.</summary>
    public static (string Plugin, string Id) FaceGenParts(Mutagen.Bethesda.Plugins.FormKey npc) => (npc.ModKey.FileName.String, npc.ID.ToString("X8", System.Globalization.CultureInfo.InvariantCulture));
}
