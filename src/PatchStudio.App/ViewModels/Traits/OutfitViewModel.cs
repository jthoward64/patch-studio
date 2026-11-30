// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Contract.Facts;
using PatchStudio.Core.Facts;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>
/// The selected records as outfits: a question for each fact an installed vocabulary can say, asked while the answers so far call for it, each answer
/// written at once to every vocabulary as one undo step.
/// </summary>
internal sealed class OutfitViewModel : ReactiveObject, IDisposable
{
    private static readonly FactReading Nothing = new(new Dictionary<string, string>(), new HashSet<string>());

    private readonly PlanOnStates _plan;
    private readonly Func<CancellationToken, Task<FactReading?>> _coverage;
    private OutfitFactMap _facts = new([]);
    private FactReading _reading = Nothing;
    private IReadOnlySet<string> _installed = new HashSet<string>();
    private CancellationTokenSource? _suggesting;

    /// <param name="plan">Records as one undo step the actions worked out from the records' Trait states as the change finds them.</param>
    /// <param name="coverage">What coverage reads of the records as facts; null where it reads nothing, as with coverage off or records of different meshes.</param>
    public OutfitViewModel(PlanOnStates plan, Func<CancellationToken, Task<FactReading?>> coverage)
    {
        (_plan, _coverage) = (plan, coverage);
        Questions = [.. OutfitFacts.All.Select(f => new OutfitQuestion(f, Answer))];
        TakeSuggested = ReactiveCommand.Create(
            () => _plan(now => _facts.Write(Suggested!.Answers, now)),
            this.WhenAnyValue(o => o.Suggested, s => s is { Answers.Count: > 0 }));
    }

    /// <summary>Every fact's question, in the order asked; those not asked or not sayable are hidden.</summary>
    public IReadOnlyList<OutfitQuestion> Questions { get; }

    /// <summary>Whether no installed vocabulary can say anything of the records.</summary>
    public bool Unsayable
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>What coverage reads of the records, its answers marked on the questions; null while it reads nothing.</summary>
    public FactReading? Suggested
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether coverage is reading the records.</summary>
    public bool Suggesting
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Says every answer coverage suggests, as one undo step.</summary>
    public ReactiveCommand<Unit, Unit> TakeSuggested { get; }

    /// <summary>Whether the Outfit view is in sight; coverage reads the records only while it is.</summary>
    public bool IsShown
    {
        get;
        set
        {
            if (value != field)
            {
                field = value;
                Suggest();
            }
        }
    }

    /// <summary>Shows what the records' Traits say, as their selection or the project changes.</summary>
    /// <param name="facts">The installed patchers' Traits saying facts.</param>
    /// <param name="reading">What the records' Traits say.</param>
    /// <param name="installed">The qualified names of the Traits applying to the records.</param>
    public void Show(OutfitFactMap facts, FactReading reading, IReadOnlySet<string> installed)
    {
        (_facts, _reading, _installed) = (facts, reading, installed);
        Render();
        Suggest();
    }

    private void Render()
    {
        var sayable = _facts.Entries.Where(e => e.Traits.Any(_installed.Contains)).ToList();
        foreach (var question in Questions)
        {
            var states = sayable.SelectMany(e => e.When).Where(w => w.Fact == question.Id).SelectMany(w => w.States).ToHashSet(StringComparer.Ordinal);
            question.Show(
                states, _reading.Answers.GetValueOrDefault(question.Id), _reading.Mixed.Contains(question.Id), OutfitFacts.Asked(question.Fact, _reading.Answers),
                Suggested?.Answers.GetValueOrDefault(question.Id));
        }
        Unsayable = sayable.Count == 0;
    }

    // what coverage reads of the records shown, the last asking cancelling those before
    private async void Suggest()
    {
        _suggesting?.Cancel();
        _suggesting?.Dispose();
        _suggesting = null;
        Suggested = null;
        Render();
        if (!IsShown || Unsayable)
        {
            Suggesting = false;
            return;
        }
        var cancel = _suggesting = new CancellationTokenSource();
        Suggesting = true;
        try
        {
            var read = await _coverage(cancel.Token).ConfigureAwait(true);
            if (!cancel.IsCancellationRequested)
            {
                Suggested = read;
                Render();
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        finally
        {
            if (_suggesting == cancel)
            {
                Suggesting = false;
            }
        }
    }

    public void Dispose()
    {
        _suggesting?.Cancel();
        _suggesting?.Dispose();
        TakeSuggested.Dispose();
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

    /// <param name="sayable">The states an installed vocabulary can say.</param>
    /// <param name="said">What the records' Traits say; null for nothing.</param>
    /// <param name="mixed">Whether the records' Traits say different answers.</param>
    /// <param name="asked">Whether the answers so far call for it.</param>
    /// <param name="suggested">What coverage suggests; null for nothing.</param>
    public void Show(IReadOnlySet<string> sayable, string? said, bool mixed, bool asked, string? suggested)
    {
        Answers =
        [
            .. Fact.Id == "sex" ? [] : new[] { new OutfitAnswer(Strings.PresetNone, OutfitFacts.None, said == OutfitFacts.None, false, () => _answer(Id, OutfitFacts.None)) },
            .. Fact.States.Where(sayable.Contains).Select(s => new OutfitAnswer(PresetText.State(s), s, said == s, suggested == s, () => _answer(Id, s))),
        ];
        (IsMixed, IsShown) = (mixed, asked && sayable.Count > 0);
    }
}

/// <summary>One answer to a question, chosen when the records' Traits say it; choosing it says it of them.</summary>
internal sealed class OutfitAnswer(string label, string state, bool chosen, bool suggested, Action choose)
{
    public string Label => label;

    public string State => state;

    /// <summary>Whether coverage suggests it.</summary>
    public bool IsSuggested => suggested;

    /// <summary>Says coverage suggests it, where it does.</summary>
    public string? Tip => suggested ? Strings.OutfitSuggestedTip : null;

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
