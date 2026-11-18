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

    public bool CanExpress(Edit edit, IRecordContext target) =>
        edit.Change is AddToFormList or FrameworkAction { Framework: FlmRules.Framework } && target.RecordType == "FormList";

    public WriteResult Write(WriteRequest request)
    {
        var fileName = request.Name + "_FLM.ini";
        Directory.CreateDirectory(request.OutputDirectory);
        var actions = request.Edits.Where(e => e.Change is FrameworkAction).Select(e => (e.Target, Action: (FrameworkAction)e.Change)).ToList();
        var collections = Collections(actions.Where(a => a.Action.Key == FlmRules.CollectionKey).Select(a => a.Action.Value));
        var adds = request.Edits.Where(e => e.Change is AddToFormList)
            .Select(e => (e.Target, Add: (AddToFormList)e.Change, Pair: PairLine(request, e.Target, (AddToFormList)e.Change)))
            .ToList();
        var pairs = adds.Select(a => a.Pair).OfType<string>().Distinct().Order(StringComparer.Ordinal);
        // a list's items: forms, collections by name, and runtime form IDs as written
        var items = adds.Where(a => a.Pair is null).Select(a => (a.Target, Item: FormRefs.Tilde(a.Add.Item)))
            .Concat(actions.Where(a => a.Action.Key == FlmRules.CollectionKey).Select(a => (a.Target, Item: "#" + collections[a.Action.Value])))
            .Concat(actions.Where(a => a.Action.Key == FlmRules.RuntimeIdKey).Select(a => (a.Target, Item: a.Action.Value)));
        var lists = items
            .GroupBy(i => i.Target)
            .OrderBy(g => FormRefs.Tilde(g.Key), StringComparer.Ordinal)
            .SelectMany(g => g.Select(i => i.Item).Distinct().Order(StringComparer.Ordinal).Chunk(FormsPerLine)
                .Select(chunk => $"FormList = {FormRefs.Tilde(g.Key)}|{string.Join(", ", chunk)}"));
        var events = actions.Where(a => a.Action.Key == FlmRules.ModEventKey)
            .Select(a => a.Action.Value.Split('|', 2) is [var name, var forms] ? $"ModEvent = {name}|{FormRefs.Tilde(a.Target)}|{forms}" : null)
            .OfType<string>().Distinct().Order(StringComparer.Ordinal);
        // in the order they were named, which is the definitions' order
        var definitions = collections.Select(c => $"Collection = {c.Value}{c.Key[FlmCollections.NameOf(c.Key).Length..]}");
        File.WriteAllLines(Path.Combine(request.OutputDirectory, fileName), ["; Written by PatchStudio", .. definitions, .. pairs, .. lists, .. events]);
        return new WriteResult([fileName], []);
    }

    // each definition under its own name; a second definition of a name is written under a numbered one, since FLM keeps the first
    private static Dictionary<string, string> Collections(IEnumerable<string> definitions)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        var taken = new HashSet<string>(StringComparer.Ordinal);
        foreach (var definition in definitions.Distinct().Order(StringComparer.Ordinal))
        {
            var name = FlmCollections.NameOf(definition);
            var written = name;
            for (var n = 2; !taken.Add(written); n++)
            {
                written = $"{name}_{n}";
            }
            names[definition] = written;
        }
        return names;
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
