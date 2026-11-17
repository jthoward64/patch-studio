// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>Writes NPC keywords and items as SPID lines filtered to the NPCs by form.</summary>
/// <remarks>Lines are already in SPID's sanitized form, which it would otherwise write back into the file.</remarks>
public sealed class SpidWriter(IModlistContext modlist) : IWriter
{
    private const int FormsPerLine = 100;

    public WriterInfo Info { get; } = new("spid", "Spell Perk Item Distributor", "A _DISTR.ini distributing keywords and items to NPCs at runtime.");

    // SPID's form filter also matches NPCs using a listed one as a template; a keyword the load order lacks SPID creates
    // from its editor ID (FormData.h, find_or_create_keyword), so it must survive SPID's line parsing
    public bool CanExpress(Edit edit, IRecordContext target) => target.RecordType == "Npc" && edit switch
    {
        AddKeyword add => FormRefs.Resolve(modlist, add.Keyword) is not null || (add.Keyword is RuntimeKeyword { EditorId: var id } && Creatable(id)),
        DistributeItem => true,
        _ => false,
    };

    private static bool Creatable(string editorId) =>
        editorId.Length > 0 && !editorId.Any(c => c is '|' or ',' or '~' || char.IsWhiteSpace(c))
        && !editorId.StartsWith("0x", StringComparison.OrdinalIgnoreCase);

    public WriteResult Write(WriteRequest request)
    {
        // one line per distributed form and count, listing the NPCs
        var lines = new Dictionary<(string Head, string Tail), SortedSet<string>>();
        foreach (var edit in request.Edits)
        {
            (string Head, string Tail)? key = edit switch
            {
                AddKeyword add => ($"Keyword = {Keyword(add.Keyword)}|NONE|", ""),
                DistributeItem item => ($"Item = {FormRefs.Tilde(item.Item)}|NONE|", $"|NONE|NONE|{item.Count}"),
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
            ]);
        return new WriteResult([fileName], []);
    }

    // SPID's reference prefers editor IDs, which survive merging and compaction
    private string Keyword(KeywordRef keyword) =>
        FormRefs.Resolve(modlist, keyword) is { } form ? FormRefs.UniqueEditorId(modlist, form) ?? FormRefs.Tilde(form) : ((RuntimeKeyword)keyword).EditorId;
}
