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
    public const string Framework = "skypatcher";

    public static readonly RuleFilter Everything = new AllOf([]);

    public static readonly RuleFilter Nothing = new AnyOf([]);

    public SkyPatcherText Text => text;

    public IModlistContext Modlist => modlist;

    /// <summary>Whether a list key lists anything, resolved or not.</summary>
    public bool Listed(string key) => text.List(key).Count > 0;

    /// <summary>The forms a list key resolves to by <c>Plugin|hex</c>.</summary>
    public IReadOnlyList<FormKey> Forms(string key) => [.. text.List(key).Select(r => SkyPatcherForms.Resolve(r, modlist)).OfType<FormKey>()];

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
            parts.Add(entries.Count == 0 ? Nothing : new AllOf(entries));
        }
        if (Listed(any))
        {
            parts.Add(new AnyOf([.. text.List(any).Select(entry).OfType<RuleFilter>()]));
        }
        return new AllOf(parts);
    }

    /// <summary>Any entry of a list key holds.</summary>
    public RuleFilter AnyOf(string key, Func<string, RuleFilter?> entry) => new AnyOf([.. text.List(key).Select(entry).OfType<RuleFilter>()]);

    /// <summary>The record carries a keyword named by the entry; null when it names none.</summary>
    public RuleFilter? HasKeyword(string reference) =>
        SkyPatcherForms.Keyword(reference, modlist) is { } keyword ? new HasKeyword(new KeywordForm(keyword)) : null;

    /// <summary>The record's editor ID holds the text, lowercased on both sides.</summary>
    public RuleFilter EditorIdContains(string part) =>
        editorIds ? new TextMatches(TextSource.EditorId, TextMatch.Contains, part, TextCase.AsciiInsensitive) : part.Length == 0 ? Everything : Nothing;

    /// <summary>The editor ID of a record the game keeps it for holds the text, lowercased on both sides.</summary>
    public static RuleFilter KeptEditorIdContains(string part) => new TextMatches(TextSource.EditorId, TextMatch.Contains, part, TextCase.AsciiInsensitive);

    /// <summary>The record's name holds the text, lowercased on both sides.</summary>
    public static RuleFilter NameContains(string part) => new TextMatches(TextSource.Name, TextMatch.Contains, part, TextCase.AsciiInsensitive);

    /// <summary>The <c>filterByModNames</c> check: the defining plugin's file name is one listed, exactly; null when none is listed.</summary>
    public RuleFilter? ModNames() => Listed("filterByModNames") ? AnyOf("filterByModNames", n => new DefinedIn(n, TextCase.Exact)) : null;

    /// <summary>Whether <c>hasPlugins</c> or <c>hasPluginsOr</c> skips the line.</summary>
    public bool Gated()
    {
        bool Installed(string name) => modlist.LoadOrder.Any(p => p.FileName.String.Equals(name, StringComparison.OrdinalIgnoreCase));
        var all = text.List("hasPlugins");
        var any = text.List("hasPluginsOr");
        return (all.Count > 0 && !all.All(Installed)) || (any.Count > 0 && !any.Any(Installed));
    }

    /// <summary>A list filter this reproduction does not decide, kept as written; null when absent.</summary>
    public RuleFilter? ListFilter(string key) => Listed(key) ? new FrameworkFilter(Framework, key, text.ListText(key)!) : null;

    /// <summary>A value filter this reproduction does not decide, kept as written; null when absent.</summary>
    public RuleFilter? ValueFilter(string key) => text.Value(key) is { } value ? new FrameworkFilter(Framework, key, value) : null;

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
    public IEnumerable<Change> Add(string key, RecordField field, Func<string, CNumber> parse) =>
        Number(key, parse) is { } value ? [new AddToField(field, value)] : [];

    /// <summary>A factor a field is multiplied by.</summary>
    public IEnumerable<Change> Multiply(string key, RecordField field, Func<string, CNumber> parse) =>
        Number(key, parse) is { } value ? [new MultiplyField(field, value)] : [];

    /// <summary>Biped slots from a list of bit numbers.</summary>
    public IEnumerable<int> Slots(string key) => text.List(key).Select(RuleSlots.Read).OfType<int>();

    /// <summary>List actions this reproduction does not apply, kept as written.</summary>
    public IEnumerable<Change> ListActions(params string[] keys) =>
        keys.Where(Listed).Select(k => new FrameworkAction(Framework, k, text.ListText(k)!));

    /// <summary>Value actions this reproduction does not apply, kept as written.</summary>
    public IEnumerable<Change> ValueActions(params string[] keys) =>
        keys.Select(k => (Key: k, Value: text.Value(k) ?? text.Tilde(k))).Where(k => k.Value is not null).Select(k => new FrameworkAction(Framework, k.Key, k.Value!));

    public static RuleFilter Types(IEnumerable<string> types) => new AnyOf([.. types.Select(t => new RecordTypeIs(t))]);

    public static RuleFilter All(params RuleFilter?[] filters) => new AllOf([.. filters.OfType<RuleFilter>()]);

    // a Plugin|hex form, or an editor ID through the engine's editor-ID map
    private RuleFilter? Record(string reference) =>
        reference.Contains('|', StringComparison.Ordinal)
            ? SkyPatcherForms.Resolve(reference, modlist) is { } form ? new FormIs(form) : null
            : editorIds && reference.Length > 0 ? new TextMatches(TextSource.EditorId, TextMatch.Equals, reference, TextCase.AsciiInsensitive) : null;
}
