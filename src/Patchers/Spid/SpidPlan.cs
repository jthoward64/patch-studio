// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Spid;

/// <summary>SPID's entries with their forms looked up, in the order it distributes them (LookupForms.cpp:12-75, Distribute.cpp:10-132).</summary>
internal sealed class SpidPlan
{
    private readonly IReadOnlyList<SpidCarried> _carried;

    private SpidPlan(IReadOnlyList<SpidResolved> resolved, IReadOnlyList<SpidKeywordNode> keywords, IReadOnlyList<IReadOnlyList<FormKey>> groups, IReadOnlyList<SpidCarried> carried)
    {
        (Resolved, Keywords, _carried) = (resolved, keywords, carried);
        ByType = [.. resolved.Where(r => r.Change is not (AddKeyword or FrameworkAction)).GroupBy(r => r.Type).OrderBy(g => g.Key).Select(g => (g.Key, (IReadOnlyList<SpidResolved>)[.. g]))];
        Partners = groups.SelectMany(g => g.Select(f => (Form: f, Others: g.Where(o => o != f))))
            .GroupBy(p => p.Form)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<FormKey>)[.. g.SelectMany(p => p.Others).Distinct()]);
    }

    /// <summary>Every entry SPID keeps, each type's in its order: typed lines, then Spell lines, then Form lines.</summary>
    public IReadOnlyList<SpidResolved> Resolved { get; }

    /// <summary>The entries that are no keyword, by type in the order the types distribute.</summary>
    public IReadOnlyList<(SpidType Type, IReadOnlyList<SpidResolved> Lines)> ByType { get; }

    /// <summary>The keywords in dependency order.</summary>
    public IReadOnlyList<SpidKeywordNode> Keywords { get; }

    /// <summary>Each form of an exclusive group with the other forms of its groups.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlyList<FormKey>> Partners { get; }

    /// <summary>The entries as rules on NPCs, their filters kept as written, then the lines carried as written.</summary>
    public IReadOnlyList<Rule> Rules =>
    [
        .. Resolved.Select(r => new Rule(
            new AllOf([new RecordTypeIs("Npc"), new FrameworkFilter(SpidResolved.Framework, "filters", string.Join('|', r.Entry.Value.Split('|').Skip(1)))]),
            [r.Change], r.Entry.Source)),
        .. _carried.Select(c => new Rule(new RecordTypeIs("Npc"), [new FrameworkAction(SpidResolved.Framework, c.Key, c.Value)], c.Source)),
    ];

    public static SpidPlan Make(SpidConfig config, IModlistContext modlist)
    {
        var resolved = config.Entries
            .Select(e => SpidResolved.Resolve(e, modlist))
            .OfType<SpidResolved>()
            .Select((r, i) => (Resolved: r, Index: i))
            .OrderBy(r => r.Resolved.Type)
            .ThenBy(r => Rank(r.Resolved.Entry))
            .ThenBy(r => r.Index)
            .Select(r => r.Resolved)
            .ToList();
        var keywords = SpidOrder.Of([.. resolved.Where(r => r.Change is AddKeyword)], modlist);
        return new SpidPlan(resolved, keywords, GroupsOf(config.Groups, modlist), config.Carried);
    }

    // a typed line's list comes first, then the Spell key's, then the Form key's
    private static int Rank(SpidEntry entry) => entry.Type switch
    {
        SpidType.Form => 2,
        SpidType.Spell => 1,
        _ => 0,
    };

    // lines of one name add to one group, a removal taking a form out again; empty groups are dropped (ExclusiveGroups.cpp:72-92)
    private static List<IReadOnlyList<FormKey>> GroupsOf(IReadOnlyList<SpidGroupLine> lines, IModlistContext modlist)
    {
        var groups = new Dictionary<string, List<FormKey>>(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            if (!groups.TryGetValue(line.Name, out var group))
            {
                groups[line.Name] = group = [];
            }
            foreach (var (reference, removed) in line.Forms)
            {
                if (reference.Form(modlist) is not { } form)
                {
                    continue;
                }
                if (removed)
                {
                    group.Remove(form);
                }
                else if (!group.Contains(form))
                {
                    group.Add(form);
                }
            }
        }
        return [.. groups.Values.Where(g => g.Count > 0)];
    }
}
