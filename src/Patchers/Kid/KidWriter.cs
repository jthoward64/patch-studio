// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>Writes added keywords as KID rules, one line per keyword and type, filtered to the records by form.</summary>
public sealed class KidWriter(IModlistContext modlist) : IWriter
{
    private const int FormsPerLine = 100;

    public WriterInfo Info { get; } = new("kid", "Keyword Item Distributor (KID)", "A _KID.ini adding keywords at runtime; KID cannot remove keywords.");

    public bool CanExpress(Edit edit, IRecordContext target) =>
        edit.Change is AddKeyword add && KidTypes.Of(target.RecordType) is not null
        && (add.Keyword is not RuntimeKeyword { EditorId: var id } || FormRefs.IsPlainEditorId(id));

    public WriteResult Write(WriteRequest request)
    {
        var problems = new List<string>();
        var rules = new SortedDictionary<(string Type, string Keyword), SortedSet<string>>();
        foreach (var edit in request.Edits)
        {
            if (edit.Change is not AddKeyword add)
            {
                continue;
            }
            if (!request.Records.TryGetValue(edit.Target, out var target) || KidTypes.Of(target.RecordType) is not { } type)
            {
                problems.Add($"{edit.Target}: not a record KID can distribute to");
                continue;
            }
            var key = (type, Keyword(add.Keyword));
            if (!rules.TryGetValue(key, out var forms))
            {
                rules[key] = forms = [with(StringComparer.Ordinal)];
            }
            forms.Add(FormRefs.Tilde(edit.Target));
        }

        var fileName = request.Name + "_KID.ini";
        Directory.CreateDirectory(request.OutputDirectory);
        using var writer = new StreamWriter(Path.Combine(request.OutputDirectory, fileName));
        writer.WriteLine("; Written by PatchStudio");
        foreach (var ((type, keyword), forms) in rules)
        {
            foreach (var chunk in forms.Chunk(FormsPerLine))
            {
                writer.WriteLine($"Keyword = {keyword}|{type}|{string.Join(',', chunk)}|NONE|100");
            }
        }
        return new WriteResult([fileName], problems);
    }

    // an editor ID reads best; an unknown one makes KID create the keyword
    private string Keyword(KeywordRef keyword) => keyword switch
    {
        KeywordForm form => FormRefs.UniqueEditorId(modlist, form.FormKey) ?? FormRefs.Tilde(form.FormKey),
        RuntimeKeyword runtime => runtime.EditorId,
        _ => throw new System.Diagnostics.UnreachableException(),
    };
}
