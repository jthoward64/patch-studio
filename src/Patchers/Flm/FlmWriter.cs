// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Flm;

/// <summary>Writes form list additions as <c>FormList = list|forms</c> lines, and pairs added together as their pair key's lines.</summary>
public sealed class FlmWriter : IWriter
{
    private const int FormsPerLine = 100;

    public WriterInfo Info { get; } = new("flm", "FormList Manipulator", "A _FLM.ini adding forms to form lists at runtime.");

    public bool CanExpress(Edit edit, IRecordContext target) => edit.Change is AddToFormList && target.RecordType == "FormList";

    public WriteResult Write(WriteRequest request)
    {
        var fileName = request.Name + "_FLM.ini";
        Directory.CreateDirectory(request.OutputDirectory);
        var adds = request.Edits.Where(e => e.Change is AddToFormList)
            .Select(e => (e.Target, Add: (AddToFormList)e.Change, Pair: PairLine(request, e.Target, (AddToFormList)e.Change)))
            .ToList();
        var pairs = adds.Select(a => a.Pair).OfType<string>().Distinct().Order(StringComparer.Ordinal);
        var lists = adds.Where(a => a.Pair is null)
            .GroupBy(a => a.Target)
            .OrderBy(g => FormRefs.Tilde(g.Key), StringComparer.Ordinal)
            .SelectMany(g => g.Select(a => FormRefs.Tilde(a.Add.Item)).Distinct().Order(StringComparer.Ordinal).Chunk(FormsPerLine)
                .Select(chunk => $"FormList = {FormRefs.Tilde(g.Key)}|{string.Join(", ", chunk)}"));
        File.WriteAllLines(Path.Combine(request.OutputDirectory, fileName), ["; Written by PatchStudio", .. pairs, .. lists]);
        return new WriteResult([fileName], []);
    }

    // either half of a pair writes the same line; a pair of two lists no pair key adds to is written as plain additions
    private static string? PairLine(WriteRequest request, FormKey target, AddToFormList add)
    {
        if (add.Pair is not { } pair)
        {
            return null;
        }
        var targetId = EditorId(request, target);
        var partnerId = EditorId(request, pair.List);
        return FlmPair.Of(targetId, partnerId) is { } forward ? $"{forward.Key} = {FormRefs.Tilde(add.Item)}|{FormRefs.Tilde(pair.Item)}"
            : FlmPair.Of(partnerId, targetId) is { } backward ? $"{backward.Key} = {FormRefs.Tilde(pair.Item)}|{FormRefs.Tilde(add.Item)}"
            : null;
    }

    private static string? EditorId(WriteRequest request, FormKey list) =>
        request.Records.GetValueOrDefault(list)?.EditorId ?? request.Modlist.Record(list, "FormList")?.EditorId;
}
