// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.Records.Placement;

/// <summary>What places an item can be handed out from.</summary>
public enum PlaceKind
{
    /// <summary>A leveled list.</summary>
    List,

    /// <summary>A leveled list or container a vendor sells from.</summary>
    Vendor,

    /// <summary>A container.</summary>
    Container,
}

/// <summary>The modlist's leveled item lists and containers, each with what it holds and from what level; those of development and testing left out.</summary>
internal sealed partial class PlaceHolders
{
    private static readonly string[] Development = ["QA", "TEST", "DEBUG", "LOBOTOTEST"];

    private PlaceHolders(IReadOnlyDictionary<FormKey, PlaceKind> kinds, IReadOnlyDictionary<FormKey, IReadOnlyDictionary<FormKey, IReadOnlyList<short>>> held)
    {
        Kinds = kinds;
        Held = held;
    }

    public IReadOnlyDictionary<FormKey, PlaceKind> Kinds { get; }

    /// <summary>The holders of each item, each with the levels it holds it at; containers' at level 1.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlyDictionary<FormKey, IReadOnlyList<short>>> Held { get; }

    /// <param name="records">The modlist's records.</param>
    /// <param name="copyOf">The item a copy, such as an enchanted armor, is a copy of; null for an item of its own.</param>
    public static PlaceHolders Of(RecordResolver records, Func<FormKey, FormKey?> copyOf)
    {
        Dictionary<FormKey, PlaceKind> kinds = [];
        Dictionary<FormKey, Dictionary<FormKey, List<short>>> held = [];
        foreach (var (type, place) in new[] { ("LeveledItem", PlaceKind.List), ("Container", PlaceKind.Container) })
        {
            if (records.FindKind(type) is not { } kind)
            {
                continue;
            }
            var catalog = records.Catalog(kind);
            foreach (var (key, record) in records.Records(kind, catalog.Records))
            {
                var editorId = record.EditorID ?? "";
                if (Word().Split(editorId).Any(w => Development.Contains(w, StringComparer.OrdinalIgnoreCase)) || Copy().IsMatch(editorId))
                {
                    continue;
                }
                kinds[key] = editorId.Contains("vendor", StringComparison.OrdinalIgnoreCase) || editorId.Contains("merchant", StringComparison.OrdinalIgnoreCase) ? PlaceKind.Vendor : place;
                foreach (var (item, level, _) in RecordReaders.Of(record).Contents(record))
                {
                    var own = copyOf(item) ?? item;
                    var levels = held.TryGetValue(own, out var holders) ? holders : held[own] = [];
                    var at = levels.TryGetValue(key, out var list) ? list : levels[key] = [];
                    if (!at.Contains(level))
                    {
                        at.Add(level);
                    }
                }
            }
        }
        return new(kinds, held.ToDictionary(h => h.Key, h => (IReadOnlyDictionary<FormKey, IReadOnlyList<short>>)h.Value.ToDictionary(l => l.Key, l => (IReadOnlyList<short>)l.Value)));
    }

    [GeneratedRegex(@"(duplicate|copy)\d+$", RegexOptions.IgnoreCase)]
    private static partial Regex Copy();

    // between words of any case, an acronym and the word after it, and a word and its number
    [GeneratedRegex(@"[\W_]+|(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])|(?<=[A-Za-z])(?=\d)")]
    private static partial Regex Word();
}
