// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.OutfitKeywordTagger;

/// <summary>Outfit Keyword Tagger's <c>Edits.json</c>: keywords added to and removed from armors, by key.</summary>
internal static class EditsFile
{
    public const string Path = "SKSE/Plugins/OutfitKeywordTagger/Edits.json";
    private const string Backup = Path + ".bak";
    private const string RuntimePrefix = "*|";

    /// <summary>The installed file's root, or its backup when the file cannot be read, as OKT loads it; null when neither is.</summary>
    public static JsonObject? Read(IModlistContext modlist) => Parse(modlist, Path) ?? Parse(modlist, Backup);

    /// <summary>An armor or keyword key as OKT spells it: <c>Plugin|0xID</c>.</summary>
    public static string Key(FormKey form) => $"{form.ModKey.FileName}|0x{form.ID.ToString("X", CultureInfo.InvariantCulture)}";

    /// <summary>A keyword reference as OKT writes it; a keyword no plugin defines is <c>*|EditorID</c>.</summary>
    public static string Key(KeywordRef keyword) => keyword switch
    {
        KeywordForm form => Key(form.FormKey),
        RuntimeKeyword runtime => RuntimePrefix + runtime.EditorId,
        _ => throw new System.Diagnostics.UnreachableException(),
    };

    /// <summary>The form a key names, split at its last bar as OKT splits it.</summary>
    public static FormKey? Form(string key)
    {
        var bar = key.AsSpan().LastIndexOf('|');
        return bar > 0
            && uint.TryParse(key[(bar + 1)..].Replace("0x", "", StringComparison.OrdinalIgnoreCase), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var id)
            && ModKey.TryFromNameAndExtension(key[..bar]) is { } plugin
                ? new FormKey(plugin, id)
                : null;
    }

    /// <summary>The keyword a key names: a loaded one, or for <c>*|EditorID</c> one by editor ID, made by the export when none is loaded.</summary>
    /// <returns>Null for a form that is no keyword loaded.</returns>
    public static KeywordRef? Keyword(string key, IModlistContext modlist) =>
        key.StartsWith(RuntimePrefix, StringComparison.Ordinal)
            ? modlist.FindKeyword(key[RuntimePrefix.Length..]) is { } loaded ? new KeywordForm(loaded) : new RuntimeKeyword(key[RuntimePrefix.Length..])
            : Form(key) is { } form && modlist.KeywordEditorId(form) is not null ? new KeywordForm(form) : null;

    public static IEnumerable<string> Strings(JsonNode? list) =>
        list is JsonArray array ? array.Select(n => n?.GetValueKind() == JsonValueKind.String ? n.GetValue<string>() : null).OfType<string>() : [];

    private static JsonObject? Parse(IModlistContext modlist, string path)
    {
        using var stream = modlist.OpenFile(path);
        if (stream is null)
        {
            return null;
        }
        try
        {
            return JsonNode.Parse(stream) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
