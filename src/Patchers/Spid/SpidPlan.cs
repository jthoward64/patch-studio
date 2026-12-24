// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Spid;

/// <summary>SPID's entries with their forms looked up, in the order it distributes them (LookupForms.cpp:12-75, Distribute.cpp:10-132).</summary>
internal sealed class SpidPlan
{
    private readonly IReadOnlyList<SpidCarried> _carried;

    private SpidPlan(IReadOnlyList<SpidResolved> resolved, IReadOnlyList<SpidKeywordNode> keywords, IReadOnlyList<IReadOnlyList<SpidMember>> groups, IReadOnlyList<SpidCarried> carried)
    {
        (Resolved, Keywords, _carried) = (resolved, keywords, carried);
        ByType = [.. resolved.Where(r => r.Change is not (AddKeyword or FrameworkAction)).GroupBy(r => r.Type).Select(g => (g.Key, (IReadOnlyList<SpidResolved>)[.. g]))];
        Partners = groups.SelectMany(g => g.Select(f => (Form: f, Others: g.Where(o => o != f))))
            .GroupBy(p => p.Form)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<SpidMember>)[.. g.SelectMany(p => p.Others).Distinct()]);
    }

    /// <summary>Every entry SPID keeps, each type's in its order: typed lines, then Spell lines, then Form lines.</summary>
    public IReadOnlyList<SpidResolved> Resolved { get; }

    /// <summary>The entries that are no keyword, by type in the order the types distribute.</summary>
    public IReadOnlyList<(SpidType Type, IReadOnlyList<SpidResolved> Lines)> ByType { get; }

    /// <summary>The keywords in dependency order.</summary>
    public IReadOnlyList<SpidKeywordNode> Keywords { get; }

    /// <summary>Each form of an exclusive group with the other forms of its groups.</summary>
    public IReadOnlyDictionary<SpidMember, IReadOnlyList<SpidMember>> Partners { get; }

    /// <summary>The entries as rules on NPCs, their filters kept as written, then the lines carried as written.</summary>
    public IReadOnlyList<Rule> Rules =>
    [
        .. Resolved.Select(r => new Rule(
            new AllOf([new RecordTypeIs("Npc"), new FrameworkFilter(SpidFramework.Id, "filters", string.Join('|', r.Entry.Value.Split('|').Skip(1)))]),
            [r.Change], r.Entry.Source)),
        .. _carried.Select(c => new Rule(new RecordTypeIs("Npc"), [new FrameworkAction(SpidFramework.Id, c.Key, c.Value)], c.Source)),
    ];

    public static SpidPlan Make(SpidConfig config, IModlistContext modlist)
    {
        var resolved = config.Resolved(modlist)
            .OfType<SpidResolved>()
            .Select((r, i) => (Resolved: r, Index: i))
            .OrderBy(r => config.Game.Rank(r.Resolved.Type))
            .ThenBy(r => Rank(r.Resolved.Entry))
            .ThenBy(r => r.Index)
            .Select(r => r.Resolved)
            .ToList();
        var keywords = SpidOrder.Of([.. resolved.Where(r => r.Change is AddKeyword)], modlist);
        return new SpidPlan(resolved, keywords, GroupsOf(config, modlist), config.Carried);
    }

    // a typed line's list comes first, then the Spell key's, then the Form key's
    private static int Rank(SpidEntry entry) => entry.Type switch
    {
        SpidType.Form => 2,
        SpidType.Spell => 1,
        _ => 0,
    };

    // lines of one name add to one group, a removal taking a form out again; empty groups are dropped (ExclusiveGroups.cpp:72-92)
    private static List<IReadOnlyList<SpidMember>> GroupsOf(SpidConfig config, IModlistContext modlist)
    {
        if (config.Groups.Count == 0)
        {
            return [];
        }
        var created = config.Entries.Where(e => e.Type is SpidType.Keyword or SpidType.Form)
            .Select(e => e.Form).OfType<SpidReference.EditorId>().Select(r => r.Text).Distinct(StringComparer.Ordinal).ToLookup(t => t, StringComparer.OrdinalIgnoreCase);
        var groups = new Dictionary<string, List<SpidMember>>(StringComparer.Ordinal);
        foreach (var line in config.Groups)
        {
            if (!groups.TryGetValue(line.Name, out var group))
            {
                groups[line.Name] = group = [];
            }
            foreach (var (reference, removed) in line.Forms)
            {
                if (Member(reference, created, modlist) is not { } member)
                {
                    continue;
                }
                if (removed)
                {
                    group.Remove(member);
                }
                else if (!group.Contains(member))
                {
                    group.Add(member);
                }
            }
        }
        return [.. groups.Values.Where(g => g.Count > 0)];
    }

    // groups are looked up after the lines' keywords are created (LookupForms.cpp:142-170): a name no plugin has is one of those in exact case, or
    // one KID may have created; a name nothing creates is on no NPC
    private static SpidMember? Member(SpidReference reference, ILookup<string, string> created, IModlistContext modlist)
    {
        if (reference.Form(modlist) is { } form)
        {
            return new SpidMember(form, modlist.KeywordEditorId(form));
        }
        return reference is SpidReference.EditorId { Text: { Length: > 0 } text } && (!created.Contains(text) || created[text].Contains(text, StringComparer.Ordinal))
            ? new SpidMember(null, text)
            : null;
    }
}
