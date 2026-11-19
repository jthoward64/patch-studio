// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>Every editor ID any record in a load order carries, read once on first use.</summary>
public sealed class EditorIdIndex(GameData data, IReadOnlyList<RecordKind> kinds)
{
    /// <summary>Record types left out: costly to read, and no framework names them by editor ID.</summary>
    public static IReadOnlySet<string> Unindexed { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "Cell", "Worldspace", "Quest", "Scene", "DialogTopic", "DialogResponses", "Landscape", "NavigationMesh",
    };

    private readonly Lazy<Dictionary<string, List<FormKey>>> _forms = new(() => Read(data, [.. kinds.Where(k => !Unindexed.Contains(k.Name))]));

    /// <summary>The forms a record of which carries this editor ID, in any case, by the load order position of each form's first such record.</summary>
    public IReadOnlyList<FormKey> Named(string editorId) => _forms.Value.TryGetValue(editorId, out var forms) ? forms : [];

    private static Dictionary<string, List<FormKey>> Read(GameData data, IReadOnlyList<RecordKind> kinds)
    {
        var reader = new PluginReader(data);
        var plugins = data.LoadOrder.Active.Select(p => p.ModKey).ToList();
        var perPlugin = new List<(FormKey Form, string? EditorId)>?[plugins.Count];
        // an unreadable plugin's records are missing here as in every catalog
        Parallel.For(0, plugins.Count, i => perPlugin[i] = Untrusted.Try(() => ReadPlugin(reader, plugins[i], kinds)));
        var forms = new Dictionary<string, List<FormKey>>(StringComparer.OrdinalIgnoreCase);
        foreach (var records in perPlugin)
        {
            foreach (var (form, editorId) in records ?? [])
            {
                if (editorId is not { Length: > 0 })
                {
                    continue;
                }
                if (!forms.TryGetValue(editorId, out var named))
                {
                    forms[editorId] = named = [];
                }
                if (!named.Contains(form))
                {
                    named.Add(form);
                }
            }
        }
        return forms;
    }

    private static List<(FormKey, string?)> ReadPlugin(PluginReader reader, ModKey plugin, IReadOnlyList<RecordKind> kinds)
    {
        using var mod = reader.Open(plugin);
        return [.. kinds.SelectMany(k => k.In(mod)).Select(r => (r.FormKey, r.EditorID))];
    }
}
