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

    /// <returns>The entries saying facts of the sexes' outfits, and those saying no sex, the sex left out of what they say.</returns>
    /// <param name="sexes">The sexes, <c>female</c> or <c>male</c>.</param>
    public OutfitFactMap For(params IReadOnlyCollection<string> sexes) => new(
    [
        .. entries.Where(e => e.When.All(w => w.Fact != Sex || w.States.Any(sexes.Contains)))
            .Select(e => e with { When = [.. e.When.Where(w => w.Fact != Sex)] }),
    ]);

    /// <returns>
    /// What the records' Traits say of women's and men's outfits together: a fact either sex's says alone, or both say alike; a fact they say
    /// differently, or either says differently of different records, as mixed. Then, of the Traits that name a sex alone: whether women's and men's
    /// say nothing unlike, and whether either says anything.
    /// </returns>
    /// <param name="states">The records' Trait states, by qualified name.</param>
    public (FactReading Reading, bool Alike, bool Said) ReadBoth(IReadOnlyDictionary<string, TraitState> states)
    {
        var (women, men) = (Sexed("female"), Sexed("male"));
        var (reading, _, _) = Together(For("female"), For("male"), states, women, men);
        var (_, alike, said) = Together(women, men, states, women, men);
        return (reading, alike, said);
    }

    // whether a sex could have said an answer goes by the keywords of its own sex, as those of none are the same for both
    private static (FactReading Reading, bool Alike, bool Said) Together(
        OutfitFactMap women, OutfitFactMap men, IReadOnlyDictionary<string, TraitState> states, OutfitFactMap womens, OutfitFactMap mens)
    {
        var (her, his) = (women.Read(states), men.Read(states));
        var (herStates, hisStates) = (womens.Sayable(states), mens.Sayable(states));
        Dictionary<string, string> answers = [with(StringComparer.Ordinal)];
        HashSet<string> mixed = [.. her.Mixed, .. his.Mixed];
        var alike = her.Mixed.SetEquals(his.Mixed);
        var partly = her.Partly.Concat(his.Partly).GroupBy(p => p.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, IReadOnlySet<string> (g) => g.SelectMany(p => p.Value).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
        foreach (var fact in her.Answers.Keys.Union(his.Answers.Keys))
        {
            var (a, b) = (her.Answers.GetValueOrDefault(fact), his.Answers.GetValueOrDefault(fact));
            // a sex that says nothing differs only where it could have said the other's answer, not where it has no such answer, as men no long skirt
            if (a is not null && b is not null ? a != b : a is not null ? hisStates.Contains((fact, a)) : b is not null && herStates.Contains((fact, b)))
            {
                alike = false;
                mixed.Add(fact);
                partly[fact] = new HashSet<string>([.. partly.GetValueOrDefault(fact) ?? new HashSet<string>(), .. new[] { a, b }.OfType<string>()], StringComparer.Ordinal);
            }
            else if ((a ?? b) is { } answer)
            {
                answers[fact] = answer;
            }
        }
        return (new(answers, mixed, partly), alike, her.Answers.Count + his.Answers.Count > 0);
    }

    // the entries naming the sex, the sex left out of what they say
    private OutfitFactMap Sexed(string sex) => new(
    [
        .. entries.Where(e => e.When.Any(w => w.Fact == Sex && w.States.Contains(sex)))
            .Select(e => e with { When = [.. e.When.Where(w => w.Fact != Sex)] }),
    ]);

    // the states of facts an entry whose Traits are installed can say
    private HashSet<(string Fact, string State)> Sayable(IReadOnlyDictionary<string, TraitState> states) =>
        [.. entries.Where(e => !e.WriteOnly && e.Traits.Any(states.ContainsKey)).SelectMany(e => e.When).Where(w => w.Fact != Sex).SelectMany(w => w.States.Select(s => (w.Fact, s)))];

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

    /// <returns>
    /// Whether saying a state of a fact reads back as it: the first state allowed by every entry saying it whose Traits are installed and whose other
    /// facts the answers so far leave open or say.
    /// </returns>
    /// <param name="fact">The fact's ID.</param>
    /// <param name="state">The state.</param>
    /// <param name="installed">Whether a Trait, by qualified name, applies to the records.</param>
    /// <param name="answers">The answers so far, by fact ID.</param>
    public bool Readable(string fact, string state, Func<string, bool> installed, IReadOnlyDictionary<string, string> answers) =>
        ReadsAs(fact, state, installed, answers) == state;

    /// <returns>What saying a state of a fact reads back as, as <see cref="Readable"/> works it out; null when nothing installed says it.</returns>
    /// <param name="fact">The fact's ID.</param>
    /// <param name="state">The state.</param>
    /// <param name="installed">Whether a Trait, by qualified name, applies to the records.</param>
    /// <param name="answers">The answers so far, by fact ID.</param>
    public string? ReadsAs(string fact, string state, Func<string, bool> installed, IReadOnlyDictionary<string, string> answers) =>
        First(
            fact,
            entries.Where(e => !e.WriteOnly && e.Traits.Any(installed) && e.When.All(w => w.Fact == fact || w.Fact == Sex || !answers.ContainsKey(w.Fact) || w.Holds(answers)))
                .SelectMany(e => e.When).Where(w => w.Fact == fact && w.States.Contains(state)).Select(w => w.States));

    // the first state, in the fact's order, that every list allows; null for none
    private static string? First(string fact, IEnumerable<IReadOnlyList<string>> allowed)
    {
        var both = allowed.Aggregate((IEnumerable<string>?)null, (a, s) => a is null ? s : a.Intersect(s, StringComparer.Ordinal))?.ToHashSet(StringComparer.Ordinal);
        return both is null ? null : (OutfitFacts.Of(fact)?.States ?? [.. both]).FirstOrDefault(both.Contains);
    }

    // the first state every entry allows, as ORF's cleavage narrowing AND's top for any top; where they disagree, what one says outright first
    private static void Say(List<FactKeywords> held, Dictionary<string, string> answers)
    {
        foreach (var fact in held.SelectMany(e => e.When).Where(w => w.Fact != Sex).GroupBy(w => w.Fact, StringComparer.Ordinal))
        {
            answers[fact.Key] = First(fact.Key, fact.Select(w => w.States)) ?? fact.OrderBy(w => w.States.Count > 1).First().States[0];
        }
    }

    // a Trait installed holds on all the records, some, or none; null for one not installed
    private FactReading Read(Func<string, Holding?> holding)
    {
        Dictionary<string, string> answers = [with(StringComparer.Ordinal)];
        HashSet<string> mixed = [with(StringComparer.Ordinal)];
        var installed = entries.Where(e => !e.WriteOnly)
            .Select(e => (Entry: e, States: e.Traits.Select(holding).OfType<Holding>().ToList()))
            .Where(e => e.States.Count > 0)
            .ToList();
        var held = installed.Where(e => e.States.All(s => s.All)).Select(e => e.Entry).OrderByDescending(e => e.When.Count).ToList();
        Say(held, answers);
        // keywords written for what is read, as a long skirt's bottom for ANDD, say nothing more of their own
        var asked = OutfitFacts.All.Where(f => OutfitFacts.Asked(f, answers) && !answers.ContainsKey(f.Id) && f.DefaultFor(answers) is not null)
            .ToDictionary(f => f.Id, f => f.DefaultFor(answers)!, StringComparer.Ordinal);
        Dictionary<string, string> withDefaults = new([.. answers, .. asked], StringComparer.Ordinal);
        HashSet<string> explained =
        [
            .. entries.Where(e => e.WriteOnly && e.Traits.All(t => holding(t) is { All: true }) && e.When.Where(w => w.Fact != Sex).All(w => w.Holds(withDefaults)))
                .SelectMany(e => e.Traits),
        ];
        if (explained.Count > 0)
        {
            answers.Clear();
            Say([.. held.Where(e => !e.Traits.All(explained.Contains))], answers);
        }
        var sexes = held.SelectMany(e => e.When.Where(w => w.Fact == Sex)).ToList();
        if (sexes.Count > 0)
        {
            var (female, male) = (sexes.Any(s => !s.States.Contains("male")), sexes.Any(s => !s.States.Contains("female")));
            answers[Sex] = female && male ? "both" : male ? "male" : DefaultSex;
        }
        Dictionary<string, HashSet<string>> partly = [with(StringComparer.Ordinal)];
        foreach (var (entry, _) in installed.Where(e => e.States.Any(s => s.Some) && !e.States.All(s => s.All)))
        {
            mixed.UnionWith(entry.When.Select(w => w.Fact).Where(f => !answers.ContainsKey(f)));
            foreach (var said in entry.When.Where(w => w.Fact != Sex))
            {
                if (First(said.Fact, [said.States]) is { } state)
                {
                    (partly.TryGetValue(said.Fact, out var states) ? states : partly[said.Fact] = [with(StringComparer.Ordinal)]).Add(state);
                }
            }
        }
        return new(answers, mixed, partly.ToDictionary(p => p.Key, IReadOnlySet<string> (p) => p.Value, StringComparer.Ordinal));
    }

    /// <returns>
    /// What saying the changed facts does to the records, over what their Traits say now: every entry saying a changed fact, or one whose asking turns
    /// on it, applies its Traits where it holds and takes them off where it no longer holds, their plugin's keywords too. A fact no longer asked goes
    /// with what says it, and one newly asked that nothing says takes its default. Writing for no sex said writes for <see cref="DefaultSex"/>.
    /// </returns>
    /// <param name="changes">The facts said, by fact ID; <see cref="OutfitFacts.None"/> for none of a fact.</param>
    /// <param name="states">The records' Trait states, by qualified name.</param>
    public IReadOnlyList<ProjectAction> Write(IReadOnlyDictionary<string, string> changes, IReadOnlyDictionary<string, TraitState> states)
    {
        var (answers, touched) = Said(changes, Read(states).Answers);
        var weighed = entries.Where(e => e.When.Any(w => touched.Contains(w.Fact))).ToList();
        var wanted = weighed.Where(e => e.Holds(answers)).SelectMany(e => e.Traits).ToHashSet(StringComparer.Ordinal);
        // a Trait another holding entry says too stays, as Clothing Underwear does for each area exposed by underwear
        var kept = entries.Where(e => e.Holds(answers)).SelectMany(e => e.Traits).ToHashSet(StringComparer.Ordinal);
        return
        [
            .. weighed.SelectMany(e => e.Traits).Distinct(StringComparer.Ordinal).Where(t => !kept.Contains(t)).Select(states.GetValueOrDefault).OfType<TraitState>()
                .Where(s => !s.PresentOnNone).Select(s => new RemoveTrait(s.Trait.QualifiedName, s.Records)),
            .. wanted.Select(states.GetValueOrDefault).OfType<TraitState>().Where(s => !s.PresentOnAll).Select(s => new ApplyTrait(s.Trait.QualifiedName, s.Records)),
        ];
    }

    /// <returns>The Traits read as saying a state of a fact, by qualified name.</returns>
    /// <param name="fact">The fact's ID.</param>
    /// <param name="state">The state.</param>
    public IReadOnlyList<string> Saying(string fact, string state) =>
        [.. entries.Where(e => !e.WriteOnly && e.When.Any(w => w.Fact == fact && w.States.Contains(state))).SelectMany(e => e.Traits).Distinct(StringComparer.Ordinal)];

    /// <returns>The Traits saying a state of a fact gives, with the other answers as they stand: those of the entries saying that fact which then hold.</returns>
    /// <param name="fact">The fact's ID.</param>
    /// <param name="state">The state.</param>
    /// <param name="answers">The answers so far, by fact ID.</param>
    public IReadOnlyList<string> Gives(string fact, string state, IReadOnlyDictionary<string, string> answers)
    {
        var (said, _) = Said(new Dictionary<string, string>(StringComparer.Ordinal) { [fact] = state }, answers);
        return [.. entries.Where(e => e.When.Any(w => w.Fact == fact) && e.Holds(said)).SelectMany(e => e.Traits).Distinct(StringComparer.Ordinal)];
    }

    // the answers once the changes are said over those given, and the facts the changes touch
    private static (Dictionary<string, string> Answers, HashSet<string> Touched) Said(IReadOnlyDictionary<string, string> changes, IReadOnlyDictionary<string, string> given)
    {
        Dictionary<string, string> answers = new(given, StringComparer.Ordinal);
        foreach (var (fact, state) in changes)
        {
            answers[fact] = state;
        }
        answers.TryAdd(Sex, DefaultSex);
        HashSet<string> touched = [.. changes.Keys];
        foreach (var fact in OutfitFacts.All)
        {
            if ((fact.AskedWhen ?? []).Concat(fact.HiddenWhen ?? []).Concat((fact.RuledOut ?? []).Select(r => r.When)).Any(w => touched.Contains(w.Fact)))
            {
                touched.Add(fact.Id);
            }
            if (!OutfitFacts.Asked(fact, answers) || (answers.TryGetValue(fact.Id, out var said) && !OutfitFacts.Allowed(fact, said, answers)))
            {
                answers.Remove(fact.Id);
            }
            else if (fact.Defaults is { } defaults && defaults.Any(d => changes.ContainsKey(d.When.Fact)) && !changes.ContainsKey(fact.Id))
            {
                // saying what a default turns on sets it again, as a low flash risk once a skirt is said short
                answers[fact.Id] = fact.DefaultFor(answers)!;
                touched.Add(fact.Id);
            }
            else if (fact.DefaultFor(answers) is { } state)
            {
                answers.TryAdd(fact.Id, state);
            }
        }
        return (answers, touched);
    }
}

/// <param name="All">Whether every record has it.</param>
/// <param name="Some">Whether any record has it.</param>
internal readonly record struct Holding(bool All, bool Some);

/// <summary>What records' Traits say about them as outfits.</summary>
/// <param name="Answers">The state of each fact every record's Traits say, by fact ID.</param>
/// <param name="Mixed">The facts some of the records' Traits say and others' do not.</param>
/// <param name="Partly">The states of each fact some of the records' Traits say and others' do not, by fact ID; null for none.</param>
public sealed record FactReading(IReadOnlyDictionary<string, string> Answers, IReadOnlySet<string> Mixed, IReadOnlyDictionary<string, IReadOnlySet<string>>? Partly = null)
{
    /// <summary>The states of each fact some of the records' Traits say and others' do not, by fact ID.</summary>
    public IReadOnlyDictionary<string, IReadOnlySet<string>> Partly { get; } = Partly ?? new Dictionary<string, IReadOnlySet<string>>();
}
