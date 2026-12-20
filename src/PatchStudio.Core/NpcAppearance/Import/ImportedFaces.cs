// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;

namespace PatchStudio.Core.NpcAppearance.Import;

/// <summary>The faces a tool's file chooses.</summary>
/// <param name="Tool">The tool that wrote it.</param>
/// <param name="Faces">One per NPC.</param>
public sealed record ImportedFaces(NpcChoiceTool Tool, IReadOnlyList<ImportedFace> Faces)
{
    /// <summary>The faces an EasyNPC profile or NPC2 file chooses, told apart by content; null when it is neither.</summary>
    public static ImportedFaces? Read(string path)
    {
        var text = File.ReadAllText(path);
        if (!text.TrimStart().StartsWith('{', StringComparison.Ordinal))
        {
            return Of(NpcChoiceTool.EasyNpc, EasyNpcProfile.Lines(Lines(text)));
        }
        try
        {
            using var json = JsonDocument.Parse(text);
            return json.RootElement.TryGetProperty("master", out _) ? Of(NpcChoiceTool.EasyNpc, EasyNpcProfile.Log(Lines(text))) : Of(NpcChoiceTool.Npc2, Npc2Choices.Of(json.RootElement));
        }
        catch (JsonException)
        {
            return Of(NpcChoiceTool.EasyNpc, EasyNpcProfile.Log(Lines(text)));
        }
    }

    private static string[] Lines(string text) => text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private static ImportedFaces? Of(NpcChoiceTool tool, IReadOnlyList<ImportedFace> faces) =>
        faces.Count == 0 ? null : new(tool, [.. faces.GroupBy(f => f.Npc).Select(g => g.Last())]);
}
