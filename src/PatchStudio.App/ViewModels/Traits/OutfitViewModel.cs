// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Facts;
using PatchStudio.Core.Facts;
using PatchStudio.Core.Patching;
using PatchStudio.Logging;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>
/// The selected records as outfits: a question for each fact an installed vocabulary can say, asked while the answers so far call for it, each answer
/// written at once to every vocabulary as one undo step. Women's and men's answers are asked apart, each written to its own sex's keywords
/// and to those of no sex, or synced, written to both.
/// </summary>
internal sealed class OutfitViewModel : ReactiveObject, IDisposable
{
    private const string Piece = "piece";

    // what underwear is worn beneath
    private static readonly string[] Outer = ["bottom", "skirt"];

    private static readonly (string Risk, string Curtain)[] Curtains = [("pelvicFlashRisk", "pelvicCurtain"), ("assFlashRisk", "assCurtain")];

    private static readonly FactReading Nothing = new(new Dictionary<string, string>(), new HashSet<string>());

    private readonly PlanOnStates _plan;
    private readonly OutfitLookups _lookups;
    private IReadOnlyList<FormKey> _records = [];
    private readonly CompositeDisposable _subscriptions = [];
    // each asks for a read of the records shown, the last cancelling the one before; false or null only cancels it
    private readonly Subject<bool> _differs = new();
    private readonly Subject<bool> _pieces = new();
    private readonly Subject<bool> _menAsked = new();
    private readonly Subject<MaleFemaleGender?> _suggestions = new();
    private bool _disposed;
    // whether the records' meshes are still to be read for men and the slot piece, and whether the sexes' meshes differ, once in sight
    private bool _heldReads;
    private bool _heldDiffer;
    // why the outfit Recipes suggest each Trait they suggest for the records shown, on the side shown; null while they say nothing
    private IReadOnlyDictionary<string, string>? _said;
    private bool _sync;
    private OutfitFactMap _all = new([]);
    private IReadOnlyDictionary<string, TraitState> _states = new Dictionary<string, TraitState>();
    private FactReading _reading = Nothing;
    // the piece the records' slots make them, which counts as said while no keyword says one
    private string? _slotPiece;

    /// <param name="plan">Records as one undo step the actions worked out from the records' Trait states as the change finds them.</param>
    /// <param name="lookups">What the outfit Recipes and the meshes say of the records shown.</param>
    public OutfitViewModel(PlanOnStates plan, OutfitLookups lookups)
    {
        (_plan, _lookups) = (plan, lookups);
        Questions = [.. OutfitFacts.All.Where(f => f.Id != "sex").Select(f => new OutfitQuestion(f, Answer))];
        Cards = OutfitCard.Of(Questions);
        TakeSuggested = ReactiveCommand.CreateFromTask(
            async cancel =>
            {
                // mesh shape reads the sex asked, which is not the other's where their meshes differ
                if (Sync && await _lookups.SexesDiffer(cancel).ConfigureAwait(true))
                {
                    Sync = false;
                }
                _plan(now => Writing.Write(Suggested!.Answers, now));
            },
            this.WhenAnyValue(o => o.Suggested, s => s is { Answers.Count: > 0 }));
        Reset = ReactiveCommand.Create(() => _lookups.Reset?.Invoke(Outfitting()), this.WhenAnyValue(o => o.CanReset));
        Answers(_differs, async (asked, cancel) => asked ? await _lookups.SexesDiffer(cancel).ConfigureAwait(false) : (bool?)null, (_, differ) =>
        {
            if (differ is { } apart)
            {
                Settle(!apart);
            }
        });
        Answers(_pieces, async (asked, cancel) => asked && _lookups.Piece is { } piece ? await piece(cancel).ConfigureAwait(false) : null, (_, piece) =>
        {
            if (piece is not null)
            {
                _slotPiece = piece;
                Render();
            }
        });
        // where nothing shows on a man, women alone are asked
        Answers(_menAsked, async (asked, cancel) => asked && _lookups.MenWearNothing is { } nothing && await nothing(cancel).ConfigureAwait(false), (_, nothing) =>
        {
            if (nothing)
            {
                CanMen = false;
                ForMen = false;
                CancelSyncing();
                SetSync(false);
            }
        });
        Answers(_suggestions, async (sex, cancel) => sex is { } asked ? await _lookups.Suggestions(asked, cancel).ConfigureAwait(false) : null, (sex, said) =>
        {
            if (sex is not null)
            {
                Suggesting = false;
                _said = said;
                Read();
            }
        });
    }

    /// <summary>Whether men's answers are asked rather than women's; kept as the selection changes.</summary>
    public bool ForMen
    {
        get;
        set
        {
            if (value != field)
            {
                this.RaiseAndSetIfChanged(ref field, value);
                Read();
                Suggest();
            }
        }
    }

    /// <summary>
    /// Whether each answer is written to women's and men's keywords alike. As other records are shown it turns on where their women's and men's
    /// keywords say the same, off where they differ, and with nothing said, off where their meshes differ by sex. It turns itself on only where
    /// <see cref="OutfitLookups.SyncsOn"/> lets it. Turned on by hand, it first gives the other sex the answers of the sex asked.
    /// </summary>
    public bool Sync
    {
        get => _sync;
        set
        {
            CancelSyncing();
            if (value && !_sync)
            {
                CopyToOtherSex();
            }
            SetSync(value);
        }
    }

    /// <summary>Whether men can be asked: false where nothing the records put on shows on a man.</summary>
    public bool CanMen
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(MenEnabled));
            this.RaisePropertyChanged(nameof(MenTip));
        }
    } = true;

    /// <summary>Whether men can be picked: not while synced, nor where nothing shows on a man.</summary>
    public bool MenEnabled => CanMen && !Sync;

    public string MenTip => CanMen ? Strings.OutfitMenTip : Strings.OutfitMenNothing;


    /// <summary>Every fact's question, in the order asked; those not asked or not sayable are hidden.</summary>
    public IReadOnlyList<OutfitQuestion> Questions { get; }

    /// <summary>The questions by body area, in rows.</summary>
    public IReadOnlyList<OutfitCard> Cards { get; }

    /// <summary>Whether no installed vocabulary can say anything of the records.</summary>
    public bool Unsayable
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>What the outfit Recipes suggest of the records, their answers marked on the questions; null while they say nothing.</summary>
    public FactReading? Suggested
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the outfit Recipes are reading the records.</summary>
    public bool Suggesting
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The facts answers are written through: the sex asked, or both while synced.</summary>
    public OutfitFactMap Writing { get; private set; } = new([]);

    /// <summary>Takes the records' outfit keywords, either sex's, back to the load order's, as one undo step.</summary>
    public ReactiveCommand<Unit, Unit> Reset { get; }

    /// <summary>Whether the project gives or takes away any outfit keyword of the records.</summary>
    public bool CanReset
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Says every answer suggested, as one undo step, first unsyncing where women's and men's meshes differ.</summary>
    public ReactiveCommand<Unit, Unit> TakeSuggested { get; }

    /// <summary>Whether the Outfit view is in sight; the outfit Recipes read the records only while it is.</summary>
    public bool IsShown
    {
        get;
        set
        {
            if (value != field)
            {
                field = value;
                ReadHeld();
                Suggest();
            }
        }
    }

    /// <summary>Shows what the records' Traits say, as their selection or the project changes.</summary>
    /// <param name="facts">The installed patchers' Traits saying facts.</param>
    /// <param name="states">The records' Trait states, by qualified name.</param>
    public void Show(OutfitFactMap facts, IReadOnlyDictionary<string, TraitState> states)
    {
        (_all, _states) = (facts, states);
        CanReset = _lookups.Reset is not null && Outfitting().Any(t => _states.GetValueOrDefault(t) is { } s && (s.Applied > 0 || s.Replaced));
        var records = states.Values.FirstOrDefault()?.Records ?? [];
        // the list orders the same selection anew as it adds stacked records
        var fresh = !records.ToHashSet().SetEquals(_records);
        if (fresh)
        {
            (_records, _said, _slotPiece) = (records, null, null);
            CanMen = true;
            DefaultSync();
            AskMen();
            ReadPiece();
        }
        Read();
        if (fresh)
        {
            Suggest();
        }
    }

    // the reads of the records held back while out of sight, read once in sight
    private void ReadHeld()
    {
        if (!IsShown)
        {
            return;
        }
        if (_heldReads)
        {
            _heldReads = false;
            AskMen();
            ReadPiece();
        }
        if (_heldDiffer)
        {
            _heldDiffer = false;
            ReadDiffer();
        }
    }

    // sync as the records' keywords say, or their meshes where they say nothing
    private void DefaultSync()
    {
        CancelSyncing();
        var (_, alike, said) = _all.ReadBoth(_states);
        Settle(!said || alike);
        if (said)
        {
            return;
        }
        if (IsShown)
        {
            ReadDiffer();
        }
        else
        {
            _heldDiffer = true;
        }
    }

    private void ReadDiffer() => Ask(_differs, true);

    // sync as the records call for, turning it on only where the user lets it and men wear something
    private void Settle(bool synced) => SetSync(synced && CanMen && (Sync || (_lookups.SyncsOn?.Invoke() ?? true)));

    private void ReadPiece()
    {
        _heldReads |= !IsShown;
        Ask(_pieces, IsShown);
    }

    private void AskMen()
    {
        _heldReads |= !IsShown;
        Ask(_menAsked, IsShown);
    }

    private void Ask<TRequest>(Subject<TRequest> reads, TRequest request)
    {
        if (!_disposed)
        {
            reads.OnNext(request);
        }
    }

    // shows each answer on the UI thread; a read that fails answers with nothing and says why
    private void Answers<TRequest, TResult>(Subject<TRequest> reads, Func<TRequest, CancellationToken, Task<TResult>> read, Action<TRequest, TResult?> show)
    {
        var last = 0;
        _subscriptions.Add(reads.Select((request, index) => (Request: request, Number: last = index + 1))
            .Latest((r, cancel) => read(r.Request, cancel))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            // cancelling does not call back an answer already on its way to the UI thread
            .Where(a => a.Request.Number == last)
            .Subscribe(a =>
            {
                show(a.Request.Request, a.Result);
                if (a.Error is { } error)
                {
                    UnwatchedFailures.Handler.Show?.Invoke(ProblemText.Of(error));
                }
            }));
    }

    // every Trait saying a fact of either sex's outfit
    private HashSet<string> Outfitting() => [.. _all.Entries.SelectMany(e => e.Traits)];

    // syncing by hand makes the other sex's answers the sex asked's, as one step; a fact the records disagree on is left to each
    private void CopyToOtherSex()
    {
        var (from, to) = ForMen ? ("male", "female") : ("female", "male");
        var said = _all.For(from).Read(_states);
        Dictionary<string, string> changes = [with(StringComparer.Ordinal)];
        foreach (var fact in OutfitFacts.All.Where(f => f.Id != "sex" && !said.Mixed.Contains(f.Id)))
        {
            changes[fact.Id] = said.Answers.GetValueOrDefault(fact.Id) ?? OutfitFacts.None;
        }
        var other = _all.For(to);
        if (other.Write(changes, _states).Count > 0)
        {
            _plan(now => other.Write(changes, now));
        }
    }

    private void SetSync(bool value)
    {
        if (value != Sync)
        {
            this.RaiseAndSetIfChanged(ref _sync, value, nameof(Sync));
            this.RaisePropertyChanged(nameof(MenEnabled));
            Read();
        }
    }

    private void CancelSyncing()
    {
        _heldDiffer = false;
        Ask(_differs, false);
    }

    private void Read()
    {
        Writing = Sync ? _all.For("female", "male") : _all.For(ForMen ? "male" : "female");
        _reading = Sync ? _all.ReadBoth(_states).Reading : Writing.Read(_states);
        Suggested = _said is null ? null : Writing.Read(_states.Keys.ToHashSet(StringComparer.Ordinal), _said.Keys.ToHashSet(StringComparer.Ordinal));
        Render();
    }

    private void Render()
    {
        var sayable = Writing.Entries.Where(e => e.Traits.Any(_states.ContainsKey)).ToList();
        var slotted = _slotPiece is { } slot && !_reading.Answers.ContainsKey(Piece) && !_reading.Mixed.Contains(Piece) ? slot : null;
        var answers = slotted is null ? _reading.Answers : new Dictionary<string, string>(_reading.Answers, StringComparer.Ordinal) { [Piece] = slotted };
        // each state offered with the states the installed keywords cannot tell from it, which read back as it
        // covering all, a state only vocabularies reading that as covering it could say is not asked
        var coversAll = answers.GetValueOrDefault("whole") == "coversAll";
        bool Moot(OutfitFact fact, string state) =>
            coversAll && fact.Id != "whole" && sayable.Where(e => e.When.Any(w => w.Fact == fact.Id && w.States.Contains(state))).All(e => e.CoveredByAll);
        Dictionary<string, List<string>> States(OutfitFact fact) =>
            sayable.SelectMany(e => e.When).Where(w => w.Fact == fact.Id).SelectMany(w => w.States).Distinct(StringComparer.Ordinal)
                .Where(state => OutfitFacts.Allowed(fact, state, answers) && !Moot(fact, state))
                .Select(state => (State: state, As: Writing.ReadsAs(fact.Id, state, _states.ContainsKey, answers)))
                .Where(s => s.As is not null && OutfitFacts.Allowed(fact, s.As, answers))
                .GroupBy(s => s.As!, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(s => s.State).OrderBy(s => fact.States.TakeWhile(x => x != s).Count()).ToList(), StringComparer.Ordinal);
        // until the piece is answered only it is asked, and what the records' Traits already say
        var waiting = OutfitFacts.Of(Piece) is { } piece && !answers.ContainsKey(Piece) && States(piece).Count > 0;
        var beneath = Outer.Any(f => answers.GetValueOrDefault(f) is { } a && a != OutfitFacts.None);
        foreach (var question in Questions)
        {
            var said = _reading.Answers.GetValueOrDefault(question.Id);
            var mixed = _reading.Mixed.Contains(question.Id);
            question.Show(
                States(question.Fact), said, _reading.Partly.GetValueOrDefault(question.Id) ?? new HashSet<string>(),
                OutfitFacts.Asked(question.Fact, answers) && (!waiting || question.Id == Piece || said is not null || mixed),
                Suggested?.Answers.GetValueOrDefault(question.Id) ?? (question.Id == Piece ? slotted : null),
                (fact, state) => Why(fact, state) ?? (fact == Piece && state == slotted ? Strings.OutfitPieceFromSlots : null), beneath, question.Fact.DefaultFor(answers), Applies);
        }
        // flash risk goes beside a short skirt, which is its curtains, and else beside its curtain
        var skirted = answers.GetValueOrDefault("skirt") is "short" or "mini";
        foreach (var (risk, curtain) in Curtains)
        {
            Questions.Single(q => q.Id == risk).Host = skirted ? "skirt" : curtain;
        }
        foreach (var card in Cards)
        {
            card.Refresh();
        }
        Unsayable = sayable.Count == 0;
    }

    // Advanced Nudity Detection's odds for a state of a fact, then the keywords saying it gives the records, by editor ID; null for neither
    private string? Applies(string fact, string state) => OutfitQuestion.Lines(AnddOdds.Of(fact, state, _reading.Answers), Keywords(fact, state));

    // why the Traits suggested saying a state of a fact are suggested; null for no reason given
    private string? Why(string fact, string state) =>
        _said is { } said && Writing.Saying(fact, state).Select(said.GetValueOrDefault).OfType<string>().Distinct(StringComparer.Ordinal).ToList() is { Count: > 0 } reasons
            ? string.Join('\n', reasons)
            : null;

    private string? Keywords(string fact, string state) =>
        Writing.Gives(fact, state, _reading.Answers).Select(_states.GetValueOrDefault).OfType<TraitState>().Select(s => s.Trait.Trait.Info.Name).ToList() is { Count: > 0 } names
            ? Formats.Format(Formats.OutfitAppliesTip, Punctuation.List(names))
            : null;

    // what the outfit Recipes suggest of the records shown, the last asking cancelling those before
    private void Suggest()
    {
        _said = null;
        Read();
        Suggesting = IsShown && !Unsayable;
        Ask(_suggestions, Suggesting ? ForMen ? MaleFemaleGender.Male : MaleFemaleGender.Female : null);
    }

    public void Dispose()
    {
        _disposed = true;
        _subscriptions.Dispose();
        _differs.Dispose();
        _pieces.Dispose();
        _menAsked.Dispose();
        _suggestions.Dispose();
        TakeSuggested.Dispose();
        Reset.Dispose();
    }

    private void Answer(string fact, string state) => _plan(now => Writing.Write(new Dictionary<string, string> { [fact] = state }, now));
}

/// <summary>One fact asked of the records: its states that can be said, and which the records' Traits say.</summary>
internal sealed class OutfitQuestion : ReactiveObject
{
    private readonly Action<string, string> _answer;

    public OutfitQuestion(OutfitFact fact, Action<string, string> answer) => (Fact, _answer, Label) = (fact, answer, PresetText.Fact(fact.Id));

    public OutfitFact Fact { get; }

    public string Id => Fact.Id;

    /// <summary>What it asks; underwear says it is beneath once there is a bottom or skirt.</summary>
    public string Label
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What it asks about, where its name does not say; null for no text.</summary>
    public string? LabelTip => Id == Underwear ? Strings.OutfitUnderwearTip : null;

    /// <summary>What it is called after the answer it details, such as see-through after a bra.</summary>
    public string DetailLabel => Id.EndsWith("Sheer", StringComparison.Ordinal) ? Strings.OutfitDetailSheer : PresetText.Fact(Id);

    /// <summary>Whether it has one answer, asked as a button that is on or off rather than as a list.</summary>
    public bool IsSwitch => Answers.Count == 1;

    /// <summary>Its one answer, while it has one.</summary>
    public OutfitAnswer? Switch => IsSwitch ? Answers[0] : null;

    /// <summary>The questions detailing its answer, asked beside it as lists, such as how see-through a bra is.</summary>
    public IReadOnlyList<OutfitQuestion> Details { get; set; } = [];

    /// <summary>The row it is asked beside now, of those it details; null for each of them.</summary>
    public string? Host { get; set; }

    /// <summary>Its details asked now and asked beside it.</summary>
    public IReadOnlyList<OutfitQuestion> ShownDetails
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The questions whose answers join its own in one row, each answer said of its own question.</summary>
    public IReadOnlyList<OutfitQuestion> Joined { get; set; } = [];

    /// <summary>Its answers and those of the questions joined to it that are asked, in one strip.</summary>
    public IReadOnlyList<OutfitAnswer> Strip
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Whether its row is shown: it or a question joined to it is.</summary>
    public bool IsRowShown
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gathers the row's answers once it and the questions joined to it are shown.</summary>
    public void Refresh()
    {
        List<OutfitAnswer> strip = [.. IsShown ? Answers : [], .. Joined.Where(j => j.IsShown).SelectMany(j => j.Answers)];
        if (!strip.SequenceEqual(Strip))
        {
            Strip = strip;
        }
        IsRowShown = IsShown || Joined.Any(j => j.IsShown);
        List<OutfitQuestion> details = [.. Details.Where(d => d.IsShown && (d.Host is null || d.Host == Id))];
        if (!details.SequenceEqual(ShownDetails))
        {
            ShownDetails = details;
        }
    }

    /// <summary>Each state an installed vocabulary can say and the answers so far allow; pressing the chosen one again clears it.</summary>
    public IReadOnlyList<OutfitAnswer> Answers
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Chosen));
            this.RaisePropertyChanged(nameof(IsSwitch));
            this.RaisePropertyChanged(nameof(Switch));
        }
    } = [];

    /// <summary>The answer the records' Traits say, else the one saying it would take, as a list picks it; picking one says it.</summary>
    public OutfitAnswer? Chosen
    {
        get => Answers.FirstOrDefault(a => a.IsChosen) ?? Answers.FirstOrDefault(a => a.State == _fallback);
        set
        {
            if (value is not null && value != Chosen)
            {
                value.IsChosen = true;
            }
        }
    }

    private string? _fallback;

    /// <summary>Whether it is shown: asked given the answers so far, with a state some vocabulary can say.</summary>
    public bool IsShown
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <param name="sayable">
    /// The states an installed vocabulary can say and the answers so far allow, each with the states that read back as it, named together as one answer.
    /// </param>
    /// <param name="said">What the records' Traits say; null for nothing.</param>
    /// <param name="partly">The states some of the records' Traits say and others' do not.</param>
    /// <param name="asked">Whether the answers so far call for it.</param>
    /// <param name="suggested">What the outfit Recipes suggest; null for nothing.</param>
    /// <param name="why">Why the Recipes suggest a state of a fact; null for no reason given.</param>
    /// <param name="beneath">Whether a bottom or skirt is said, which underwear goes beneath.</param>
    /// <param name="fallback">The state saying it would take while nothing says it; null for none.</param>
    /// <param name="applies">What saying a state of a fact gives the records, as a line; null for nothing.</param>
    public void Show(
        IReadOnlyDictionary<string, List<string>> sayable, string? said, IReadOnlySet<string> partly, bool asked, string? suggested, Func<string, string, string?> why,
        bool beneath, string? fallback, Func<string, string, string?> applies)
    {
        _fallback = said is null ? fallback : null;
        List<string> offered = [.. Fact.States.Where(sayable.ContainsKey)];
        // the same answers kept while the same are offered, so a list showing them keeps its pick
        if (!offered.SequenceEqual(Answers.Select(a => a.State)))
        {
            Answers = [.. offered.Select(s => new OutfitAnswer(s, () => _answer(Id, s), () => _answer(Id, OutfitFacts.None)))];
        }
        foreach (var answer in Answers)
        {
            var s = answer.State;
            var states = string.Join(" / ", sayable[s].Select(PresetText.State));
            // one answer standing for several states, as a vocabulary with no grades, is named for what it asks
            var alone = Answers.Count == 1 && sayable[s].Count > 1;
            var meaning = sayable[s].Count == 1 ? PresetText.StateTip(Id, s) : alone ? Lines(states, Strings.OutfitMergedTip) : Strings.OutfitMergedTip;
            answer.Show(alone ? DetailLabel : states, Lines(meaning, applies(Id, s)), said == s, partly.Contains(s), suggested == s, suggested == s ? why(Id, s) : null);
        }
        this.RaisePropertyChanged(nameof(Chosen));
        IsShown = asked && sayable.Count > 0;
        Label = Joined.Count > 0 ? Strings.OutfitStyle : Id == Underwear && beneath ? Strings.OutfitUnderwearBeneath : PresetText.Fact(Id);
    }

    private const string Underwear = "panties";

    /// <returns>The lines one after the other, leaving out a missing one; null for neither.</returns>
    /// <param name="first">The first.</param>
    /// <param name="second">The second.</param>
    public static string? Lines(string? first, string? second) => first is null ? second : second is null ? first : $"{first}\n{second}";
}

/// <summary>One answer to a question, chosen when the records' Traits say it; choosing it says it of them, and unchoosing it says none.</summary>
/// <param name="state">The state it says.</param>
/// <param name="choose">Says it.</param>
/// <param name="clear">Says none of its question.</param>
internal sealed class OutfitAnswer(string state, Action choose, Action clear) : ReactiveObject
{
    private bool _chosen;

    public string State { get; } = state;

    public string Label
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = state;

    /// <summary>Whether some of the records' Traits say it and others' do not.</summary>
    public bool IsPartial
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the outfit Recipes suggest it.</summary>
    public bool IsSuggested
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What it means, and why it is suggested where it is.</summary>
    public string? Tip
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool IsChosen
    {
        get => _chosen;
        set
        {
            if (value != _chosen)
            {
                (value ? choose : clear)();
            }
        }
    }

    /// <summary>Shows what the records' Traits say of it, a button pressed or not pressed by hand going back to that.</summary>
    /// <param name="label">What it is called.</param>
    /// <param name="meaning">What it means; null for no text.</param>
    /// <param name="chosen">Whether the records' Traits say it.</param>
    /// <param name="partly">Whether some of the records' Traits say it and others' do not.</param>
    /// <param name="suggested">Whether the outfit Recipes suggest it.</param>
    /// <param name="why">Why; null for no reason given.</param>
    public void Show(string label, string? meaning, bool chosen, bool partly, bool suggested, string? why)
    {
        (Label, _chosen, IsPartial, IsSuggested) = (label, chosen, partly && !chosen, suggested);
        Tip = OutfitQuestion.Lines(meaning, why);
        this.RaisePropertyChanged(nameof(IsChosen));
    }

    public override string ToString() => Label;
}

/// <summary>The questions about one area of the body, shown while any of them is.</summary>
/// <param name="title">The area's name.</param>
/// <param name="rows">Its questions asked as rows, each with the questions detailing it, in the order asked.</param>
/// <param name="sharesRowWithNext">Whether the card after it stands in the same row.</param>
internal sealed class OutfitCard(string title, IReadOnlyList<OutfitQuestion> rows, bool sharesRowWithNext) : ReactiveObject
{
    private static readonly (Func<string> Title, (string Fact, string[] Details)[] Rows, bool SharesRowWithNext)[] Layout =
    [
        (() => Strings.OutfitCardOutfit, [("piece", []), ("whole", []), ("look", []), ("bondage", ["+harness", "+leather"]), ("wealth", []), ("cape", []), ("modesty", [])], false),
        (() => Strings.OutfitCardChest, [("armorTop", []), ("top", ["topSheer", "topTight", "sleeves", "cropTop", "halter", "sideBoob", "frontOnly"]), ("bra", ["braSheer"]), ("chestCurtain", ["chestFlashRisk"])], true),
        (() => Strings.OutfitCardHips,
            [
                ("armorBottom", []), ("bottom", ["bottomSheer", "bottomTight"]), ("skirt", ["skirtSheer", "skirtTight", "pelvicFlashRisk", "assFlashRisk"]), ("panties", ["pantiesSheer"]),
                ("pelvicCurtain", ["pelvicFlashRisk"]),
            ], true),
        (() => Strings.OutfitCardRear, [("assCurtain", ["assFlashRisk"])], false),
        (() => Strings.OutfitCardLegs, [("shoes", []), ("legs", ["legsSheer", "legsShiny"])], true),
        (() => Strings.OutfitCardAreas, [("nipples", []), ("navel", []), ("waist", []), ("genitals", [])], false),
    ];

    public string Title => title;

    /// <summary>The questions asked as rows.</summary>
    public IReadOnlyList<OutfitQuestion> Rows => rows;

    /// <summary>Every question it asks, rows, their details and those joined to them.</summary>
    public IReadOnlyList<OutfitQuestion> Questions => [.. rows.SelectMany(r => (IEnumerable<OutfitQuestion>)[r, .. r.Details, .. r.Joined]).Distinct()];

    public bool SharesRowWithNext => sharesRowWithNext;

    public bool IsShown
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <returns>Every question in its area's card, the details beside the question they detail.</returns>
    public static IReadOnlyList<OutfitCard> Of(IReadOnlyList<OutfitQuestion> questions)
    {
        OutfitQuestion Question(string fact) => questions.Single(q => q.Id == fact);
        // a detail named with + joins its answers to the row's own, as buttons of their own
        OutfitQuestion Row((string Fact, string[] Details) layout)
        {
            var row = Question(layout.Fact);
            row.Details = [.. layout.Details.Where(d => d[0] != '+').Select(Question)];
            row.Joined = [.. layout.Details.Where(d => d[0] == '+').Select(d => Question(d[1..]))];
            return row;
        }
        return [.. Layout.Select(c => new OutfitCard(c.Title(), [.. c.Rows.Select(Row)], c.SharesRowWithNext))];
    }

    public void Refresh()
    {
        foreach (var row in rows)
        {
            row.Refresh();
        }
        IsShown = rows.Any(q => q.IsRowShown);
    }
}
