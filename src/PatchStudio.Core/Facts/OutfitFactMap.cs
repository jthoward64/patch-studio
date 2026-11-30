// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Facts;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Facts;

/// <summary>Every installed patcher's Traits saying facts about outfits, by qualified Trait name: what records' Traits say, and what saying facts applies.</summary>
/// <param name="entries">The patchers' mappings, their Traits qualified.</param>
public sealed class OutfitFactMap(IReadOnlyList<FactKeywords> entries)
{
    private const string Sex = "sex";

    /// <summary>The sex written for when nothing says one.</summary>
    public const string DefaultSex = "female";

    public IReadOnlyList<FactKeywords> Entries => entries;

    /// <summary>The mappings of the patchers open; a patcher whose mapping throws is left out.</summary>
    public static OutfitFactMap Of(PatcherSessions sessions) => new(
    [
        .. sessions.Sessions.SelectMany(s => Untrusted.Try(() => s.Session.Facts.ToList()) is { } facts
            ? facts.Select(f => f with { Traits = [.. f.Traits.Select(t => QualifiedNames.Of(s.Patcher.Id, t))] })
            : []),
    ]);

    /// <returns>The entries saying facts of one sex's outfit, and those saying no sex, the sex left out of what they say.</returns>
    /// <param name="sex">The sex, <c>female</c> or <c>male</c>.</param>
    public OutfitFactMap For(string sex) => new(
    [
        .. entries.Where(e => e.When.All(w => w.Fact != Sex || w.States.Contains(sex)))
            .Select(e => e with { When = [.. e.When.Where(w => w.Fact != Sex)] }),
    ]);

    /// <returns>
    /// What the records' Traits say: each fact an entry says whose installed Traits every record has, the entry saying more facts first and a fact said
    /// outright before one said loosely, which takes the first of its states; the sex
    /// from which sexes those entries allow; and the facts some records' entries say and others' do not, as mixed.
    /// </returns>
    /// <param name="states">The records' Trait states, by qualified name.</param>
    public FactReading Read(IReadOnlyDictionary<string, TraitState> states) =>
        Read(t => states.TryGetValue(t, out var s) ? new Holding(s.PresentOnAll, !s.PresentOnNone) : null);

    /// <returns>What a set of Traits says, such as a Recipe's suggestions, of the Traits installed.</returns>
    /// <param name="installed">The qualified names of the Traits applying to the records.</param>
    /// <param name="said">The qualified names of the Traits taken as held.</param>
    public FactReading Read(IReadOnlySet<string> installed, IReadOnlySet<string> said) =>
        Read(t => installed.Contains(t) ? new Holding(said.Contains(t), said.Contains(t)) : null);

    // a Trait installed holds on all the records, some, or none; null for one not installed
    private FactReading Read(Func<string, Holding?> holding)
    {
        Dictionary<string, string> answers = [with(StringComparer.Ordinal)];
        HashSet<string> mixed = [with(StringComparer.Ordinal)];
        var installed = entries
            .Select(e => (Entry: e, States: e.Traits.Select(holding).OfType<Holding>().ToList()))
            .Where(e => e.States.Count > 0)
            .ToList();
        var held = installed.Where(e => e.States.All(s => s.All)).Select(e => e.Entry).OrderByDescending(e => e.When.Count).ToList();
        // what an entry says outright first, then the first of what one says loosely, as AND's top for any top
        foreach (var said in held.SelectMany(e => e.When).Where(w => w.Fact != Sex).OrderBy(w => w.States.Count > 1))
        {
            answers.TryAdd(said.Fact, said.States[0]);
        }
        var sexes = held.SelectMany(e => e.When.Where(w => w.Fact == Sex)).ToList();
        if (sexes.Count > 0)
        {
            var (female, male) = (sexes.Any(s => !s.States.Contains("male")), sexes.Any(s => !s.States.Contains("female")));
            answers[Sex] = female && male ? "both" : male ? "male" : DefaultSex;
        }
        foreach (var (entry, _) in installed.Where(e => e.States.Any(s => s.Some) && !e.States.All(s => s.All)))
        {
            mixed.UnionWith(entry.When.Select(w => w.Fact).Where(f => !answers.ContainsKey(f)));
        }
        return new(answers, mixed);
    }

    /// <returns>
    /// What saying the changed facts does to the records, over what their Traits say now: every entry saying a changed fact, or one whose asking turns
    /// on it, applies its Traits where it holds and takes them off where the project applied them and it no longer holds. A fact no longer asked goes
    /// with what says it, and one newly asked that nothing says takes its default. Writing for no sex said writes for <see cref="DefaultSex"/>.
    /// </returns>
    /// <param name="changes">The facts said, by fact ID; <see cref="OutfitFacts.None"/> for none of a fact.</param>
    /// <param name="states">The records' Trait states, by qualified name.</param>
    public IReadOnlyList<ProjectAction> Write(IReadOnlyDictionary<string, string> changes, IReadOnlyDictionary<string, TraitState> states)
    {
        Dictionary<string, string> answers = new(Read(states).Answers, StringComparer.Ordinal);
        foreach (var (fact, state) in changes)
        {
            answers[fact] = state;
        }
        answers.TryAdd(Sex, DefaultSex);
        HashSet<string> touched = [.. changes.Keys];
        foreach (var fact in OutfitFacts.All)
        {
            if ((fact.AskedWhen ?? []).Concat(fact.HiddenWhen ?? []).Any(w => touched.Contains(w.Fact)))
            {
                touched.Add(fact.Id);
            }
            if (!OutfitFacts.Asked(fact, answers))
            {
                answers.Remove(fact.Id);
            }
            else if (fact.Default is { } state)
            {
                answers.TryAdd(fact.Id, state);
            }
        }
        var weighed = entries.Where(e => e.When.Any(w => touched.Contains(w.Fact))).ToList();
        var wanted = weighed.Where(e => e.Holds(answers)).SelectMany(e => e.Traits).ToHashSet(StringComparer.Ordinal);
        // a Trait another holding entry says too stays, as Clothing Underwear does for each area exposed by underwear
        var kept = entries.Where(e => e.Holds(answers)).SelectMany(e => e.Traits).ToHashSet(StringComparer.Ordinal);
        return
        [
            .. weighed.SelectMany(e => e.Traits).Distinct(StringComparer.Ordinal).Where(t => !kept.Contains(t)).Select(states.GetValueOrDefault).OfType<TraitState>()
                .Where(s => s.Applied > 0).Select(s => new RemoveTrait(s.Trait.QualifiedName, s.Records)),
            .. wanted.Select(states.GetValueOrDefault).OfType<TraitState>().Where(s => !s.PresentOnAll).Select(s => new ApplyTrait(s.Trait.QualifiedName, s.Records)),
        ];
    }
}

/// <param name="All">Whether every record has it.</param>
/// <param name="Some">Whether any record has it.</param>
internal readonly record struct Holding(bool All, bool Some);

/// <summary>What records' Traits say about them as outfits.</summary>
/// <param name="Answers">The state of each fact every record's Traits say, by fact ID.</param>
/// <param name="Mixed">The facts some of the records' Traits say and others' do not.</param>
public sealed record FactReading(IReadOnlyDictionary<string, string> Answers, IReadOnlySet<string> Mixed);
