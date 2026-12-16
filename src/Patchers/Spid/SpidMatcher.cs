// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Spid;

/// <summary>What SPID's filters read beyond one NPC, looked up once for every NPC: races, form types and form lists' members.</summary>
/// <param name="modlist">The load order.</param>
/// <param name="races">Each race as the frameworks before SPID leave it.</param>
/// <param name="game">The build matching.</param>
/// <param name="records">Form lists as the frameworks before SPID leave them; the load order's when null.</param>
internal sealed class SpidMatcher(IModlistContext modlist, IReadOnlyDictionary<FormKey, IRecordContext> races, SpidGame game, IRuntimeRecords? records = null)
{
    private readonly ConcurrentDictionary<FormKey, SpidFilterForm> _types = [];
    private readonly ConcurrentDictionary<FormKey, SpidFilterForm[]> _members = [];

    public IModlistContext Modlist => modlist;

    public bool EditorIds { get; } = game.NpcEditorIds(modlist);

    /// <summary>The NPC's race as the frameworks before SPID leave it.</summary>
    public IRecordContext? Race(IRecordContext npc) => npc.Link(RecordLink.Race) is { } key ? races.GetValueOrDefault(key) : null;

    /// <summary>A form's type among those SPID matches, worked out once.</summary>
    public SpidFilterForm Classify(FormKey form) => _types.GetOrAdd(form, f => SpidFilterForm.Classify(f, modlist, game));

    /// <summary>A form list's members with their types, read once.</summary>
    public SpidFilterForm[] Members(FormKey list) => _members.GetOrAdd(list, l =>
        (records?.Record(l, "FormList") ?? modlist.Record(l, "FormList"))?.FormListItems is { } items ? [.. items.Select(Classify)] : []);

    /// <summary>The state an NPC is matched against while SPID distributes to it.</summary>
    /// <param name="npc">The NPC as Edits, earlier frameworks and SPID's distributions so far leave it.</param>
    public SpidNpc For(IRecordContext npc) => new(this, npc);
}
