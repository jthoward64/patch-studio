// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Flm;

/// <summary>What FLM's <c>AddAll</c> adds to each form list (Manipulator.hpp:284-296, 604-660, Utility.hpp:166-224).</summary>
internal static class FlmSimulation
{
    /// <param name="rules">The rules in the order FLM applies them.</param>
    /// <param name="modlist">The lists as plugins leave them.</param>
    /// <param name="members">Each collection's members.</param>
    /// <param name="records">The lists as the plugins, the project's Edits and the frameworks before FLM leave them; <paramref name="modlist"/>'s when null.</param>
    /// <returns>Each list's additions, in order, with the line that makes each.</returns>
    public static IReadOnlyDictionary<FormKey, RuntimeEdit[]> Run(IReadOnlyList<Rule> rules, IModlistContext modlist, IReadOnlyDictionary<string, IReadOnlyList<FormKey>> members, IRuntimeRecords? records = null)
    {
        var contents = new Dictionary<FormKey, HashSet<FormKey>>();
        var added = new Dictionary<FormKey, List<RuntimeEdit>>();
        HashSet<FormKey> Contents(FormKey list)
        {
            if (!contents.TryGetValue(list, out var forms))
            {
                contents[list] = forms = [.. (records?.Record(list, "FormList") ?? modlist.Record(list, "FormList"))?.FormListItems ?? []];
            }
            return forms;
        }
        void Add(FormKey list, AddToFormList add, RuleSource source)
        {
            Contents(list).Add(add.Item);
            if (!added.TryGetValue(list, out var edits))
            {
                added[list] = edits = [];
            }
            edits.Add(new RuntimeEdit(new Edit(list, add), source));
        }
        foreach (var rule in rules)
        {
            foreach (var list in RuleScope.Forms(rule.Filter) ?? new HashSet<FormKey>())
            {
                foreach (var add in rule.Changes.SelectMany(c => Additions(c, members)))
                {
                    // a form already in its list is skipped; a pair is added whole or not at all
                    if (Contents(list).Contains(add.Item) || (add.Pair is { } pair && Contents(pair.List).Contains(pair.Item)))
                    {
                        continue;
                    }
                    Add(list, add, rule.Source!);
                    if (add.Pair is { } other)
                    {
                        Add(other.List, new AddToFormList(other.Item, new FormListEntry(list, add.Item)), rule.Source!);
                    }
                }
            }
        }
        return added.ToDictionary(a => a.Key, a => a.Value.ToArray());
    }

    private static IEnumerable<AddToFormList> Additions(Change change, IReadOnlyDictionary<string, IReadOnlyList<FormKey>> members) => change switch
    {
        AddToFormList add => [add],
        FrameworkAction { Framework: FlmFramework.Id, Key: FlmRules.CollectionKey } collection =>
            members.GetValueOrDefault(FlmCollections.NameOf(collection.Value), []).Select(m => new AddToFormList(m)),
        _ => [],
    };
}
