// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Hhs;

/// <summary>A height HHS gives a mesh, and the file it reads it from.</summary>
/// <param name="Value">How far it raises the wearer; 0 for none.</param>
/// <param name="Source">The file, and the line for a JSON entry; the mesh itself for its extra data.</param>
internal sealed record HhsHeight(double Value, RuleSource Source)
{
    /// <summary>A height as HHS holds it, a float, as the shortest number that reads back as that float.</summary>
    public static double Of(float height) => double.Parse(height.ToString("R", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
}

/// <summary>
/// The heights HHS 1.9.1 gives meshes (cache.cpp Map::Find): an entry of a JSON file in <see cref="HhsFramework.Folder"/>, read first as the
/// game starts, the first for a mesh holding it even at 0; else the mesh's <c>HHS</c> float extra data; else a <c>Height=</c> in a <c>.txt</c>
/// beside the mesh, then in one of the mesh's file name in the folder (text.cpp). Each source is read only when its setting allows it.
/// </summary>
internal sealed partial class HhsHeights
{
    private readonly IModlistContext _modlist;
    private readonly HhsSettings _settings;
    private readonly ProblemLog _problems = new();
    // by HhsPaths.Key
    private readonly Dictionary<string, HhsHeight> _json = [with(StringComparer.Ordinal)];
    private readonly ConcurrentDictionary<string, HhsHeight?> _meshes = new(StringComparer.Ordinal);

    public HhsHeights(IModlistContext modlist)
    {
        (_modlist, _settings) = (modlist, HhsSettings.Read(modlist));
        if (_settings.Json)
        {
            ReadJson();
        }
    }

    public IReadOnlyList<string> Problems => _problems.Lines;

    public IReadOnlySet<string> ProblemFiles => _problems.Files;

    /// <summary>The height HHS gives a mesh; null when it gives none.</summary>
    /// <param name="mesh">The mesh as a record's model names it, relative to <c>Meshes</c> or the data folder.</param>
    public HhsHeight? Of(string mesh) => _meshes.GetOrAdd(HhsPaths.Key(mesh), (_, model) => Find(model), mesh) is { Value: not 0 } height ? height : null;

    /// <summary>Whether a <c>.txt</c> beside the mesh would decide its height, no JSON entry or extra data deciding it first; one at 0 does not where
    /// the folder has one of the mesh's name, read next.</summary>
    /// <param name="mesh">The mesh, as for <see cref="Of"/>.</param>
    /// <param name="height">The height the <c>.txt</c> would hold.</param>
    public bool TextDecides(string mesh, double height) =>
        _settings.Text && (height != 0 || Text(HhsPaths.Named(HhsPaths.Mesh(mesh))) is null) && !_json.ContainsKey(HhsPaths.Key(mesh)) && (!_settings.ExtraData || _modlist.MeshFloat(HhsPaths.Mesh(mesh), "HHS") is null or 0);

    private HhsHeight? Find(string mesh)
    {
        if (_json.TryGetValue(HhsPaths.Key(mesh), out var json))
        {
            return json;
        }
        var path = HhsPaths.Mesh(mesh);
        if (_settings.ExtraData && _modlist.MeshFloat(path, "HHS") is { } lift and not 0)
        {
            return new HhsHeight(HhsHeight.Of(lift), new RuleSource(path, 1));
        }
        return _settings.Text ? Text(HhsPaths.Beside(path)) ?? Text(HhsPaths.Named(path)) : null;
    }

    private HhsHeight? Text(string path)
    {
        using var stream = _modlist.OpenFile(path);
        if (stream is null)
        {
            return null;
        }
        using var reader = new StreamReader(stream);
        var text = reader.ReadToEnd();
        var match = HeightLine().Match(text);
        return match.Success && float.TryParse(match.Groups[1].Value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var height)
            && height != 0
            ? new HhsHeight(HhsHeight.Of(height), new RuleSource(path, 1 + text.AsSpan(0, match.Index).Count('\n')))
            : null;
    }

    // text.cpp Parser, searched anywhere in the file
    [GeneratedRegex(@"height\s*=\s*(-?(?:\d*\.\d+|\d+))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HeightLine();

    // jsonparser.cpp EnumFiles and HeightFile: each group an array of entries naming a mesh by key, or an armor addon of the group's plugin by form ID
    // and gender; files in name order
    private void ReadJson()
    {
        var files = _modlist.FilesUnder(HhsFramework.Folder, nested: false).Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            .Order(Comparer<string>.Create((a, b) => string.CompareOrdinal(Contract.Rules.AsciiText.Lower(a), Contract.Rules.AsciiText.Lower(b))));
        foreach (var file in files)
        {
            using var stream = _modlist.OpenFile(file);
            if (stream is null)
            {
                continue;
            }
            try
            {
                using var document = Jsoncpp.Parse(stream);
                foreach (var (group, entries) in Jsoncpp.Members(document.RootElement).Where(m => m.Value.ValueKind == JsonValueKind.Array))
                {
                    foreach (var (entry, index) in entries.EnumerateArray().Select((e, i) => (e, i)).Where(e => e.e.ValueKind == JsonValueKind.Object))
                    {
                        Entry(file, group, entry, index);
                    }
                }
            }
            catch (JsonException)
            {
                _problems.Add(Strings.ProblemJson, file);
            }
        }
    }

    private void Entry(string file, string group, JsonElement entry, int index)
    {
        var source = new RuleSource($"{file}#{group}", index + 1);
        if (Value(entry) is not { } value)
        {
            _problems.Add(Strings.ProblemJsonValue, source.ToString());
            return;
        }
        if (entry.TryGetProperty("key", out var key) && key.ValueKind == JsonValueKind.String && key.GetString() is { Length: > 0 } mesh)
        {
            _json.TryAdd(HhsPaths.Key(mesh), new HhsHeight(value, source));
            return;
        }
        var gender = entry.TryGetProperty("gender", out var g) && g.ValueKind == JsonValueKind.Number && g.TryGetInt32(out var number) ? number : 0;
        if (gender == 3)
        {
            _problems.Add(Strings.ProblemObjectMod, source.ToString());
            return;
        }
        if (Addon(group, entry) is not { } addon)
        {
            return;
        }
        foreach (var model in new[] { gender is 0 or 2 ? addon.WorldModel?.Male?.File?.GivenPath : null, gender is 1 or 2 ? addon.WorldModel?.Female?.File?.GivenPath : null }.OfType<string>())
        {
            _json.TryAdd(HhsPaths.Key(model), new HhsHeight(value, source));
        }
    }

    // jsoncpp asFloat: a number as it is, null as 0, a boolean as 0 or 1; it throws on text, which HHS does not catch
    private static double? Value(JsonElement entry) =>
        !entry.TryGetProperty("value", out var value) ? 0
        : value.ValueKind switch
        {
            JsonValueKind.Number => HhsHeight.Of((float)value.GetDouble()),
            JsonValueKind.Null => 0,
            JsonValueKind.True => 1,
            JsonValueKind.False => 0,
            _ => null,
        };

    // GetFormIDByModName: the hexadecimal form ID read by a stream, its plugin's index put over it; a light plugin's gets no FE, and an ID already
    // holding an index keeps it under the plugin's, so HHS finds neither
    private IArmorAddonGetter? Addon(string plugin, JsonElement entry)
    {
        var text = entry.TryGetProperty("formid", out var id) ? id.ValueKind == JsonValueKind.String ? id.GetString() : id.ValueKind == JsonValueKind.Number ? id.GetRawText() : null : null;
        if (text is null || _modlist.ActivePlugin(plugin) is not { Type: not ModType.Light } mod || CNumbers.Stoul(text.TrimStart(), 16) is not { Value: { } local and <= 0xFFFFFF })
        {
            return null;
        }
        return _modlist.Record(new FormKey(mod, (uint)local), "ArmorAddon")?.Record as IArmorAddonGetter;
    }

    /// <summary>The heights of meshes the files in <see cref="HhsFramework.Folder"/> decide, each with its file; what an entry or extra data read
    /// before a file decides is not among them.</summary>
    /// <param name="meshes">The meshes to look for.</param>
    public IEnumerable<(string Mesh, HhsHeight Height)> FromFolder(IEnumerable<string> meshes) =>
        meshes.DistinctBy(HhsPaths.Key, StringComparer.Ordinal)
            .Select(m => (Mesh: m, Height: Of(m)))
            .Where(m => m.Height is { } h && h.Source.Path.StartsWith(HhsFramework.Folder + "/", StringComparison.OrdinalIgnoreCase))
            .Select(m => (m.Mesh, m.Height!));

    /// <summary>The mesh names the folder's <c>.txt</c> files are named for, and its JSON entries' meshes; empty when the folder holds none.</summary>
    public IReadOnlySet<string> FolderNames => field ??= _modlist.FilesUnder(HhsFramework.Folder, nested: false)
        .Where(f => f.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)).Select(Path.GetFileNameWithoutExtension).OfType<string>()
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>The meshes JSON entries name, as <see cref="HhsPaths.Key"/> gives them.</summary>
    public IEnumerable<string> JsonMeshes => _json.Keys;
}
