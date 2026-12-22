// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Bos;

/// <summary>Where a reference is placed in the editor, as BOS's conditions see it (ConditionalData.cpp:30-124): the cell, its location and the
/// locations above it, its regions and worldspace.</summary>
internal sealed class BosPlace
{
    private readonly IModlistContext _modlist;
    private readonly IReadOnlyList<string> _types;
    private readonly IRecordContext? _base;
    private readonly IRecordContext? _cell;
    private readonly List<IRecordContext> _locations = [];
    private readonly IReadOnlySet<FormKey> _regions;
    private readonly List<IRecordContext> _worldspaces = [];

    /// <param name="reference">The reference.</param>
    /// <param name="modlist">Gives its placement and the records around it.</param>
    /// <param name="types">The record types the version has conditions for.</param>
    public BosPlace(IRecordContext reference, IModlistContext modlist, IReadOnlyList<string> types)
    {
        _modlist = modlist;
        _types = types;
        _base = reference.Link(RecordLink.BaseObject) is { } baseObject ? Any(baseObject) : null;
        var placement = modlist.Placement(reference.FormKey);
        _cell = placement is null ? null : modlist.Record(placement.Cell, "Cell");
        _regions = _cell?.Entries(RecordList.Regions) ?? new HashSet<FormKey>();
        for (var location = _cell?.Link(RecordLink.Location); location is { } key && _locations.Count < 64; location = _locations[^1].Link(RecordLink.ParentLocation))
        {
            if (modlist.Record(key, "Location") is not { } found)
            {
                break;
            }
            _locations.Add(found);
        }
        if (placement?.Worldspace is { } worldspace && modlist.Record(worldspace, "Worldspace") is { } world)
        {
            _worldspaces.Add(world);
            if (world.Link(RecordLink.ParentWorldspace) is { } parent && modlist.Record(parent, "Worldspace") is { } parentWorld)
            {
                _worldspaces.Add(parentWorld);
            }
        }
    }

    /// <summary>Whether the reference's cell has an encounter zone, which cancels a swap to a leveled list.</summary>
    public bool InEncounterZone => _cell?.Link(RecordLink.EncounterZone) is not null;

    /// <summary>Whether a conditional section's conditions hold; null when that cannot be told.</summary>
    public bool? Holds(BosFilter filter) =>
        All([
            filter.Groups.Count == 0 ? true : Any(filter.Groups.Select(g => All(g.Select(c => c.Negated ? !Holds(c) : Holds(c))))),
            .. filter.Any.Where(c => c.Negated).Select(c => !Holds(c)),
            .. filter.Any.Where(c => !c.Negated).GroupBy(c => c.Partial).Select(g => Any(g.Select(Holds))),
        ]);

    private static bool? All(IEnumerable<bool?> parts)
    {
        bool? all = true;
        foreach (var part in parts)
        {
            if (part == false)
            {
                return false;
            }
            all &= part;
        }
        return all;
    }

    private static bool? Any(IEnumerable<bool?> parts) => !All(parts.Select(p => !p));

    private bool? Holds(BosCondition condition) =>
        condition.Partial ? HasKeyword(k => k.Contains(condition.Text, StringComparison.OrdinalIgnoreCase))
        : condition.Form is { } form ? Holds(form, condition.Type, [])
        : Named(condition.Text);

    // the lists already gone into end one that holds itself
    private bool? Holds(FormKey form, string? type, IReadOnlyList<FormKey> lists) => type switch
    {
        "Location" => _locations.Exists(l => l.FormKey == form),
        "Region" => _regions.Contains(form),
        // whether the reference's own keywords count its base's is not known from BOS's source
        "Keyword" => _locations.Count > 0 && _locations[0].Keywords.Contains(form) ? true
            : _base?.Keywords.Contains(form) == true ? null : false,
        "Cell" => _cell?.FormKey == form,
        "Worldspace" => _worldspaces.Exists(w => w.FormKey == form),
        "FormList" => !lists.Contains(form)
            && _modlist.Record(form, "FormList")?.FormListItems is { } items ? Any(items.Select(i => Holds(i, BosCondition.TypeOf(i, _modlist, _types), [.. lists, form]))) : false,
        _ => false,
    };

    // a name no form has: the cell's editor ID in any case, or a keyword of the location or the base in exact case; a worldspace's editor ID
    // too, which the game finds as the worldspace where the editor ID index here does not
    private bool Named(string name) =>
        _cell?.EditorId?.Equals(name, StringComparison.OrdinalIgnoreCase) == true
        || (_types.Contains("Worldspace") && _worldspaces.Exists(w => w.EditorId?.Equals(name, StringComparison.OrdinalIgnoreCase) == true))
        || HasKeyword(k => k == name);

    private bool HasKeyword(Func<string, bool> named) =>
        new[] { _locations.FirstOrDefault(), _base }.SelectMany(r => r?.Keywords ?? Enumerable.Empty<FormKey>()).Any(k => _modlist.KeywordEditorId(k) is { } name && named(name));

    // the base object, of whatever type it is
    private IRecordContext? Any(FormKey form) =>
        BosPlan.BoundType(form, _modlist) is { } type ? _modlist.Record(form, type) : null;
}
