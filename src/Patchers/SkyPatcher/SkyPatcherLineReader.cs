// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>One line's filters and actions as the folders build them, with SkyPatcher's resolution: unresolved entries are dropped.</summary>
/// <param name="text">The line.</param>
/// <param name="modlist">The modlist.</param>
/// <param name="editorIds">Whether item editor IDs exist in game, which takes po3 Tweaks; without them each reads as empty.</param>
internal sealed class SkyPatcherLineReader(SkyPatcherText text, IModlistContext modlist, bool editorIds)
{
    public SkyPatcherText Text => text;

    public IModlistContext Modlist => modlist;

    /// <summary>Whether a list key lists anything, resolved or not.</summary>
    public bool Listed(string key) => text.List(key).Count > 0;

    /// <summary>The forms a list key resolves to by <c>Plugin|hex</c>.</summary>
    public IReadOnlyList<FormKey> Forms(string key) => [.. text.List(key).Select(r => SkyPatcherForms.Resolve(r, modlist)).OfType<FormKey>()];

    /// <summary>The forms a list key names that are of a type.</summary>
    public IReadOnlyList<FormKey> Forms(string key, string recordType) => [.. Forms(key).Where(f => modlist.IsRecordType(f, recordType) == true)];

    /// <summary>A list of the record holds one of the forms of a type the list key names, as an <see cref="InList"/> per form.</summary>
    public IEnumerable<RuleFilter> InLists(string key, RecordList list, string recordType) => Forms(key, recordType).Select(f => (RuleFilter)new InList(list, f));

    /// <summary>Forms of one type a list key names, put in or taken out of a list of the record; a perk joins at rank 1, a form of another type does nothing.</summary>
    /// <param name="key">The list key.</param>
    /// <param name="list">The record's list.</param>
    /// <param name="recordType">The type of form the key takes.</param>
    /// <param name="add">Whether the forms are put in rather than taken out.</param>
    public IEnumerable<Change> Entries(string key, RecordList list, string recordType, bool add) =>
        Forms(key, recordType)
            .Select(f => add ? (Change)new AddEntry(list, f, list == RecordList.Perks ? (short)1 : (short)0) : new RemoveEntry(list, f));

    /// <summary>The records a list key names, by form or by editor ID.</summary>
    public RuleFilter Named(string key) => new AnyOf([.. text.List(key).Select(Record).OfType<RuleFilter>()]);

    /// <summary>The keywords a list key resolves to.</summary>
    public IReadOnlyList<FormKey> Keywords(string key) => [.. text.List(key).Select(r => SkyPatcherForms.Keyword(r, modlist)).OfType<FormKey>()];

    /// <summary>A filter group of an AND and an OR list; null when neither lists anything. Either with nothing resolved holds for nothing.</summary>
    public RuleFilter? Group(string all, string any, Func<string, RuleFilter?> entry)
    {
        if (!Listed(all) && !Listed(any))
        {
            return null;
        }
        List<RuleFilter> parts = [];
        if (Listed(all))
        {
            var entries = text.List(all).Select(entry).OfType<RuleFilter>().ToList();
            parts.Add(entries.Count == 0 ? RuleFilters.Nothing : new AllOf(entries));
        }
        if (Listed(any))
        {
            parts.Add(new AnyOf([.. text.List(any).Select(entry).OfType<RuleFilter>()]));
        }
        return new AllOf(parts);
    }

    /// <summary>Any entry of a list key holds.</summary>
    public RuleFilter AnyOf(string key, Func<string, RuleFilter?> entry) => new AnyOf([.. text.List(key).Select(entry).OfType<RuleFilter>()]);

    /// <summary>The record's link names one of the forms of the types a list key names; null when the key lists nothing.</summary>
    public RuleFilter? Linked(string key, RecordLink link, params string[] recordTypes) =>
        Listed(key) ? new AnyOf([.. recordTypes.SelectMany(t => Forms(key, t).Select(f => (RuleFilter)new LinksTo(link, f)))]) : null;

    /// <summary>A list of the record holds the form of a type the entry names; null when it names none.</summary>
    public RuleFilter? InList(string reference, RecordList list, string recordType) =>
        SkyPatcherForms.Resolve(reference, modlist) is { } form && modlist.IsRecordType(form, recordType) == true ? new InList(list, form) : null;

    /// <summary>The record carries a keyword named by the entry; null when it names none.</summary>
    public RuleFilter? HasKeyword(string reference) =>
        SkyPatcherForms.Keyword(reference, modlist) is { } keyword ? new HasKeyword(new KeywordForm(keyword)) : null;

    /// <summary>The record's editor ID holds the text, lowercased on both sides.</summary>
    public RuleFilter EditorIdContains(string part) =>
        editorIds ? new TextMatches(TextSource.EditorId, TextMatch.Contains, part, TextCase.AsciiInsensitive) : part.Length == 0 ? RuleFilters.Everything : RuleFilters.Nothing;

    /// <summary>The editor ID of a record the game keeps it for holds the text, lowercased on both sides.</summary>
    public static RuleFilter KeptEditorIdContains(string part) => new TextMatches(TextSource.EditorId, TextMatch.Contains, part, TextCase.AsciiInsensitive);

    /// <summary>The record's name holds the text, lowercased on both sides.</summary>
    public static RuleFilter NameContains(string part) => new TextMatches(TextSource.Name, TextMatch.Contains, part, TextCase.AsciiInsensitive);

    /// <summary>The <c>filterByModNames</c> check: the defining plugin's file name is one listed, exactly; null when none is listed.</summary>
    public RuleFilter? ModNames() => Listed("filterByModNames") ? AnyOf("filterByModNames", n => new DefinedIn(n, TextCase.Exact)) : null;

    /// <summary>Whether <c>hasPlugins</c> or <c>hasPluginsOr</c> skips the line.</summary>
    public bool Gated()
    {
        bool Installed(string name) => modlist.ActivePlugin(name) is not null;
        var all = text.List("hasPlugins");
        var any = text.List("hasPluginsOr");
        return (all.Count > 0 && !all.All(Installed)) || (any.Count > 0 && !any.Any(Installed));
    }

    /// <summary>A list filter this reproduction does not decide, kept as written; null when absent.</summary>
    public RuleFilter? ListFilter(string key) => Listed(key) ? new FrameworkFilter(SkyPatcherFramework.Id, key, text.ListText(key)!) : null;

    /// <summary>A value filter this reproduction does not decide, kept as written; null when absent.</summary>
    public RuleFilter? ValueFilter(string key) => text.Value(key) is { } value ? new FrameworkFilter(SkyPatcherFramework.Id, key, value) : null;

    /// <summary>Whether a value key is on: present and not <c>none</c>, <c>false</c>, <c>no</c>, <c>0</c> or <c>off</c> in any case (utility.cpp:282-286).</summary>
    public bool Switch(string key) => SkyPatcherValues.IsSwitchOn(text.Value(key));

    /// <summary>Adds the keywords of a list key.</summary>
    public IEnumerable<Change> AddKeywords(string key = "keywordsToAdd") => Keywords(key).Select(k => new AddKeyword(new KeywordForm(k)));

    /// <summary>Removes the keywords of a list key.</summary>
    public IEnumerable<Change> RemoveKeywords(string key = "keywordsToRemove") => Keywords(key).Select(k => new RemoveKeyword(new KeywordForm(k)));

    /// <summary>The <c>fullName</c> action.</summary>
    public IEnumerable<Change> Name() => text.Tilde("fullName") is { } name ? [new SetName(name)] : [];

    /// <summary>A number a value key holds, as its <c>std::sto*</c> reads it; null when absent or unreadable.</summary>
    public double? Number(string key, Func<string, CNumber> parse) => text.Value(key) is { } value ? parse(value).Value : null;

    /// <summary>A field set from a value key, the number passed through <paramref name="adjust"/>.</summary>
    public IEnumerable<Change> Set(string key, RecordField field, Func<string, CNumber> parse, Func<double, double>? adjust = null) =>
        Number(key, parse) is { } value ? [new SetField(field, adjust?.Invoke(value) ?? value)] : [];

    /// <summary>An amount added to a field.</summary>
    public IEnumerable<Change> Add(string key, RecordField field, Func<string, CNumber> parse, WholeResult? whole = null) =>
        Number(key, parse) is { } value ? [new AddToField(field, value, whole)] : [];

    /// <summary>A factor a field is multiplied by.</summary>
    /// <param name="key">The key.</param>
    /// <param name="field">The field it multiplies.</param>
    /// <param name="parse">The <c>std::sto*</c> the key uses.</param>
    /// <param name="whole">How the product is kept; null for a field that keeps fractions.</param>
    public IEnumerable<Change> Multiply(string key, RecordField field, Func<string, CNumber> parse, WholeResult? whole = null) =>
        Number(key, parse) is { } value ? [new MultiplyField(field, whole is null ? value : SkyPatcherValues.CleanFactor(value), whole)] : [];

    /// <summary>Biped slots from a list of bit numbers.</summary>
    public IEnumerable<int> Slots(string key) => text.List(key).Select(RuleSlots.Read).OfType<int>();

    /// <summary>List actions this reproduction does not apply, kept as written.</summary>
    public IEnumerable<Change> ListActions(params string[] keys) =>
        keys.Where(Listed).Select(k => new FrameworkAction(SkyPatcherFramework.Id, k, text.ListText(k)!));

    /// <summary>Value actions this reproduction does not apply, kept as written.</summary>
    public IEnumerable<Change> ValueActions(params string[] keys) =>
        keys.Select(k => (Key: k, Value: text.Value(k) ?? text.Tilde(k))).Where(k => k.Value is not null).Select(k => new FrameworkAction(SkyPatcherFramework.Id, k.Key, k.Value!));

    // a Plugin|hex form, or an editor ID through the game's editor-ID map; a type the host does not index by editor ID, such as a cell,
    // by the record's own editor ID
    private RuleFilter? Record(string reference) =>
        SkyPatcherForms.Resolve(reference, modlist) is { } form ? new FormIs(form)
        : !reference.Contains('|', StringComparison.Ordinal) && editorIds && reference.Length > 0
            ? new TextMatches(TextSource.EditorId, TextMatch.Equals, reference, TextCase.AsciiInsensitive) : null;
}
