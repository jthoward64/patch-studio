// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>One line's filters and actions as the folders build them, with RobCo's resolution: unresolved entries are skipped.</summary>
internal sealed class RobCoLineReader(RobCoText text, IModlistContext modlist)
{
    public RobCoText Text => text;

    public IModlistContext Modlist => modlist;

    /// <summary>Whether a list key lists anything, resolved or not; a blank entry counts.</summary>
    public bool Listed(string key) => text.List(key).Count > 0;

    /// <summary>Records named outright: the forms of a list key.</summary>
    public RuleFilter Named(string key) => new AnyOf([.. Forms(key).Select(f => new FormIs(f))]);

    /// <summary>The forms a list key resolves to.</summary>
    public IReadOnlyList<FormKey> Forms(string key) => [.. text.List(key).Select(r => RobCoForms.Resolve(r, modlist)).OfType<FormKey>()];

    /// <summary>The forms a list key names that are of a type.</summary>
    public IReadOnlyList<FormKey> Forms(string key, string recordType) => [.. Forms(key).Where(f => modlist.IsRecordType(f, recordType) == true)];

    /// <summary>The record's link is one of the forms of the type it takes that a list key names; none resolving matches nothing.</summary>
    public RuleFilter LinksTo(string key, RecordLink link) =>
        new AnyOf([.. (RecordLinks.Takes(link) is { } type ? Forms(key, type) : Forms(key)).Select(f => new LinksTo(link, f))]);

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

    /// <summary>
    /// A list as <c>extractToArr2D</c> reads it: the value cut after its first <c>=</c>, split on <c>,</c> then <c>~</c>, parts trimmed of spaces; rows
    /// with fewer parts than needed dropped (utility.cpp:1100-1145).
    /// </summary>
    public IEnumerable<string[]> Rows(string key, int parts)
    {
        if (text.Value(key) is not { } value)
        {
            return [];
        }
        var equals = value.IndexOf('=', StringComparison.Ordinal);
        var list = equals >= 0 ? value[(equals + 1)..] : value;
        return list.Split(',').Select(e => e.Split('~').Select(p => p.Trim(' ')).ToArray()).Where(e => e.Length >= parts);
    }

    /// <summary>The keywords a list key resolves to.</summary>
    public IReadOnlyList<FormKey> Keywords(string key) => [.. text.List(key).Select(r => RobCoForms.Keyword(r, modlist)).OfType<FormKey>()];

    /// <summary>A filter group of an AND and an OR list: null when neither lists anything; a listed AND list holds only through a resolved keyword.</summary>
    /// <param name="all">Every resolved entry must hold.</param>
    /// <param name="any">Some resolved entry must hold.</param>
    /// <param name="has">What having a keyword means; carrying it when null.</param>
    public RuleFilter? KeywordGroup(string all, string any, Func<FormKey, RuleFilter>? has = null) =>
        Group(all, any, Keywords, has ?? (k => new HasKeyword(new KeywordForm(k))));

    /// <inheritdoc cref="KeywordGroup"/>
    public RuleFilter? Group(string all, string any, Func<string, IReadOnlyList<FormKey>> resolve, Func<FormKey, RuleFilter> has)
    {
        if (!Listed(all) && !Listed(any))
        {
            return null;
        }
        List<RuleFilter> parts = [];
        if (Listed(all))
        {
            var resolved = resolve(all);
            parts.Add(resolved.Count == 0 ? new AnyOf([]) : new AllOf([.. resolved.Select(has)]));
        }
        if (Listed(any))
        {
            parts.Add(new AnyOf([.. resolve(any).Select(has)]));
        }
        return new AllOf(parts);
    }

    /// <summary>Any resolved keyword of the list is present; nothing when none resolves.</summary>
    public RuleFilter AnyKeyword(string key, Func<FormKey, RuleFilter>? has = null) =>
        new AnyOf([.. Keywords(key).Select(has ?? (k => new HasKeyword(new KeywordForm(k))))]);

    /// <summary>The <c>filterByModNames</c> gate: the defining plugin is one listed, case-insensitive; null when none is listed.</summary>
    public RuleFilter? ModNames() =>
        Listed("filterByModNames") ? new AnyOf([.. text.List("filterByModNames").Select(n => new DefinedIn(n, TextCase.AsciiInsensitive))]) : null;

    /// <summary>A filter this reproduction does not decide, kept as written; null when absent.</summary>
    public RuleFilter? UnmodelledFilter(string key) => text.Value(key) is { } value ? new FrameworkFilter(RobCoFramework.Id, key, value) : null;

    /// <summary>Every record of the types, gated by plugin, then the positive filters, then the exclusions.</summary>
    public RuleFilter Scan(IEnumerable<string> types, IEnumerable<RuleFilter?> positive, bool everything, IEnumerable<RuleFilter?> excluded) =>
        RuleFilters.All(
            RuleFilters.Types(types),
            ModNames(),
            new Negated(new IsDeleted()),
            new AnyOf([.. positive.OfType<RuleFilter>(), .. everything ? [RuleFilters.Everything] : Array.Empty<RuleFilter>()]),
            new Negated(new AnyOf([.. excluded.OfType<RuleFilter>()])));

    /// <summary>Records named outright, patched whatever else the line says, or else the scan when it runs.</summary>
    public RuleFilter NamedOrScan(IEnumerable<string> types, string namedKey, RuleFilter? scan) =>
        RuleFilters.All(RuleFilters.Types(types), ModNames(), new AnyOf([Named(namedKey), .. scan is null ? Array.Empty<RuleFilter>() : [scan]]));

    /// <summary>attachParentSlotKeywordsToAdd before attachParentSlotKeywordsToRemove, each a keyword (object_weapons.cpp:1068-1096, object_armors.cpp:414-440, object_omod.cpp:1891-1924).</summary>
    public IEnumerable<Change> AttachParentSlots() =>
    [
        .. Keywords("attachParentSlotKeywordsToAdd").Select(k => new AddAttachParentSlot(k)),
        .. Keywords("attachParentSlotKeywordsToRemove").Select(k => new RemoveAttachParentSlot(k)),
    ];

    /// <summary>Adds the resolved keywords of a list key.</summary>
    public IEnumerable<Change> AddKeywords(string key) => Keywords(key).Select(k => new AddKeyword(new KeywordForm(k)));

    /// <summary>Removes the resolved keywords of a list key.</summary>
    public IEnumerable<Change> RemoveKeywords(string key) => Keywords(key).Select(k => new RemoveKeyword(new KeywordForm(k)));

    /// <summary>The <c>fullName</c> action.</summary>
    public IEnumerable<Change> Name(bool caseSensitive = false) => text.Name(caseSensitive) is { } name ? [new SetName(name)] : [];

    /// <summary>A field set from a number, as the key's parse and range leave it; nothing when it does not parse or is out of range.</summary>
    /// <param name="key">The key.</param>
    /// <param name="field">The field it sets.</param>
    /// <param name="parse">The <c>std::sto*</c> the key uses.</param>
    /// <param name="range">Range the value must lie in before it is cut to a whole number; null to keep the value as parsed.</param>
    public IEnumerable<Change> Set(string key, RecordField field, Func<string, CNumber> parse, (double Min, double Max)? range = null) =>
        Number(key, parse, range) is { } value ? [new SetField(field, value)] : [];

    /// <summary>An amount added to a field.</summary>
    /// <param name="key">The key.</param>
    /// <param name="field">The field it adds to.</param>
    /// <param name="parse">The <c>std::sto*</c> the key uses.</param>
    /// <param name="range">Range of the whole number the sum is cut to, one out of it changing nothing; null for a field that keeps fractions.</param>
    public IEnumerable<Change> Add(string key, RecordField field, Func<string, CNumber> parse, (double Min, double Max)? range = null) =>
        Number(key, parse) is { } value ? [new AddToField(field, value, Cut(range))] : [];

    /// <summary>A factor a field is multiplied by.</summary>
    /// <inheritdoc cref="Add"/>
    public IEnumerable<Change> Multiply(string key, RecordField field, Func<string, CNumber> parse, (double Min, double Max)? range = null) =>
        Number(key, parse) is { } value ? [new MultiplyField(field, value, Cut(range))] : [];

    /// <summary>Biped slots from a list of bit numbers.</summary>
    public IEnumerable<int> Slots(string key) => text.List(key).Select(RuleSlots.Read).OfType<int>();

    /// <summary>An action this reproduction does not apply, kept as written; nothing when absent.</summary>
    public IEnumerable<Change> UnmodelledActions(params string[] keys) =>
        keys.Select(k => (Key: k, Value: text.Value(k))).Where(k => k.Value is not null).Select(k => new FrameworkAction(RobCoFramework.Id, k.Key, k.Value!));

    /// <summary>A number a value key holds, as its parse and range leave it; null when absent, unreadable or out of range.</summary>
    public double? Number(string key, Func<string, CNumber> parse, (double Min, double Max)? range = null)
    {
        if (text.Value(key) is not { } raw || parse(raw) is not { Value: { } value })
        {
            return null;
        }
        if (range is not { } bounds)
        {
            return value;
        }
        return value >= bounds.Min && value <= bounds.Max ? Math.Truncate(value) : null;
    }

    // checkedInt32 and checkedUnsignedValue (object_ammos.cpp:8-14, object_armors.cpp:10-16)
    private static WholeResult? Cut((double Min, double Max)? range) =>
        range is { } bounds ? new WholeResult(MidpointRounding.ToZero, bounds.Min, bounds.Max, Rejects: true) : null;
}
