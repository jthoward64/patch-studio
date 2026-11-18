// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Flm;

/// <summary>FLM's collections with their keywords looked up as FLM does after its second pass, and the records each takes
/// (Manipulator.hpp:969-1141).</summary>
internal sealed class FlmCollections
{
    // in the order first stored; a collection whose filter is not met keeps its keywords and is still matched
    private readonly Dictionary<string, (List<KeywordRef> Required, List<KeywordRef> Excluded)> _keywords = [with(StringComparer.Ordinal)];
    private readonly HashSet<string> _registered = [with(StringComparer.Ordinal)];
    private readonly HashSet<string> _formTypes = [with(StringComparer.Ordinal)];

    // each name's form type: the registered line's, else the first line's that stored keywords
    private readonly Dictionary<string, string> _formTypeOf = [with(StringComparer.Ordinal)];
    private readonly IModlistContext _modlist;

    private FlmCollections(IModlistContext modlist) => _modlist = modlist;

    /// <summary>The record types FLM scans, in its order; armor twice when a magiceffect collection is registered beside an armor one.</summary>
    public IReadOnlyList<string> Scanned => [.. FlmFormTypes.Scanned.Where(s => _formTypes.Contains(s.FormType)).Select(s => s.RecordType)];

    /// <summary>Whether <c>#name</c> can find the collection: it is registered, or it was stored and may be given members.</summary>
    public bool Declares(string name) => _registered.Contains(name) || _keywords.ContainsKey(name);

    public static FlmCollections Resolve(IReadOnlyList<FlmEntry.Collection> collections, IModlistContext modlist)
    {
        var resolved = new FlmCollections(modlist);
        foreach (var collection in collections.Where(c => !resolved._registered.Contains(c.Name)))
        {
            if (!resolved.Store(collection, modlist))
            {
                continue;
            }
            resolved._formTypeOf.TryAdd(collection.Name, collection.FormType);
            if (collection.Filter != FlmFilterResult.Met)
            {
                continue;
            }
            resolved._formTypeOf[collection.Name] = collection.FormType;
            resolved._formTypes.Add(collection.FormType);
            resolved._registered.Add(collection.Name);
        }
        return resolved;
    }

    /// <summary>A collection's line as FLM would read it to the same effect: <c>Name|FormType|Keyword,-Keyword</c>, keywords by editor ID
    /// where that names them alone.</summary>
    public string Definition(string name)
    {
        var (required, excluded) = _keywords.GetValueOrDefault(name, ([], []));
        IEnumerable<string> keywords = [.. required.Select(Written), .. excluded.Select(k => "-" + Written(k))];
        return $"{name}|{_formTypeOf.GetValueOrDefault(name, "armor")}|{string.Join(',', keywords)}";
    }

    /// <summary>The name a <see cref="Definition"/> starts with.</summary>
    public static string NameOf(string definition) => definition.Split('|')[0];

    private string Written(KeywordRef keyword) => keyword switch
    {
        KeywordForm form => Kit.FormRefs.UniqueEditorId(_modlist, form.FormKey) ?? Kit.FormRefs.Tilde(form.FormKey),
        RuntimeKeyword runtime => runtime.EditorId,
        _ => throw new System.Diagnostics.UnreachableException(),
    };

    /// <summary>The names of the stored collections, in the order <see cref="Match"/> gives their indexes.</summary>
    public IReadOnlyList<string> Names => [.. _keywords.Keys];

    /// <summary>The indexes in <see cref="Names"/> of the collections the record belongs to.</summary>
    public int[] Match(IRecordContext record)
    {
        // a record without keywords is never a member, even of a collection that only excludes
        if (record.Keywords.Count == 0 && (record is not EffectiveContext effective || effective.KeywordRefs.Count == 0))
        {
            return [];
        }
        List<int>? hits = null;
        var index = 0;
        foreach (var (required, excluded) in _keywords.Values)
        {
            if (required.All(k => Holds(record, k)) && !excluded.Any(k => Holds(record, k)))
            {
                (hits ??= []).Add(index);
            }
            index++;
        }
        return hits is null ? [] : [.. hits];
    }

    // keywords are added as read; one not found drops every keyword stored under the name, an earlier line's too
    private bool Store(FlmEntry.Collection collection, IModlistContext modlist)
    {
        foreach (var keyword in collection.Keywords)
        {
            if (Keyword(keyword.Keyword, modlist) is not { } found)
            {
                _keywords.Remove(collection.Name);
                return false;
            }
            if (!_keywords.TryGetValue(collection.Name, out var stored))
            {
                _keywords[collection.Name] = stored = ([], []);
            }
            (keyword.Excluded ? stored.Excluded : stored.Required).Add(found);
        }
        return true;
    }

    // an editor ID no plugin defines is taken as a keyword an earlier framework creates, which FLM's keyword cache holds
    private static KeywordRef? Keyword(FlmReference reference, IModlistContext modlist) => reference switch
    {
        FlmReference.EditorId { Text.Length: 0 } => null,
        FlmReference.EditorId named => modlist.FindKeyword(named.Text) is { } form ? new KeywordForm(form) : new RuntimeKeyword(named.Text),
        _ => reference.Resolve(modlist) is { } form && modlist.KeywordEditorId(form) is not null ? new KeywordForm(form) : null,
    };

    private static bool Holds(IRecordContext record, KeywordRef keyword) => keyword switch
    {
        KeywordForm form => record.Keywords.Contains(form.FormKey),
        RuntimeKeyword runtime => record.HasKeyword(runtime.EditorId),
        _ => false,
    };
}
