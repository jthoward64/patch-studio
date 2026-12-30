// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Health;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Logging;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Health;

/// <summary>The project's health checks: what each found, kept current as the project and modlist change, and what the user does about it.</summary>
internal sealed class HealthViewModel : ReactiveObject, IDisposable
{
    private static readonly TimeSpan FlashFor = TimeSpan.FromSeconds(3);

    private readonly CompositeDisposable _subscriptions = [];
    private readonly Subject<Request> _requests = new();
    // what was asked and not yet shown, the one under way first
    private readonly List<Request> _queue = [];
    private readonly Subject<Unit> _worsened = new();
    private ProjectSession? _session;
    // the state of the session's patchers, touched only by one request at a time
    private (PatcherSessions Patchers, HealthState State)? _state;
    // likewise
    private ShownRuleLines? _lines;
    private HealthReading? _reading;
    private readonly IMachine _machine;
    private readonly Func<ProjectSession, IReadOnlyDictionary<string, Tools.LayerBuild>> _builds;

    /// <param name="sessions">The open session after each change and each reopening; null once none is open.</param>
    /// <param name="carryOut">Carries out a finding's fix.</param>
    /// <param name="act">Applies project actions as one undo step.</param>
    /// <param name="canAct">Whether the project can be changed now.</param>
    /// <param name="machine">The computer.</param>
    /// <param name="builds">How the project's built layers stand, by ID; not called on the UI thread.</param>
    /// <param name="compare">Sets a record's versions side by side.</param>
    public HealthViewModel(
        IObservable<ProjectSession?> sessions, Func<FindingAction, Task> carryOut, Func<IReadOnlyList<ProjectAction>, Task> act, IObservable<bool> canAct, IMachine machine,
        Func<ProjectSession, IReadOnlyDictionary<string, Tools.LayerBuild>> builds, Action<RecordSubject> compare)
    {
        (_machine, _builds) = (machine, builds);
        List = new(layer => _session?.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Name, ProgressOf);
        Open = ReactiveCommand.Create<string?>(List.Open);
        CarryOut = ReactiveCommand.CreateFromTask<FindingRowViewModel>(
            async row =>
            {
                await carryOut(row.Finding.Action!).ConfigureAwait(true);
                Ask(new Request(_session, null));
            },
            canAct);
        ChooseRecords = ReactiveCommand.CreateFromTask<FindingRowViewModel>(row => carryOut(new SelectRecords(row.Records)), canAct);
        Compare = ReactiveCommand.Create<SubjectRowViewModel>(row => compare(row.Record!));
        Acknowledge = ReactiveCommand.CreateFromTask<FindingRowViewModel>(row => AcknowledgeAsync(act, [row]), canAct);
        AcknowledgeAll = ReactiveCommand.CreateFromTask<HealthGroupItem>(group => AcknowledgeAsync(act, group.Open), canAct);
        IgnoreKind = ReactiveCommand.CreateFromTask<(string Check, string Code)>(kind => act([new AcknowledgeFindings([new CodeAcknowledged(kind.Check, kind.Code)])]), canAct);
        IgnoreCheck = ReactiveCommand.CreateFromTask<CheckRowViewModel>(row => act([new AcknowledgeFindings([new CheckAcknowledged(row.Name)])]), canAct);
        Restore = ReactiveCommand.CreateFromTask<FindingRowViewModel>(row =>
            act([new AcknowledgeFindings(_reading!.Acknowledged.Covering(row.Check, row.Finding), Clear: true)]), canAct);
        Forget = ReactiveCommand.CreateFromTask<UnusedRowViewModel>(row => act([new AcknowledgeFindings([row.Acknowledgement], Clear: true)]), canAct);
        Run = ReactiveCommand.Create<CheckRowViewModel>(row => Ask(row, thorough: false));
        RunFull = ReactiveCommand.Create<CheckRowViewModel>(row => Ask(row, thorough: true));
        _subscriptions.Add(Observable.Merge(CarryOut.ThrownExceptions, ChooseRecords.ThrownExceptions, Acknowledge.ThrownExceptions, AcknowledgeAll.ThrownExceptions, IgnoreKind.ThrownExceptions,
                IgnoreCheck.ThrownExceptions, Restore.ThrownExceptions, Forget.ThrownExceptions)
            .Subscribe(e => Message = ProblemText.Of(e)));
        _subscriptions.Add(this.WhenAnyValue(h => h.Worst).Subscribe(_ =>
        {
            this.RaisePropertyChanged(nameof(Glyph));
            this.RaisePropertyChanged(nameof(IsOk));
            this.RaisePropertyChanged(nameof(IsWarning));
            this.RaisePropertyChanged(nameof(IsProblem));
            this.RaisePropertyChanged(nameof(Summary));
        }));
        _subscriptions.Add(Observable.Switch(_worsened.Select(_ => Observable.Return(true).Concat(Observable.Return(false).Delay(FlashFor, RxSchedulers.MainThreadScheduler))))
            .Subscribe(on => IsFlashing = on));
        _subscriptions.Add(_requests
            .Select(r => Observable.Defer(() => _queue.Exists(q => ReferenceEquals(q, r))
                    ? Observable.FromAsync(cancel => Task.Run(() => Read(r, cancel), cancel))
                        .Select(reading => (Reading: reading, Error: (string?)null))
                        .Catch((Exception e) =>
                        {
                            Log.For(WorkLog.Category).RequestFailed(nameof(HealthViewModel), e);
                            return Observable.Return<(HealthReading? Reading, string? Error)>((null, ProblemText.Of(e)));
                        })
                    : Observable.Empty<(HealthReading? Reading, string? Error)>())
                // so the next is looked up in the queue on the UI thread, once this one is shown
                .ObserveOn(RxSchedulers.MainThreadScheduler))
            .Concat()
            .Subscribe(a => Show(a.Reading, a.Error)));
        _subscriptions.Add(sessions.Subscribe(session => Ask(new Request(_session = session, null))));
    }

    /// <summary>What the window lists.</summary>
    public HealthListViewModel List { get; }

    /// <summary>Opens the window, at the findings about a layer given its ID.</summary>
    public ReactiveCommand<string?, Unit> Open { get; }

    /// <summary>Each check as last read, the worst first.</summary>
    public IReadOnlyList<CheckRowViewModel> Checks
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>What the checks found about each layer, by its ID.</summary>
    public IReadOnlyDictionary<string, LayerHealth> Layers
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = new Dictionary<string, LayerHealth>();

    /// <summary>The acknowledgements nothing matches now.</summary>
    public IReadOnlyList<UnusedRowViewModel> Unused
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The worst level found, leaving out what the user acknowledged; ok with nothing open.</summary>
    public HealthLevel Worst
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Why the checks could not be read, or a fix not carried out; null when nothing went wrong.</summary>
    public string? Message
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The worst level's glyph, for the status bar.</summary>
    public string Glyph => HealthGlyph.Of(Worst);

    public bool IsOk => Worst == HealthLevel.Ok;

    public bool IsWarning => Worst == HealthLevel.Warning;

    public bool IsProblem => Worst == HealthLevel.Problem;

    /// <summary>The window's title and the worst level in words, for the status bar's button.</summary>
    public string Summary => Punctuation.Labeled(Strings.HealthTitle, Worst switch
    {
        HealthLevel.Ok or HealthLevel.Info => Strings.HealthLevelOk,
        HealthLevel.Warning => Strings.HealthLevelWarning,
        HealthLevel.Problem => Strings.HealthLevelProblem,
        _ => throw new ArgumentOutOfRangeException(nameof(Worst), Worst, null),
    });

    /// <summary>Whether the status bar's button flashes: for a few seconds after health got worse.</summary>
    public bool IsFlashing
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Says that no installed patcher has health checks; null when one has.</summary>
    public string? Empty => _reading is { State.Checks.Count: 0 } ? Strings.HealthNoChecks : null;

    /// <summary>Whether the checks run for the first time, with nothing to list yet.</summary>
    public bool IsReading => _reading is null && _queue.Any(r => r.Session is not null);

    /// <summary>Ticks when the worst level rises: from ok to worth a look, or to wrong.</summary>
    public IObservable<Unit> Worsened => _worsened;

    public ReactiveCommand<FindingRowViewModel, Unit> CarryOut { get; }

    /// <summary>Selects the records a finding lists in the record list.</summary>
    public ReactiveCommand<FindingRowViewModel, Unit> ChooseRecords { get; }

    /// <summary>Sets a record's versions side by side.</summary>
    public ReactiveCommand<SubjectRowViewModel, Unit> Compare { get; }

    /// <summary>Sets a finding aside until what it is about changes.</summary>
    public ReactiveCommand<FindingRowViewModel, Unit> Acknowledge { get; }

    /// <summary>Acknowledges each finding listed under a heading, as one undo step.</summary>
    public ReactiveCommand<HealthGroupItem, Unit> AcknowledgeAll { get; }

    /// <summary>Sets every finding of a kind aside for good.</summary>
    public ReactiveCommand<(string Check, string Code), Unit> IgnoreKind { get; }

    /// <summary>Sets every finding of a check aside for good.</summary>
    public ReactiveCommand<CheckRowViewModel, Unit> IgnoreCheck { get; }

    /// <summary>Lists a finding set aside again, with the others ignored along with it.</summary>
    public ReactiveCommand<FindingRowViewModel, Unit> Restore { get; }

    public ReactiveCommand<UnusedRowViewModel, Unit> Forget { get; }

    /// <summary>Runs a check that runs only when asked.</summary>
    public ReactiveCommand<CheckRowViewModel, Unit> Run { get; }

    /// <summary>Runs a check's fuller, slower run.</summary>
    public ReactiveCommand<CheckRowViewModel, Unit> RunFull { get; }

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
        _worsened.Dispose();
    }

    // stamping reads files
    private async Task AcknowledgeAsync(Func<IReadOnlyList<ProjectAction>, Task> act, IReadOnlyList<FindingRowViewModel> rows)
    {
        var acknowledged = _reading!.Acknowledged;
        await act([new AcknowledgeFindings(await Task.Run(() => rows.Select(r => acknowledged.Of(r.Check, r.Finding)).Distinct().ToArray()).ConfigureAwait(true))]).ConfigureAwait(true);
    }

    private void Ask(CheckRowViewModel check, bool thorough)
    {
        if (ProgressOf(check.Name) == CheckProgress.None)
        {
            Ask(new Request(_session, check.Name, thorough));
        }
    }

    private void Ask(Request request)
    {
        // a refresh reads the session as it is by then, so the last one waiting is enough; with no session none is
        for (var i = _queue.Count - 1; i > 0; i--)
        {
            if (request.Session is null || (request.Check is null && _queue[i].Check is null))
            {
                _queue.RemoveAt(i);
            }
        }
        _queue.Add(request);
        ShowProgress();
        _requests.OnNext(request);
    }

    private CheckProgress ProgressOf(string check) => _queue.FindIndex(r => r.Check == check) switch
    {
        < 0 => CheckProgress.None,
        0 => CheckProgress.Running,
        _ => CheckProgress.Waiting,
    };

    private void ShowProgress()
    {
        List.ShowProgress();
        this.RaisePropertyChanged(nameof(IsReading));
    }

    private HealthReading? Read(Request request, CancellationToken cancel)
    {
        if (request.Session is not { } session)
        {
            (_state, _lines) = (null, null);
            return null;
        }
        var state = _state is { } kept && ReferenceEquals(kept.Patchers, session.Patchers) ? kept.State : HealthState.Of(session.Patchers);
        var project = new SessionProjectView(session, () => _builds(session).Where(s => s.Value.Needed)
            .ToDictionary(s => s.Key, s => (IReadOnlyList<string>)(s.Value.Reasons?.Split('\n') ?? [s.Value.Tag!]), StringComparer.Ordinal));
        state = request.Check is { } check ? state.Run(check, request.Thorough, session.Modlist, project, _machine) : state.Refresh(session.Modlist, project, _machine, cancel);
        _state = (session.Patchers, state);
        cancel.ThrowIfCancellationRequested();
        if (!ReferenceEquals(_lines?.Modlist, session.Modlist))
        {
            _lines = new(session.Modlist);
        }
        return HealthReading.Of(session, state, project, _machine, _lines!);
    }

    private void Show(HealthReading? reading, string? error)
    {
        _queue.RemoveAt(0);
        if (error is not null)
        {
            Message = error;
            ShowProgress();
            return;
        }
        var before = Worst;
        _reading = reading;
        (Checks, Unused, Worst, Message) = (reading?.Checks ?? [], reading?.Unused ?? [], reading?.Worst ?? HealthLevel.Ok, null);
        Layers = LayerHealth.Of(Checks);
        List.Show(reading);
        ShowProgress();
        this.RaisePropertyChanged(nameof(Empty));
        if (Worst > before)
        {
            _worsened.OnNext(Unit.Default);
        }
    }

    // a check named runs whether live or not; none named refreshes the live ones
    private sealed record Request(ProjectSession? Session, string? Check, bool Thorough = false);
}
