// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>Every winning record's editor ID in a load order, read once on first use.</summary>
public sealed class EditorIdIndex(GameData data, IReadOnlyList<RecordKind> kinds)
{
    /// <summary>Record types left out: costly to read, and no framework names them by editor ID.</summary>
    public static IReadOnlySet<string> Unindexed { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "Cell", "Worldspace", "Quest", "Scene", "DialogTopic", "DialogResponses", "Landscape", "NavigationMesh",
    };

    private readonly Lazy<Dictionary<string, FormKey>> _forms = new(() => Read(data, [.. kinds.Where(k => !Unindexed.Contains(k.Name))]));

    /// <summary>The form with this editor ID, in any case; of several, the one whose winning plugin loads last.</summary>
    public FormKey? Find(string editorId) => _forms.Value.TryGetValue(editorId, out var form) ? form : null;

    private static Dictionary<string, FormKey> Read(GameData data, IReadOnlyList<RecordKind> kinds)
    {
        var reader = new PluginReader(data);
        var plugins = data.LoadOrder.Active.Select(p => p.ModKey).ToList();
        var perPlugin = new List<(FormKey Form, string? EditorId)>?[plugins.Count];
        // an unreadable plugin's records are missing here as in every catalog
        Parallel.For(0, plugins.Count, i => perPlugin[i] = Untrusted.Try(() => ReadPlugin(reader, plugins[i], kinds)));
        var winners = new Dictionary<FormKey, (string? EditorId, int Plugin)>();
        for (var i = 0; i < plugins.Count; i++)
        {
            foreach (var (form, editorId) in perPlugin[i] ?? [])
            {
                winners[form] = (editorId, i);
            }
        }
        var forms = new Dictionary<string, (FormKey Form, int Plugin)>(StringComparer.OrdinalIgnoreCase);
        foreach (var (form, (editorId, plugin)) in winners)
        {
            if (editorId is { Length: > 0 } && (!forms.TryGetValue(editorId, out var earlier) || earlier.Plugin <= plugin))
            {
                forms[editorId] = (form, plugin);
            }
        }
        return forms.ToDictionary(f => f.Key, f => f.Value.Form, StringComparer.OrdinalIgnoreCase);
    }

    private static List<(FormKey, string?)> ReadPlugin(PluginReader reader, ModKey plugin, IReadOnlyList<RecordKind> kinds)
    {
        using var mod = reader.Open(plugin);
        return [.. kinds.SelectMany(k => mod.EnumerateMajorRecords(k.Getter)).Select(r => (r.FormKey, r.EditorID))];
    }
}
