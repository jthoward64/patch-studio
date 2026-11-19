// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using System.Text.Json.Nodes;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.OutfitKeywordTagger;

/// <summary>Writes armor keyword changes into Outfit Keyword Tagger's <c>Edits.json</c>, merged with the installed one.</summary>
internal sealed class EditsWriter(IModlistContext modlist) : IWriter
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    public WriterInfo Info { get; } = new("okt", "Outfit Keyword Tagger", Strings.WriterDescription, OneFile: true);

    public bool CanExpress(Edit edit, IRecordContext target) =>
        target.RecordType == "Armor" && edit.Change is AddKeyword or RemoveKeyword;

    public WriteResult Write(WriteRequest request)
    {
        JsonObject root;
        try
        {
            root = EditsFile.Read(modlist) ?? [];
        }
        catch (JsonException)
        {
            return new WriteResult([], [new PatcherText(Strings.UnreadableNotWritten)]);
        }
        var existing = (root["armors"] as JsonObject)?.Count ?? 0;
        var armors = root["armors"] as JsonObject ?? [];
        root["version"] = 1;
        root["armors"] = armors;
        foreach (var edits in request.Edits.GroupBy(e => e.Target))
        {
            var key = EditsFile.Key(edits.Key);
            var entry = armors[key] as JsonObject ?? [];
            var add = EditsFile.Strings(entry["add"]).ToList();
            var remove = EditsFile.Strings(entry["remove"]).ToList();
            foreach (var edit in edits)
            {
                var (into, from, keyword) = edit.Change switch
                {
                    AddKeyword a => (add, remove, EditsFile.Key(a.Keyword)),
                    RemoveKeyword r => (remove, add, EditsFile.Key(r.Keyword)),
                    _ => throw new System.Diagnostics.UnreachableException(),
                };
                from.Remove(keyword);
                if (!into.Contains(keyword))
                {
                    into.Add(keyword);
                }
            }
            entry["name"] = request.Records.TryGetValue(edits.Key, out var record) ? record.Name ?? "" : "";
            entry["add"] = new JsonArray([.. add.Select(k => (JsonNode)k)]);
            entry["remove"] = new JsonArray([.. remove.Select(k => (JsonNode)k)]);
            armors[key] = entry;
        }

        var full = Path.Combine(request.OutputDirectory, EditsFile.Path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, root.ToJsonString(Indented) + "\n");
        return new WriteResult([EditsFile.Path], existing > 0 ? [new PatcherText(Strings.FormatMerged(existing))] : []);
    }
}
