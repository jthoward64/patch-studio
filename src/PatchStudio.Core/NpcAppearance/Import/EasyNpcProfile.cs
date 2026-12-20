// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.Json;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists.ModManagers;

namespace PatchStudio.Core.NpcAppearance.Import;

/// <summary>EasyNPC's profile: its exported lines, or its autosave log of changes.</summary>
internal static class EasyNpcProfile
{
    /// <summary>Exported lines of <c>Base.esm#ID=DefaultPlugin|FacePlugin|FaceMod</c>.</summary>
    public static IReadOnlyList<ImportedFace> Lines(IEnumerable<string> lines) =>
    [
        .. lines.Select(line =>
        {
            var (key, values) = line.IndexOf('=', StringComparison.Ordinal) is var at and > 0 ? (line[..at], line[(at + 1)..].Split('|')) : (line, []);
            var hash = key.IndexOf('#', StringComparison.Ordinal);
            return hash > 0 && values.Length > 1 && Npc(key[..hash], key[(hash + 1)..]) is { } npc ? Face(npc, values[0], values[1], values.ElementAtOrDefault(2)) : null;
        }).OfType<ImportedFace>(),
    ];

    /// <summary>The autosave's JSON lines, each one field's change; the last change to each wins.</summary>
    public static IReadOnlyList<ImportedFace> Log(IEnumerable<string> lines)
    {
        var fields = new Dictionary<FormKey, Dictionary<string, string?>>();
        foreach (var line in lines)
        {
            try
            {
                using var json = JsonDocument.Parse(line);
                var e = json.RootElement;
                if (e.ValueKind == JsonValueKind.Object && Npc(e.Text("master"), e.Text("id")) is { } npc && e.Text("field") is { } field)
                {
                    (fields.TryGetValue(npc, out var of) ? of : fields[npc] = [])[field] = e.Text("newValue");
                }
            }
            catch (JsonException)
            {
            }
        }
        return
        [
            .. fields.Select(f => Face(f.Key, f.Value.GetValueOrDefault("DefaultPlugin"), f.Value.GetValueOrDefault("FacePlugin"), f.Value.GetValueOrDefault("FaceMod")))
                .OfType<ImportedFace>(),
        ];
    }

    private static FormKey? Npc(string? plugin, string? id) =>
        Plugin(plugin) is { } master && uint.TryParse(id, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var local) ? new FormKey(master, local) : null;

    private static ModKey? Plugin(string? name) => !string.IsNullOrWhiteSpace(name) && ModKey.TryFromFileName(name.Trim(), out var key) ? (ModKey?)key : null;

    private static ImportedFace? Face(FormKey npc, string? defaultPlugin, string? facePlugin, string? faceMod) =>
        Plugin(facePlugin) is { } face ? new ImportedFace(npc, null, [face], ModName(faceMod) is { } mod ? [mod] : [], Plugin(defaultPlugin)) : null;

    // written as "::<id>//<name>", or a bare name
    private static string? ModName(string? key) =>
        string.IsNullOrWhiteSpace(key) ? null
        : key.StartsWith("::", StringComparison.Ordinal) && key.IndexOf("//", StringComparison.Ordinal) is var at and > 0 ? NonEmpty(key[(at + 2)..])
        : key.Trim();

    private static string? NonEmpty(string text) => text.Trim() is { Length: > 0 } t ? t : null;
}
