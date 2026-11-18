// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.OutfitKeywordTagger;

/// <summary>The keywords Outfit Keyword Tagger adds and removes on armors from the installed <c>Edits.json</c>.</summary>
internal sealed class EditsLayer : IRuntimeLayer
{
    private readonly IModlistContext _modlist;
    private readonly Dictionary<FormKey, (IReadOnlyList<string> Add, IReadOnlyList<string> Remove)> _armors = [];

    public EditsLayer(IModlistContext modlist)
    {
        _modlist = modlist;
        if (EditsFile.Read(modlist)?["armors"] is not System.Text.Json.Nodes.JsonObject armors)
        {
            return;
        }
        foreach (var (key, entry) in armors)
        {
            if (EditsFile.Form(key) is { } armor)
            {
                _armors[armor] = ([.. EditsFile.Strings(entry?["add"])], [.. EditsFile.Strings(entry?["remove"])]);
            }
        }
    }

    public RuntimeLayerInfo Info { get; } = new("Outfit Keyword Tagger", new HashSet<Type> { typeof(AddKeyword), typeof(RemoveKeyword) }, "Keywords Outfit Keyword Tagger changes on armors from Edits.json");

    public IReadOnlyList<string> Problems => [];

    // OKT adds first, then removes
    public IEnumerable<Edit> Expand(IRecordContext record)
    {
        if (record.RecordType != "Armor" || !_armors.TryGetValue(record.FormKey, out var edit))
        {
            return [];
        }
        var keywords = record.Keywords.ToHashSet();
        keywords.UnionWith(edit.Add.Select(k => EditsFile.Keyword(k, _modlist)).OfType<FormKey>());
        keywords.ExceptWith(edit.Remove.Select(k => EditsFile.Keyword(k, _modlist)).OfType<FormKey>());
        return
        [
            .. keywords.Where(k => !record.Keywords.Contains(k)).Select(k => new AddKeyword(record.FormKey, new KeywordForm(k))),
            .. record.Keywords.Where(k => !keywords.Contains(k)).Select(k => new RemoveKeyword(record.FormKey, new KeywordForm(k))),
        ];
    }
}
