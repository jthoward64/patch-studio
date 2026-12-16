// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Dsd;

/// <summary>Writes names, descriptions and other texts as one DSD JSON file in its <c>overwrite</c> folder, which DSD reads before every plugin's.</summary>
/// <param name="installed">The installed files as DSD reads them, read once for the writer and the runtime layer.</param>
internal sealed class DsdWriter(Lazy<DsdRules> installed) : IWriter
{
    private static readonly JsonWriterOptions Options = new() { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public WriterInfo Info { get; } = DsdFramework.Identity.Writer(Strings.WriterDescription);

    public bool CanExpress(Edit edit, IRecordContext target) => TypeOf(edit.Change, target) is not null;

    public WriteResult Write(WriteRequest request)
    {
        var path = $"{DsdFramework.Folder}/{DsdFramework.Overwrite}/{request.Name}.json";
        var lines = request.Edits
            .Select(e => (Edit: e, Record: request.Records[e.Target], Type: TypeOf(e.Change, request.Records[e.Target])!))
            .GroupBy(l => (l.Edit.Target, l.Type.Name, Index(l.Edit.Change)))
            .Select(g => g.Last())
            .OrderBy(l => l.Edit.Target.ModKey.FileName.String, StringComparer.OrdinalIgnoreCase).ThenBy(l => l.Edit.Target.ID).ThenBy(l => l.Type.Name, StringComparer.Ordinal)
            .ThenBy(l => Index(l.Edit.Change))
            .ToList();
        using var json = new MemoryStream();
        using (var writer = new Utf8JsonWriter(json, Options))
        {
            writer.WriteStartArray();
            foreach (var (edit, record, type) in lines)
            {
                writer.WriteStartObject();
                writer.WriteString("form_id", string.Create(CultureInfo.InvariantCulture, $"0x{edit.Target.ID:X6}|{edit.Target.ModKey.FileName}"));
                if (type.Name == "GMST DATA")
                {
                    writer.WriteString("editor_id", record.EditorId);
                }
                writer.WriteString("type", type.Name);
                if (Index(edit.Change) is { } index)
                {
                    writer.WriteNumber("index", index);
                }
                writer.WriteString("string", Text(edit.Change));
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
        }
        request.Output.Write(path, json.ToArray());
        return new WriteResult([path], [.. Shadowed(request, lines.Select(l => (l.Edit, l.Type)))]);
    }

    // lines of an installed overwrite file DSD reads before this one, which keep their strings over these
    private IEnumerable<Problem> Shadowed(WriteRequest request, IEnumerable<(Edit Edit, DsdType Type)> lines)
    {
        var name = request.Name + ".json";
        var before = installed.Value.Entries
            .Where(e => e.Folder.Equals(DsdFramework.Overwrite, StringComparison.OrdinalIgnoreCase) && string.CompareOrdinal(Path.GetFileName(e.Source.Path), name) > 0)
            .ToLookup(e => (e.Form, e.Type.Kind, Index(e.Change)));
        foreach (var (edit, type) in lines)
        {
            if (before[(edit.Target, type.Kind, Index(edit.Change))].FirstOrDefault() is { } installed)
            {
                yield return new PatcherText(Strings.FormatWriterShadowed(edit.Target, installed.Source));
            }
        }
    }

    // the type DSD reads back as the change on a record of the target's type; none for an empty fixed string, which DSD shows as a space, for a game
    // setting without an editor ID to name it by, and for response number 0, whose key a prompt shares
    private static DsdType? TypeOf(Change change, IRecordContext target)
    {
        if (change is not (SetName or SetDescription or SetText) || (change is SetText { Text: RecordText.SettingText } && target.EditorId is null)
            || change is SetText { Text: RecordText.ResponseText, Index: not (> 0 and <= byte.MaxValue) })
        {
            return null;
        }
        var (text, index) = (Text(change), Index(change));
        return DsdTypes.All.Values.FirstOrDefault(t => t.Store != DsdStore.Legacy && t.RecordType == target.RecordType && Equals(t.Change(text, index), change));
    }

    private static string Text(Change change) => change switch
    {
        SetName set => set.Name,
        SetDescription set => set.Text,
        SetText set => set.Value,
        _ => throw new ArgumentException("not a text change", nameof(change)),
    };

    private static int? Index(Change change) => change is SetText { Index: { } index } ? index : null;
}
