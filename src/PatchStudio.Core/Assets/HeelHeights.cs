// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Mutagen.Bethesda.Plugins;
using NiflySharp;
using NiflySharp.Blocks;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Fallout4 = Mutagen.Bethesda.Fallout4;

namespace PatchStudio.Core.Assets;

/// <summary>How far a heels framework raises whoever wears a mesh, wherever mods record it.</summary>
/// <remarks>
/// RaceMenu reads a mesh's <c>HH_OFFSET</c> float, or the root node's lift in its <c>SDTA</c> string. Fallout 4's High
/// Heels System reads, first found: a <c>.txt</c> beside the mesh, one of the mesh's name in <c>F4SE/Plugins/HHS</c>,
/// that folder's json, and the mesh's <c>HHS</c> float; each text holds a line <c>Height=</c>.
/// </remarks>
/// <param name="session">The project, for its data folder and records.</param>
public sealed class HeelHeights(ProjectSession session)
{
    private const string HhsFolder = "F4SE/Plugins/HHS";
    private readonly ConcurrentDictionary<string, float?> _meshes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lazy<IReadOnlyDictionary<string, float>> _json = new(() => Json(session));

    /// <summary>The most any of the meshes is raised by.</summary>
    /// <param name="files">An armor's meshes for one wearer.</param>
    /// <returns>Null when no framework raises any of them.</returns>
    public float? Of(IEnumerable<ModelFile> files) => files.Max(f => _meshes.GetOrAdd(Normalize(f.Path), Of));

    private float? Of(string mesh) =>
        Text(BesideText(mesh)) ?? Text(FolderText(mesh)) ?? (_json.Value.TryGetValue(mesh, out var json) ? json : (float?)null) ?? FromNif(mesh);

    /// <summary>The data files <see cref="Of(IEnumerable{ModelFile})"/> reads for the meshes, present or not, besides the folder's json.</summary>
    /// <param name="files">An armor's meshes for one wearer.</param>
    public static IEnumerable<string> Inputs(IEnumerable<ModelFile> files) =>
        files.Select(f => Normalize(f.Path)).SelectMany(mesh => new[] { BesideText(mesh), FolderText(mesh), mesh });

    /// <summary>The heights the High Heels System's json gives, by mesh, one <c>mesh=height</c> line each in order of mesh.</summary>
    public string JsonText() =>
        string.Join("\n", _json.Value.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase).Select(p => $"{p.Key}={BitConverter.SingleToInt32Bits(p.Value):x}"));

    private static string BesideText(string mesh) => Path.ChangeExtension(mesh, ".txt");

    private static string FolderText(string mesh) => $"{HhsFolder}/{Path.GetFileNameWithoutExtension(mesh)}.txt";

    private float? Text(string path)
    {
        using var stream = session.Modlist.ReadFile(path);
        if (stream is null)
        {
            return null;
        }
        using var reader = new StreamReader(stream);
        return Height(reader.ReadToEnd());
    }

    /// <summary>The value of a <c>Height=</c> line, its key in any case and the number in invariant form.</summary>
    /// <param name="text">A High Heels System text file.</param>
    public static float? Height(string text) =>
        text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] is not (';' or '#'))
            .Select(l => l.Split('=', 2)).Where(p => p.Length == 2 && string.Equals(p[0].Trim(), "Height", StringComparison.OrdinalIgnoreCase))
            .Select(p => float.TryParse(p[1].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var h) ? h : (float?)null)
            .FirstOrDefault();

    private float? FromNif(string mesh)
    {
        try
        {
            return NifCache.Use(session.Modlist, mesh, Lift);
        }
        catch (ProblemException e) when (e.Problem is UnreadableFile)
        {
            return null;
        }
    }

    /// <summary>The lift a mesh's own extra data asks for: RaceMenu's and the High Heels System's floats, or RaceMenu's root node offset.</summary>
    /// <param name="file">The mesh.</param>
    public static float? Lift(NifFile file) =>
        file.Blocks.OfType<NiFloatExtraData>().Where(e => e.Name?.String is "HH_OFFSET" or "HHS").Select(e => (float?)e.FloatData).FirstOrDefault()
        ?? file.Blocks.OfType<NiStringExtraData>().Where(e => e.Name?.String == "SDTA").Select(e => RootOffset(e.StringData?.String)).FirstOrDefault(h => h is not null);

    // [{"name":"NPC","pos":[0,0,h]}]: how far the transform moves the root node up
    private static float? RootOffset(string? json)
    {
        try
        {
            using var document = JsonDocument.Parse(json ?? "");
            return document.RootElement.ValueKind != JsonValueKind.Array ? null : document.RootElement.EnumerateArray()
                .Where(e => e.ValueKind == JsonValueKind.Object && e.TryGetProperty("name", out var name) && AsText(name) == "NPC" && e.TryGetProperty("pos", out var pos) && pos.ValueKind == JsonValueKind.Array && pos.GetArrayLength() == 3)
                .Select(e => e.GetProperty("pos")[2] is { ValueKind: JsonValueKind.Number } up ? (float?)up.GetSingle() : null)
                .FirstOrDefault();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // a group of mesh paths, or of form IDs in the plugin the group is named for, each the addon whose model is raised
    private static Dictionary<string, float> Json(ProjectSession session)
    {
        var heights = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in session.Modlist.FilesUnder(HhsFolder, nested: false).Where(p => p.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && session.Modlist.IsLoose(p)))
        {
            Load(session, path, heights);
        }
        return heights;
    }

    private static void Load(ProjectSession session, string path, Dictionary<string, float> heights)
    {
        using var stream = session.Modlist.ReadFile(path);
        if (stream is null)
        {
            return;
        }
        try
        {
            using var document = JsonDocument.Parse(stream, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return;
            }
            foreach (var group in document.RootElement.EnumerateObject().Where(g => g.Value.ValueKind == JsonValueKind.Array))
            {
                foreach (var entry in group.Value.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object))
                {
                    if (Value(entry) is not { } height)
                    {
                        continue;
                    }
                    if (entry.TryGetProperty("key", out var key) && AsText(key) is { Length: > 0 } mesh)
                    {
                        heights[Normalize(mesh)] = height;
                    }
                    else if (entry.TryGetProperty("formid", out var id) && Models(session, group.Name, id, entry) is { } models)
                    {
                        foreach (var model in models)
                        {
                            heights[Normalize(model)] = height;
                        }
                    }
                }
            }
        }
        catch (JsonException)
        {
        }
    }

    // gender 0 the male model, 1 the female, 2 both; 3, an object modification's, is not read
    private static IEnumerable<string>? Models(ProjectSession session, string plugin, JsonElement id, JsonElement entry)
    {
        var raw = id.ValueKind == JsonValueKind.Number && id.TryGetUInt32(out var number) ? number.ToString("X", CultureInfo.InvariantCulture) : AsText(id);
        if (!ModKey.TryFromFileName(plugin, out var mod) || !uint.TryParse(raw, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var local))
        {
            return null;
        }
        var gender = entry.TryGetProperty("gender", out var g) && g.ValueKind == JsonValueKind.Number && g.TryGetInt32(out var given) ? given : 1;
        var key = new FormKey(mod, local & 0xFFFFFF);
        IReadOnlyList<RecordKind> kinds = session.Records.FindKind("ArmorAddon") is { } kind ? [kind] : [];
        return session.Records.ResolveAmong([key], kinds).GetValueOrDefault(key)?.Record is Fallout4.IArmorAddonGetter addon
            ? new[] { gender is 0 or 2 ? addon.WorldModel?.Male?.File?.GivenPath : null, gender is 1 or 2 ? addon.WorldModel?.Female?.File?.GivenPath : null }.OfType<string>()
            : null;
    }

    private static string? AsText(JsonElement value) => value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static float? Value(JsonElement entry) =>
        !entry.TryGetProperty("value", out var value) ? null
        : value.ValueKind == JsonValueKind.Number ? (float)value.GetDouble()
        : value.ValueKind == JsonValueKind.String && float.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var h) ? h
        : null;

    // as the High Heels System keys meshes: under Meshes, a leading Data dropped
    private static string Normalize(string path)
    {
        var normalized = path.Replace('\\', '/').Trim().TrimStart('/');
        return normalized.StartsWith("meshes/", StringComparison.OrdinalIgnoreCase) ? normalized
            : normalized.StartsWith("data/", StringComparison.OrdinalIgnoreCase) ? normalized["data/".Length..]
            : "Meshes/" + normalized;
    }
}
