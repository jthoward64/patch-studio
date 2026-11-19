// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>Writes added keywords as KID rules, one line per keyword and type, filtered to the records by form, and the project's keyword rules as one line per keyword.</summary>
public sealed class KidWriter(IModlistContext modlist) : IWriter
{

    // KID's ranges are closed, so a bound written past any real value stands in for none
    private const double Unbounded = 999_999_999;

    public WriterInfo Info { get; } = new("kid", "Keyword Item Distributor (KID)", Strings.WriterDescription);

    public bool CanExpress(Edit edit, IRecordContext target) =>
        edit.Change is AddKeyword add && KidTypes.Of(target.RecordType) is not null && Writable(add.Keyword);

    // as KID's own reading of the fields finds it, effects' keywords included
    public RuleFilter? AsRead(WrittenRule rule)
    {
        if (KidTypes.Of(rule.RecordType) is null || Fields(rule) is not { } fields || rule.Changes.Count == 0
            || !rule.Changes.All(c => c is AddKeyword add && Writable(add.Keyword)))
        {
            return null;
        }
        var read = new KidFilterField(modlist, new Dictionary<string, string>(), rule.RecordType, editorIds: true);
        if (read.Read(fields.Filters) is not null)
        {
            return null;
        }
        IReadOnlyList<RuleFilter> traits;
        try
        {
            traits = KidTraitField.Read(fields.Traits, rule.RecordType);
        }
        catch (FormatException)
        {
            return null;
        }
        return new AllOf([new RecordTypeIs(rule.RecordType), .. read.Filter is { } filter ? [filter] : Array.Empty<RuleFilter>(), .. traits.Select(Open)]);
    }

    // a bound past any value a record holds bounds nothing
    private static RuleFilter Open(RuleFilter trait) => trait is InRange range
        ? range with { Min = range.Min <= -Unbounded ? null : range.Min, Max = range.Max >= Unbounded ? null : range.Max }
        : trait;

    private static bool Writable(KeywordRef keyword) => keyword is not RuntimeKeyword { EditorId: var id } || FormRefs.IsPlainEditorId(id);

    // the filter field: every keyword of All in one '+' group, with one of Any in each group when it lists any and one of Plugins when it lists any, then each of
    // None excluded; and the traits field
    private static (string Filters, string Traits)? Fields(WrittenRule rule)
    {
        if (LineFilter.Of(rule.Filter, rule.RecordType) is not { } filter || Traits(filter, rule.RecordType) is not { } traits)
        {
            return null;
        }
        var all = filter.All.Select(FormRefs.Tilde).ToList();
        List<List<string>> groups = filter.Any.Count > 0 ? [.. filter.Any.Select(k => (List<string>)[.. all, FormRefs.Tilde(k)])] : [all];
        if (filter.Plugins.Count > 0)
        {
            groups = [.. groups.SelectMany(g => filter.Plugins.Select(p => (List<string>)[.. g, p]))];
        }
        List<string> pieces = [.. groups.Where(g => g.Count > 0).Select(g => string.Join('+', g))];
        pieces.AddRange(filter.None.Select(k => "-" + FormRefs.Tilde(k)));
        return (pieces.Count == 0 ? "NONE" : string.Join(',', pieces), traits);
    }

    // KID keeps the last token of each kind, so one slot at most
    private static string? Traits(LineFilter filter, string recordType)
    {
        if (filter.Slots.Count > 1 || (filter.Slots.Count > 0 && recordType != "Armor"))
        {
            return null;
        }
        List<string> tokens = [.. filter.Slots.Select(s => s.ToString(CultureInfo.InvariantCulture))];
        foreach (var range in filter.Ranges)
        {
            if (TraitKey(range.Field, recordType) is not { } key)
            {
                return null;
            }
            tokens.Add(FormattableString.Invariant($"{key}({range.Min ?? -Unbounded}/{range.Max ?? Unbounded})"));
        }
        return tokens.Count == 0 ? "NONE" : string.Join(',', tokens);
    }

    // the range traits KidTraitField reads, by type
    private static string? TraitKey(RecordField field, string recordType) => (field, recordType) switch
    {
        (RecordField.ArmorRating, "Armor") => "AR",
        (RecordField.Weight, "Armor" or "Weapon") => "W",
        (RecordField.Damage, "Weapon" or "Ammunition") => "D",
        _ => null,
    };

    public WriteResult Write(WriteRequest request)
    {
        var problems = new List<Problem>();
        var rules = new SortedDictionary<(string Type, string Keyword), SortedSet<string>>();
        foreach (var edit in request.Edits)
        {
            if (edit.Change is not AddKeyword add)
            {
                continue;
            }
            if (!request.Records.TryGetValue(edit.Target, out var target) || KidTypes.Of(target.RecordType) is not { } type)
            {
                problems.Add(new NotWritable(edit.Target));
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
                var (filters, traits) = Fields(rule)!.Value;
                writer.WriteLine($"Keyword = {Keyword(add.Keyword)}|{KidTypes.Of(rule.RecordType)}|{filters}|{traits}|100");
            }
        }
        return new WriteResult([fileName], problems);
    }

    // an editor ID reads best; an unknown one makes KID create the keyword
    private string Keyword(KeywordRef keyword) => FormRefs.KeywordText(modlist, keyword);
}
