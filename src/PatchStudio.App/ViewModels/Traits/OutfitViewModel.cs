// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Facts;
using PatchStudio.Core.Facts;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>
/// The selected records as outfits: a question for each fact an installed vocabulary can say, asked while the answers so far call for it, each answer
/// written at once to every vocabulary as one undo step.
/// </summary>
internal sealed class OutfitViewModel : ReactiveObject
{
    private readonly PlanOnStates _plan;
    private OutfitFactMap _facts = new([]);

    /// <param name="plan">Records as one undo step the actions worked out from the records' Trait states as the change finds them.</param>
    public OutfitViewModel(PlanOnStates plan)
    {
        _plan = plan;
        Questions = [.. OutfitFacts.All.Select(f => new OutfitQuestion(f, Answer))];
    }

    /// <summary>Every fact's question, in the order asked; those not asked or not sayable are hidden.</summary>
    public IReadOnlyList<OutfitQuestion> Questions { get; }

    /// <summary>Whether no installed vocabulary can say anything of the records.</summary>
    public bool Unsayable
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>Shows what the records' Traits say, as their selection or the project changes.</summary>
    /// <param name="facts">The installed patchers' Traits saying facts.</param>
    /// <param name="reading">What the records' Traits say.</param>
    /// <param name="installed">The qualified names of the Traits applying to the records.</param>
    public void Show(OutfitFactMap facts, FactReading reading, IReadOnlySet<string> installed)
    {
        _facts = facts;
        var sayable = facts.Entries.Where(e => e.Traits.Any(installed.Contains)).ToList();
        foreach (var question in Questions)
        {
            var states = sayable.SelectMany(e => e.When).Where(w => w.Fact == question.Id).SelectMany(w => w.States).ToHashSet(StringComparer.Ordinal);
            question.Show(states, reading.Answers.GetValueOrDefault(question.Id), reading.Mixed.Contains(question.Id), OutfitFacts.Asked(question.Fact, reading.Answers));
        }
        Unsayable = sayable.Count == 0;
    }

    private void Answer(string fact, string state) => _plan(now => _facts.Write(new Dictionary<string, string> { [fact] = state }, now));
}

/// <summary>One fact asked of the records: its states that can be said, and which the records' Traits say.</summary>
internal sealed class OutfitQuestion : ReactiveObject
{
    private readonly Action<string, string> _answer;

    public OutfitQuestion(OutfitFact fact, Action<string, string> answer) => (Fact, _answer, Label) = (fact, answer, PresetText.Fact(fact.Id));

    public OutfitFact Fact { get; }

    public string Id => Fact.Id;

    public string Label { get; }

    /// <summary>None, then each state an installed vocabulary can say.</summary>
    public IReadOnlyList<OutfitAnswer> Answers
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Whether it is shown: asked given the answers so far, with a state some vocabulary can say.</summary>
    public bool IsShown
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the records' Traits say different answers.</summary>
    public bool IsMixed
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public void Show(IReadOnlySet<string> sayable, string? said, bool mixed, bool asked)
    {
        Answers =
        [
            .. Fact.Id == "sex" ? [] : new[] { new OutfitAnswer(Strings.PresetNone, OutfitFacts.None, said == OutfitFacts.None, () => _answer(Id, OutfitFacts.None)) },
            .. Fact.States.Where(sayable.Contains).Select(s => new OutfitAnswer(PresetText.State(s), s, said == s, () => _answer(Id, s))),
        ];
        (IsMixed, IsShown) = (mixed, asked && sayable.Count > 0);
    }
}

/// <summary>One answer to a question, chosen when the records' Traits say it; choosing it says it of them.</summary>
internal sealed class OutfitAnswer(string label, string state, bool chosen, Action choose)
{
    public string Label => label;

    public string State => state;

    public bool IsChosen
    {
        get => chosen;
        set
        {
            if (value && !chosen)
            {
                choose();
            }
        }
    }
}
