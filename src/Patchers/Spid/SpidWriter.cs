// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>Writes what SPID can give NPCs as SPID lines filtered to the NPCs by form: keywords, items, factions and perks at rank 1, spells,
/// shouts, packages, outfits and skins; lines carried as written are written back as they were.</summary>
/// <remarks>Lines are already in SPID's sanitized form, which it would otherwise write back into the file.</remarks>
public sealed class SpidWriter(IModlistContext modlist) : IWriter
{
    private const int FormsPerLine = 100;

    public WriterInfo Info { get; } = new("spid", "Spell Perk Item Distributor", "A _DISTR.ini distributing keywords, items, factions, perks, spells, packages and outfits to NPCs at runtime.");

    // SPID's form filter also matches NPCs using a listed one as a template; a keyword the load order lacks SPID creates
    // from its editor ID (FormData.h, find_or_create_keyword), so it must survive SPID's line parsing
    public bool CanExpress(Edit edit, IRecordContext target) => target.RecordType == "Npc" && edit.Change switch
    {
        AddKeyword add => FormRefs.Resolve(modlist, add.Keyword) is not null || (add.Keyword is RuntimeKeyword { EditorId: var id } && FormRefs.IsPlainEditorId(id)),
        DistributeItem => true,
        // SPID cannot take anything away, and joins factions and gives perks at rank 1 (Distribute.cpp:21-34)
        AddEntry add => Key(add, target) is not null,
        SetLink set => Key(set, target) is not null,
        FrameworkAction { Framework: SpidResolved.Framework } => true,
        _ => false,
    };

    private string? Key(Change change, IRecordContext target) => change switch
    {
        AddEntry { List: RecordList.Factions, Rank: 1 } add when Is(add.Form, "Faction") => "Faction",
        AddEntry { List: RecordList.Perks, Rank: 0 or 1 } add when Is(add.Form, "Perk") => "Perk",
        AddEntry { List: RecordList.Spells } add when Is(add.Form, "Spell") || Is(add.Form, "LeveledSpell") => "Spell",
        AddEntry { List: RecordList.Spells } add when Is(add.Form, "Shout") => "Shout",
        AddEntry { List: RecordList.Packages } add when Is(add.Form, "Package") => "Package",
        // an outfit is given only to an NPC with a default outfit (OutfitManager.cpp:106-150)
        SetLink { Link: RecordLink.DefaultOutfit, Value: { } outfit } when Is(outfit, "Outfit") && target.Link(RecordLink.DefaultOutfit) is not null => "Outfit",
        SetLink { Link: RecordLink.SleepOutfit, Value: { } outfit } when Is(outfit, "Outfit") => "SleepOutfit",
        SetLink { Link: RecordLink.Skin, Value: { } skin } when Is(skin, "Armor") => "Skin",
        _ => null,
    };

    private bool Is(Mutagen.Bethesda.Plugins.FormKey form, string recordType) => modlist.IsActive(form.ModKey) && modlist.IsRecordType(form, recordType) == true;

    public WriteResult Write(WriteRequest request)
    {
        // one line per distributed form and count, listing the NPCs
        var lines = new Dictionary<(string Head, string Tail), SortedSet<string>>();
        var carried = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var edit in request.Edits)
        {
            if (edit.Change is FrameworkAction action)
            {
                carried.Add($"{action.Key} = {action.Value}");
                continue;
            }
            var target = request.Records.GetValueOrDefault(edit.Target);
            (string Head, string Tail)? key = edit.Change switch
            {
                AddKeyword add => ($"Keyword = {Keyword(add.Keyword)}|NONE|", ""),
                DistributeItem item => ($"Item = {FormRefs.Tilde(item.Item)}|NONE|", $"|NONE|NONE|{item.Count}"),
                AddEntry add when target is not null && Key(add, target) is { } type => ($"{type} = {FormRefs.Tilde(add.Form)}|NONE|", ""),
                SetLink set when target is not null && Key(set, target) is { } type => ($"{type} = {FormRefs.Tilde(set.Value!.Value)}|NONE|", ""),
                _ => null,
            };
            if (key is not { } line)
            {
                continue;
            }
            if (!lines.TryGetValue(line, out var npcs))
            {
                lines[line] = npcs = [with(StringComparer.Ordinal)];
            }
            npcs.Add(FormRefs.Tilde(edit.Target));
        }

        var fileName = request.Name + "_DISTR.ini";
        Directory.CreateDirectory(request.OutputDirectory);
        File.WriteAllLines(
            Path.Combine(request.OutputDirectory, fileName),
            [
                "; Written by PatchStudio",
                .. lines.OrderBy(l => l.Key.Head + l.Key.Tail, StringComparer.Ordinal)
                    .SelectMany(l => l.Value.Chunk(FormsPerLine).Select(chunk => l.Key.Head + string.Join(',', chunk) + l.Key.Tail)),
                .. carried,
            ]);
        return new WriteResult([fileName], []);
    }

    // SPID's reference prefers editor IDs, which survive merging and compaction
    private string Keyword(KeywordRef keyword) =>
        FormRefs.Resolve(modlist, keyword) is { } form ? FormRefs.UniqueEditorId(modlist, form) ?? FormRefs.Tilde(form) : ((RuntimeKeyword)keyword).EditorId;
}
