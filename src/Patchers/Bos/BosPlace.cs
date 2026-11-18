// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Bos;

/// <summary>A condition looked up: a form of a type, or a name that resolves to none.</summary>
/// <param name="Condition">The condition as written.</param>
/// <param name="Form">The form it names; null for a name.</param>
/// <param name="Type">The form's record type; null for a name.</param>
internal sealed record BosResolvedCondition(BosCondition Condition, FormKey? Form, string? Type);

/// <summary>Where a reference is placed in the editor, as BOS's conditions see it (ConditionalData.cpp:30-124): the cell, its location and the
/// locations above it, its regions and worldspace.</summary>
internal sealed class BosPlace
{
    private readonly IModlistContext _modlist;
    private readonly IRecordContext? _base;
    private readonly IRecordContext? _cell;
    private readonly List<IRecordContext> _locations = [];
    private readonly IReadOnlySet<FormKey> _regions;
    private readonly List<IRecordContext> _worldspaces = [];

    public BosPlace(IRecordContext reference, IModlistContext modlist)
    {
        _modlist = modlist;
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

    /// <summary>Whether the conditions hold: none of the negated, and one of the others when there are any; null when that cannot be told.</summary>
    public bool? Holds(IReadOnlyList<BosResolvedCondition> conditions)
    {
        var undecided = false;
        foreach (var condition in conditions.Where(c => c.Condition.Negated))
        {
            var holds = Holds(condition);
            if (holds == true)
            {
                return false;
            }
            undecided |= holds is null;
        }
        var positives = conditions.Where(c => !c.Condition.Negated).ToList();
        if (positives.Count == 0)
        {
            return undecided ? null : true;
        }
        var unknown = false;
        foreach (var condition in positives)
        {
            var holds = Holds(condition);
            if (holds == true)
            {
                return undecided ? null : true;
            }
            unknown |= holds is null;
        }
        return unknown || undecided ? null : false;
    }

    private bool? Holds(BosResolvedCondition condition) => condition.Type switch
    {
        "Location" => _locations.Exists(l => l.FormKey == condition.Form),
        "Region" => _regions.Contains(condition.Form!.Value),
        // whether the reference's own keywords count its base's is not known from BOS's source
        "Keyword" => _locations.Count > 0 && _locations[0].Keywords.Contains(condition.Form!.Value) ? true
            : _base?.Keywords.Contains(condition.Form!.Value) == true ? null : false,
        "Cell" => _cell?.FormKey == condition.Form,
        "Worldspace" => _worldspaces.Exists(w => w.FormKey == condition.Form),
        null => Named(condition.Condition.Text),
        _ => false,
    };

    // a name no form has: the cell's editor ID in any case, or a keyword of the location or the base in exact case; a worldspace's editor ID
    // too, which the game finds as the worldspace where the editor ID index here does not
    private bool Named(string name) =>
        _cell?.EditorId?.Equals(name, StringComparison.OrdinalIgnoreCase) == true
        || _worldspaces.Exists(w => w.EditorId?.Equals(name, StringComparison.OrdinalIgnoreCase) == true)
        || (_locations.Count > 0 && _locations[0].Keywords.Any(k => _modlist.KeywordEditorId(k) == name))
        || _base?.Keywords.Any(k => _modlist.KeywordEditorId(k) == name) == true;

    // the base object, of whatever type it is
    private IRecordContext? Any(FormKey form) =>
        BosPlan.Bound.Select(t => _modlist.IsRecordType(form, t) == true ? _modlist.Record(form, t) : null).FirstOrDefault(r => r is not null);
}
