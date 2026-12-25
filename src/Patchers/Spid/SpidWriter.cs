// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>Writes what SPID can give NPCs as SPID lines filtered to the NPCs by form: keywords, items, factions and perks at rank 1, spells,
/// shouts, packages, outfits and skins; the project's NPC rules as lines with string, plugin and level filters; lines carried as written are written
/// back as they were.</summary>
/// <remarks>Lines are already in SPID's sanitized form, which it would otherwise write back into the file.</remarks>
public sealed class SpidWriter : IWriter
{
    private readonly IModlistContext _modlist;
    private readonly SpidGame _game;
    private readonly Lazy<bool> _editorIds;

    internal SpidWriter(IModlistContext modlist, SpidGame game)
    {
        _modlist = modlist;
        _game = game;
        _editorIds = new(() => game.NpcEditorIds(modlist));
    }

    public WriterInfo Info { get; } = SpidFramework.Identity.Writer(Strings.WriterDescription);

    // SPID's form filter also matches NPCs using a listed one as a template
    public bool CanExpress(Edit edit, IRecordContext target) => target.RecordType == "Npc" && edit.Change switch
    {
        FrameworkAction { Framework: SpidFramework.Id } => true,
        var change => Writable(target.FormKey) && Given(change, target) is not null,
    };

    // as SPID's own parsing of the line finds it
    public RuleFilter? AsRead(WrittenRule rule)
    {
        if (rule.Changes.Count == 0 || rule.Changes.Any(c => Line(rule, c) is null))
        {
            return null;
        }
        var line = Line(rule, rule.Changes[0])!;
        var equals = line.IndexOf(" = ", StringComparison.Ordinal);
        return SpidLineParser.Parse(line[..equals], line[(equals + 3)..], new RuleSource("", 0), _game) is { } entry ? SpidReading.Of(entry, _modlist, _editorIds.Value) : null;
    }

    // the key and form a change gives, and the sections after the filters; null for one SPID cannot give
    private (string Head, string Tail)? Given(Change change, IRecordContext? target) => change switch
    {
        AddKeyword add when Writable(add.Keyword) => ($"Keyword = {FormRefs.KeywordText(_modlist, add.Keyword, ReadsAsWritten)}", ""),
        // SPID splits a count at '-' and skips the line of a negative one (LookupConfigs.h:559-571)
        DistributeItem { Count: >= 0 } item when Writable(item.Item) => ($"Item = {FormRefs.Tilde(item.Item)}", string.Create(CultureInfo.InvariantCulture, $"|NONE|{item.Count}")),
        AddEntry add when Key(add, target) is { } type => ($"{type} = {FormRefs.Tilde(add.Form)}", ""),
        SetLink set when Key(set, target) is { } type => ($"{type} = {FormRefs.Tilde(set.Value!.Value)}", ""),
        _ => null,
    };

    // a keyword the load order lacks SPID creates from its editor ID (FormData.h, find_or_create_keyword), so it must survive SPID's line parsing
    private bool Writable(KeywordRef keyword) =>
        FormRefs.Resolve(_modlist, keyword) is { } form
            ? Writable(form) || FormRefs.KeywordText(_modlist, keyword, ReadsAsWritten) != FormRefs.Tilde(form)
            : keyword is RuntimeKeyword { EditorId: var id } && ReadsAsWritten(id);

    private static bool Writable(Mutagen.Bethesda.Plugins.FormKey form) => FormRefs.Writable(form, ",+~") && SpidText.Sanitize(FormRefs.Tilde(form)) == FormRefs.Tilde(form);

    // an editor ID SPID's sanitizing leaves alone and its get_record takes for one, not a plugin or a form ID
    private static bool ReadsAsWritten(string editorId) =>
        FormRefs.IsPlainEditorId(editorId) && SpidText.Sanitize(editorId) == editorId && SpidReference.Parse(editorId) is SpidReference.EditorId;

    private string? Key(Change change, IRecordContext? target) => change switch
    {
        // SPID cannot take anything away, and joins factions and gives perks at rank 1 (Distribute.cpp:21-34)
        AddEntry { List: RecordList.Factions, Rank: 1 } add when Is(add.Form, "Faction") => "Faction",
        AddEntry { List: RecordList.Perks, Rank: 0 or 1 } add when Is(add.Form, "Perk") => "Perk",
        AddEntry { List: RecordList.Spells } add when Is(add.Form, "Spell") || Is(add.Form, "LeveledSpell") => "Spell",
        AddEntry { List: RecordList.Spells } add when Is(add.Form, "Shout") => "Shout",
        AddEntry { List: RecordList.Packages } add when Is(add.Form, "Package") => "Package",
        // where the build gives an outfit only to an NPC with a default outfit, never by a rule
        SetLink { Link: RecordLink.DefaultOutfit, Value: { } outfit } when Is(outfit, "Outfit") && (!_game.OutfitNeedsDefault || target?.Link(RecordLink.DefaultOutfit) is not null) => "Outfit",
        SetLink { Link: RecordLink.SleepOutfit, Value: { } outfit } when Is(outfit, "Outfit") => "SleepOutfit",
        SetLink { Link: RecordLink.Skin, Value: { } skin } when Is(skin, "Armor") => "Skin",
        _ => null,
    };

    private bool Is(Mutagen.Bethesda.Plugins.FormKey form, string recordType) => Writable(form) && _modlist.IsActive(form.ModKey) && _modlist.IsRecordType(form, recordType) == true;

    // the rule's line for one change; null when SPID cannot say it as written
    private string? Line(WrittenRule rule, Change change)
    {
        if (rule.RecordType != "Npc" || Given(change, null) is not { } given || Filters(rule) is not { } filters)
        {
            return null;
        }
        var line = $"{given.Head}|{filters}{given.Tail}";
        var value = line[(line.IndexOf(" = ", StringComparison.Ordinal) + 3)..];
        return SpidText.Sanitize(value) == value ? line : null;
    }

    // string, form and level sections: a lone keyword is one of; beside others, every one of is a '+' group, repeated when alone (LookupConfigs.h:369-397)
    private string? Filters(WrittenRule rule)
    {
        if (LineFilter.Of(rule.Filter, "Npc") is not { Slots.Count: 0 } filter || Levels(filter.Ranges) is not { } levels
            || filter.Plugins.Any(p => !p.Contains(".es", StringComparison.Ordinal) || p.Any(c => c is ',' or '|' or '+' or '~') || p.StartsWith('-', StringComparison.Ordinal)))
        {
            return null;
        }
        var (all, any, none) = (filter.All.Select(Text).ToList(), filter.Any.Select(Text).ToList(), filter.None.Select(Text).ToList());
        if (all.Concat(any).Concat(none).Any(t => t is null))
        {
            return null;
        }
        List<string> strings = [];
        if (all.Count > 0)
        {
            strings.Add(all.Count == 1 && any.Count == 0 ? all[0]! : string.Join('+', all.Count == 1 ? [all[0], all[0]] : all));
        }
        strings.AddRange(any!);
        strings.AddRange(none.Select(n => "-" + n));
        return $"{Section(strings)}|{Section(filter.Plugins)}|{levels}";
    }

    // the editor ID SPID's string filters find the keyword by
    private string? Text(Mutagen.Bethesda.Plugins.FormKey keyword) =>
        FormRefs.UniqueEditorId(_modlist, keyword) is { } id && FormRefs.IsPlainEditorId(id) && !id.Contains('+', StringComparison.Ordinal) && id[0] is not ('-' or '*') ? id : null;

    // actor level only, in whole levels as SPID reads them (LookupConfigs.h:436-485)
    private static string? Levels(IReadOnlyList<InRange> ranges)
    {
        if (ranges.Count == 0)
        {
            return "NONE";
        }
        if (ranges is not [{ Field: RecordField.Level } range] || !Whole(range.Min) || !Whole(range.Max))
        {
            return null;
        }
        var min = ((int?)range.Min ?? 0).ToString(CultureInfo.InvariantCulture);
        return range.Max is { } max ? $"{min}/{((int)max).ToString(CultureInfo.InvariantCulture)}" : min;
    }

    private static bool Whole(double? bound) => bound is not { } value || (value == Math.Floor(value) && value is >= 0 and < ushort.MaxValue);

    private static string Section(IEnumerable<string> pieces) => string.Join(',', pieces) is { Length: > 0 } joined ? joined : "NONE";

    public WriteResult Write(WriteRequest request)
    {
        // one line per distributed form and count, listing the NPCs
        var lines = new Dictionary<(string Head, string Tail), SortedSet<string>>();
        var carried = new SortedSet<string>(StringComparer.Ordinal);
        var missing = new HashSet<Mutagen.Bethesda.Plugins.FormKey>();
        var problems = new List<Problem>();
        foreach (var edit in request.Edits)
        {
            if (edit.Change is FrameworkAction action)
            {
                carried.Add($"{action.Key} = {action.Value}");
                continue;
            }
            if (request.Records.GetValueOrDefault(edit.Target) is not { } target)
            {
                if (missing.Add(edit.Target))
                {
                    problems.Add(new NotWritable(edit.Target));
                }
                continue;
            }
            if (Given(edit.Change, target) is not { } given)
            {
                continue;
            }
            if (!lines.TryGetValue(given, out var npcs))
            {
                lines[given] = npcs = [with(StringComparer.Ordinal)];
            }
            npcs.Add(FormRefs.Tilde(edit.Target));
        }

        return WrittenConfigs.WriteRoot(
            request,
            SpidFiles.Tag,
            [
                .. lines.OrderBy(l => l.Key.Head + l.Key.Tail, StringComparer.Ordinal).SelectMany(l => l.Value.Chunk(WrittenConfigs.FormsPerLine)
                    .Select(chunk => $"{l.Key.Head}|NONE|{string.Join(',', chunk)}{(l.Key.Tail.Length > 0 ? "|NONE" + l.Key.Tail : "")}")),
                .. (request.Rules ?? []).SelectMany(rule => rule.Changes.Select(c => Line(rule, c)!)),
                .. carried,
            ],
            problems);
    }
}
