// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Projects;

/// <summary>A rule as the rule editor shows it: one record type, keyword, name, slot, plugin and number tests, and keywords and Traits to give.</summary>
/// <param name="RecordType">The type it is limited to, as <see cref="IRecordContext.RecordType"/> names it.</param>
/// <param name="All">Editor IDs of keywords a record must carry every one of.</param>
/// <param name="Any">Editor IDs of keywords it must carry one of; empty for no such test.</param>
/// <param name="None">Editor IDs of keywords it must carry none of.</param>
/// <param name="NameContains">Text its name holds, in any case; empty for no such test.</param>
/// <param name="Slots">Biped slots it must take one of; empty for no such test.</param>
/// <param name="Plugins">File names of plugins it must be defined by one of; empty for no such test.</param>
/// <param name="Ranges">Number fields' bounds, at most one per field.</param>
/// <param name="Add">Editor IDs of keywords given.</param>
/// <param name="Remove">Editor IDs of keywords taken off.</param>
/// <param name="Traits">Qualified names of Traits applied.</param>
public sealed record RuleForm(
    string RecordType, IReadOnlyList<string> All, IReadOnlyList<string> Any, IReadOnlyList<string> None, string NameContains,
    IReadOnlyList<int> Slots, IReadOnlyList<string> Plugins, IReadOnlyList<InRange> Ranges,
    IReadOnlyList<string> Add, IReadOnlyList<string> Remove, IReadOnlyList<string> Traits)
{
    /// <summary>The rule; or why there is none, such as a keyword no plugin defines in a test.</summary>
    /// <param name="modlist">Finds keywords by editor ID.</param>
    public Result<Rule> Build(IModlistContext modlist)
    {
        var unknown = All.Concat(Any).Concat(None).Concat(Remove).Where(k => modlist.FindKeyword(k) is null).ToList();
        if (unknown.Count > 0)
        {
            return new UnknownKeywords(unknown);
        }
        if (Add.Count + Remove.Count + Traits.Count == 0)
        {
            return new RuleChangesNothing();
        }
        HasKeyword Has(string k) => new(new KeywordForm(modlist.FindKeyword(k)!.Value));
        // a keyword given that no plugin defines is made by the export
        KeywordRef Given(string k) => modlist.FindKeyword(k) is { } form ? new KeywordForm(form) : new RuntimeKeyword(k);
        RuleFilter filter = new AllOf(
        [
            new RecordTypeIs(RecordType),
            .. All.Select(Has),
            .. Any.Count > 0 ? [new AnyOf([.. Any.Select(Has)])] : Array.Empty<RuleFilter>(),
            .. None.Count > 0 ? [new Negated(new AnyOf([.. None.Select(Has)]))] : Array.Empty<RuleFilter>(),
            .. NameContains.Length > 0 ? [new TextMatches(TextSource.Name, TextMatch.Contains, NameContains, TextCase.AsciiInsensitive)] : Array.Empty<RuleFilter>(),
            .. Slots.Count > 0 ? [new AnyOf([.. Slots.Select(s => new HasBipedSlot(s))])] : Array.Empty<RuleFilter>(),
            .. Plugins.Count > 0 ? [new AnyOf([.. Plugins.Select(p => new DefinedIn(p, TextCase.AsciiInsensitive))])] : Array.Empty<RuleFilter>(),
            .. Ranges,
        ]);
        return Result.Ok(new Rule(filter, [.. Add.Select(k => (Change)new AddKeyword(Given(k))), .. Remove.Select(k => new RemoveKeyword(Given(k))), .. Traits.Select(t => new HasTrait(t))]));
    }

    /// <summary>The form a rule takes in the editor; null for one with more than it can show.</summary>
    /// <param name="rule">A rule of the project's own.</param>
    /// <param name="modlist">Names keywords by editor ID.</param>
    public static RuleForm? Of(Rule rule, IModlistContext modlist)
    {
        var parts = rule.Filter is AllOf all ? all.Filters : [rule.Filter];
        if (parts.OfType<RecordTypeIs>().ToList() is not [var type])
        {
            return null;
        }
        List<string> every = [], any = [], none = [], plugins = [], add = [], remove = [], traits = [];
        List<int> slots = [];
        List<InRange> ranges = [];
        var name = "";
        foreach (var part in parts.Where(p => p is not RecordTypeIs))
        {
            switch (part)
            {
                case HasKeyword { Keyword: KeywordForm form } when modlist.KeywordEditorId(form.FormKey) is { } id:
                    every.Add(id);
                    break;
                case AnyOf group when slots.Count == 0 && group.Filters is [_, ..] && group.Filters.All(f => f is HasBipedSlot):
                    slots.AddRange(group.Filters.Cast<HasBipedSlot>().Select(f => f.Slot));
                    break;
                case AnyOf group when plugins.Count == 0 && group.Filters is [_, ..] && group.Filters.All(f => f is DefinedIn { Case: TextCase.AsciiInsensitive }):
                    plugins.AddRange(group.Filters.Cast<DefinedIn>().Select(f => f.Plugin));
                    break;
                case InRange range when ranges.All(r => r.Field != range.Field):
                    ranges.Add(range);
                    break;
                case AnyOf group when any.Count == 0 && Ids(group.Filters, modlist) is { Count: > 0 } ids:
                    any.AddRange(ids);
                    break;
                case Negated { Filter: AnyOf group } when Ids(group.Filters, modlist) is { } ids:
                    none.AddRange(ids);
                    break;
                case TextMatches { Source: TextSource.Name, Match: TextMatch.Contains, Case: TextCase.AsciiInsensitive } text when name.Length == 0:
                    name = text.Text;
                    break;
                default:
                    return null;
            }
        }
        foreach (var change in rule.Changes)
        {
            switch (change)
            {
                case AddKeyword { Keyword: var keyword } when Id(keyword, modlist) is { } id:
                    add.Add(id);
                    break;
                case RemoveKeyword { Keyword: var keyword } when Id(keyword, modlist) is { } id:
                    remove.Add(id);
                    break;
                case HasTrait { Recipe: null, Value: null } has:
                    traits.Add(has.Trait);
                    break;
                default:
                    return null;
            }
        }
        return new RuleForm(type.RecordType, every, any, none, name, slots, plugins, ranges, add, remove, traits);
    }

    private static string? Id(KeywordRef keyword, IModlistContext modlist) => keyword switch
    {
        KeywordForm form => modlist.KeywordEditorId(form.FormKey),
        RuntimeKeyword runtime => runtime.EditorId,
        _ => null,
    };

    // null unless every filter carries a keyword the load order names
    private static List<string>? Ids(IReadOnlyList<RuleFilter> filters, IModlistContext modlist)
    {
        var ids = filters.Select(f => f is HasKeyword { Keyword: KeywordForm form } ? modlist.KeywordEditorId(form.FormKey) : null).ToList();
        return ids.Contains(null) ? null : [.. ids.OfType<string>()];
    }
}
