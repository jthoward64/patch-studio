// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>Writes added keywords as KID rules, one line per keyword and type, filtered to the records by form, and the project's keyword rules as one line per keyword.</summary>
public sealed class KidWriter(IModlistContext modlist) : IWriter
{

    public WriterInfo Info { get; } = new("kid", "Keyword Item Distributor (KID)", "A _KID.ini adding keywords at runtime; KID cannot remove keywords.");

    public bool CanExpress(Edit edit, IRecordContext target) =>
        edit.Change is AddKeyword add && KidTypes.Of(target.RecordType) is not null && Writable(add.Keyword);

    // as KID's own reading of the field finds it, effects' keywords included
    public RuleFilter? AsRead(WrittenRule rule)
    {
        if (KidTypes.Of(rule.RecordType) is null || Field(rule) is not { } field || rule.Changes.Count == 0
            || !rule.Changes.All(c => c is AddKeyword add && Writable(add.Keyword)))
        {
            return null;
        }
        var read = new KidFilterField(modlist, new Dictionary<string, string>(), rule.RecordType, editorIds: true);
        if (read.Read(field) is not null)
        {
            return null;
        }
        return read.Filter is { } filter ? new AllOf([new RecordTypeIs(rule.RecordType), filter]) : new RecordTypeIs(rule.RecordType);
    }

    private static bool Writable(KeywordRef keyword) => keyword is not RuntimeKeyword { EditorId: var id } || FormRefs.IsPlainEditorId(id);

    // every keyword of All in one '+' group, with one of Any in each group when it lists any, then each of None excluded
    private static string? Field(WrittenRule rule)
    {
        if (KeywordFilter.Of(rule.Filter, rule.RecordType) is not { } filter)
        {
            return null;
        }
        var all = filter.All.Select(FormRefs.Tilde).ToList();
        List<string> pieces = filter.Any.Count > 0 ? [.. filter.Any.Select(k => string.Join('+', [.. all, FormRefs.Tilde(k)]))]
            : all.Count > 0 ? [string.Join('+', all)]
            : [];
        pieces.AddRange(filter.None.Select(k => "-" + FormRefs.Tilde(k)));
        return pieces.Count == 0 ? "NONE" : string.Join(',', pieces);
    }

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
        writer.WriteLine($"; {WrittenConfigs.Header}");
        foreach (var ((type, keyword), forms) in rules)
        {
            foreach (var chunk in forms.Chunk(WrittenConfigs.FormsPerLine))
            {
                writer.WriteLine($"Keyword = {keyword}|{type}|{string.Join(',', chunk)}|NONE|100");
            }
        }
        foreach (var rule in request.Rules ?? [])
        {
            foreach (var add in rule.Changes.OfType<AddKeyword>())
            {
                writer.WriteLine($"Keyword = {Keyword(add.Keyword)}|{KidTypes.Of(rule.RecordType)}|{Field(rule)}|NONE|100");
            }
        }
        return new WriteResult([fileName], problems);
    }

    // an editor ID reads best; an unknown one makes KID create the keyword
    private string Keyword(KeywordRef keyword) => FormRefs.KeywordText(modlist, keyword);
}
