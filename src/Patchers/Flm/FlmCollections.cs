// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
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

    private FlmCollections()
    {
    }

    /// <summary>The record types FLM scans, in its order; armor twice when a magiceffect collection is registered beside an armor one.</summary>
    public IReadOnlyList<string> Scanned => [.. FlmFormTypes.Scanned.Where(s => _formTypes.Contains(s.FormType)).Select(s => s.RecordType)];

    /// <summary>Whether <c>#name</c> can find the collection: it is registered, or it was stored and may be given members.</summary>
    public bool Declares(string name) => _registered.Contains(name) || _keywords.ContainsKey(name);

    public static FlmCollections Resolve(IReadOnlyList<FlmEntry.Collection> collections, IModlistContext modlist)
    {
        var resolved = new FlmCollections();
        foreach (var collection in collections.Where(c => !resolved._registered.Contains(c.Name)))
        {
            if (!resolved.Store(collection, modlist) || collection.Filter != FlmFilterResult.Met)
            {
                continue;
            }
            resolved._formTypes.Add(collection.FormType);
            resolved._registered.Add(collection.Name);
        }
        return resolved;
    }

    /// <summary>Each stored collection's members among every record of the scanned types, in FLM's order.</summary>
    /// <param name="records">The records as the frameworks before FLM leave them.</param>
    public IReadOnlyDictionary<string, IReadOnlyList<FormKey>> Members(IRuntimeRecords records)
    {
        var members = _keywords.Keys.ToDictionary(n => n, _ => new List<FormKey>(), StringComparer.Ordinal);
        foreach (var record in Scanned.SelectMany(records.All))
        {
            // a record without keywords is never a member, even of a collection that only excludes
            if (record.Keywords.Count == 0 && (record is not EffectiveContext effective || effective.KeywordRefs.Count == 0))
            {
                continue;
            }
            foreach (var (name, (required, excluded)) in _keywords)
            {
                if (required.All(k => Holds(record, k)) && !excluded.Any(k => Holds(record, k)))
                {
                    members[name].Add(record.FormKey);
                }
            }
        }
        return members.ToDictionary(m => m.Key, IReadOnlyList<FormKey> (m) => m.Value, StringComparer.Ordinal);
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
