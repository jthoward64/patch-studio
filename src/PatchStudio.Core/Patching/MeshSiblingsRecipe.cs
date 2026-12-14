// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Facts;

namespace PatchStudio.Core.Patching;

/// <summary>
/// Suggests, when run, the Traits saying facts about outfits that the project gave other records built from the same meshes, where every one
/// of them saying those facts in the Trait's vocabulary has it, the record says none of them in that vocabulary yet, and every fact it says is
/// picked.
/// </summary>
/// <param name="words">What it is called and says.</param>
/// <param name="siblings">The records built from the same meshes as one.</param>
/// <param name="patchers">The patchers as they stand.</param>
/// <param name="replay">The project as it stands.</param>
internal sealed class MeshSiblingsRecipe(MeshSiblingsWords words, MeshSiblings siblings, Func<PatcherSessions> patchers, Func<ReplayResult> replay) : IRecipe
{
    private const string Sex = "sex";

    private static readonly IReadOnlySet<string> Armor = new HashSet<string> { "Armor" };

    public RecipeInfo Info => new("mesh-siblings", words.Recipe, words.Type.Description);

    public RecipeType Type => words.Type;

    public IReadOnlySet<string> RecordTypes => Armor;

    public IReadOnlySet<string> Traits => Said().Keys.ToHashSet(StringComparer.Ordinal);

    /// <summary>A setting per fact the installed Traits say, each on.</summary>
    public IReadOnlyList<RecipeSetting> Settings => [.. Facts(Said()).Select(f => new ToggleSetting(SettingOf(f), words.Fact(f), true))];

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(ask);
        if (!ask.Running || siblings.Of(record.RecordType, record.FormKey) is not { Count: > 0 } others)
        {
            return [];
        }
        var sessions = patchers();
        var said = Said();
        var picked = Facts(said).Where(f => ask.Value(new ToggleSetting(SettingOf(f), "", true))).ToHashSet(StringComparer.Ordinal);
        var applied = replay().Traits;
        List<HashSet<string>> had = [.. others.Select(o => (applied.GetValueOrDefault(o)?.Keys ?? []).Where(said.ContainsKey).ToHashSet(StringComparer.Ordinal))];
        var vocabularies = said.Keys.ToDictionary(t => t, t => sessions.FindTrait(t)?.Group ?? t, StringComparer.Ordinal);
        List<string> own = [.. said.Keys.Where(t => sessions.FindTrait(t) is { } trait && TraitKeywords.Present(trait, record))];
        List<(string Trait, int Count)> agreed = [];
        HashSet<string> disagreed = [with(StringComparer.Ordinal)];
        foreach (var trait in had.SelectMany(h => h).Distinct(StringComparer.Ordinal).Where(t => !ask.Dismissed.Contains(t)))
        {
            var facts = said[trait];
            var vocabulary = vocabularies[trait];
            bool Says(string other) => vocabularies[other] == vocabulary && said[other].Overlaps(facts);
            if (facts.Count == 0 || !facts.IsSubsetOf(picked) || own.Any(Says))
            {
                continue;
            }
            var sayers = had.Where(h => h.Any(Says)).ToList();
            if (sayers.All(h => h.Contains(trait)))
            {
                agreed.Add((trait, sayers.Count));
            }
            else
            {
                disagreed.UnionWith(facts);
            }
        }
        List<string> named = [.. Facts(said).Where(disagreed.Contains).Select(words.Fact)];
        return [.. agreed.Select(a => new Suggestion(a.Trait, named.Count == 0 ? words.Shared(a.Count) : words.Disagree(words.Shared(a.Count), named)))];
    }

    // each Trait read as saying facts, with the facts it says, its sex aside
    private Dictionary<string, HashSet<string>> Said()
    {
        Dictionary<string, HashSet<string>> said = [with(StringComparer.Ordinal)];
        foreach (var entry in patchers().Facts.Entries.Where(e => !e.WriteOnly))
        {
            foreach (var trait in entry.Traits)
            {
                if (!said.TryGetValue(trait, out var facts))
                {
                    said[trait] = facts = [with(StringComparer.Ordinal)];
                }
                facts.UnionWith(entry.When.Select(w => w.Fact).Where(f => f != Sex));
            }
        }
        return said;
    }

    // the facts said, in the order the app asks them
    private static IEnumerable<string> Facts(Dictionary<string, HashSet<string>> said)
    {
        var all = said.Values.SelectMany(f => f).ToHashSet(StringComparer.Ordinal);
        return OutfitFacts.All.Select(f => f.Id).Where(all.Contains);
    }

    private static string SettingOf(string fact) => "fact:" + fact;
}
