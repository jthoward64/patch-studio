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

/// <summary>The Health Checks panel: each check's line and findings, kept current as the project and modlist change.</summary>
internal sealed class HealthViewModel : ReactiveObject, IDisposable
{
    private static readonly TimeSpan FlashFor = TimeSpan.FromSeconds(3);

    private readonly CompositeDisposable _subscriptions = [];
    private readonly Subject<Request> _requests = new();
    private readonly Subject<Unit> _worsened = new();
    private ProjectSession? _session;
    // the state of the session's patchers, touched only by one request at a time
    private (PatcherSessions Patchers, HealthState State)? _state;
    private HealthReading? _reading;
    private readonly IMachine _machine;

    /// <param name="sessions">The open session after each change and each reopening; null once none is open.</param>
    /// <param name="carryOut">Carries out a finding's fix.</param>
    /// <param name="act">Applies project actions as one undo step.</param>
    /// <param name="machine">The computer.</param>
    public HealthViewModel(IObservable<ProjectSession?> sessions, Func<FindingAction, Task> carryOut, Func<IReadOnlyList<ProjectAction>, Task> act, IMachine machine)
    {
        _machine = machine;
        CarryOut = ReactiveCommand.CreateFromTask<FindingRowViewModel>(async row =>
        {
            await carryOut(row.Finding.Action!).ConfigureAwait(true);
            _requests.OnNext(new Request(_session, null));
        });
        ChooseRecords = ReactiveCommand.CreateFromTask<FindingRowViewModel>(row => carryOut(new SelectRecords(row.Records)));
        Acknowledge = ReactiveCommand.CreateFromTask<FindingRowViewModel>(row => Acknowledging(act, () => _reading!.Acknowledged.Of(row.Check, row.Finding)));
        AcknowledgeKind = ReactiveCommand.CreateFromTask<FindingRowViewModel>(row => act([new AcknowledgeFindings([new CodeAcknowledged(row.Check, row.Finding.Code)])]));
        AcknowledgeCheck = ReactiveCommand.CreateFromTask<CheckRowViewModel>(row => act([new AcknowledgeFindings([new CheckAcknowledged(row.Name)])]));
        Unacknowledge = ReactiveCommand.CreateFromTask<FindingRowViewModel>(row =>
            act([new AcknowledgeFindings(_reading!.Acknowledged.Covering(row.Check, row.Finding), Clear: true)]));
        Forget = ReactiveCommand.CreateFromTask<UnusedRowViewModel>(row => act([new AcknowledgeFindings([row.Acknowledgement], Clear: true)]));
        ShowAll = ReactiveCommand.Create(() => ShowLayer(null));
        Run = ReactiveCommand.Create<CheckRowViewModel>(row => _requests.OnNext(new Request(_session, row.Name)));
        RunFull = ReactiveCommand.Create<CheckRowViewModel>(row => _requests.OnNext(new Request(_session, row.Name, Thorough: true)));
        _subscriptions.Add(Observable.Merge(CarryOut.ThrownExceptions, ChooseRecords.ThrownExceptions, Acknowledge.ThrownExceptions, AcknowledgeKind.ThrownExceptions, AcknowledgeCheck.ThrownExceptions,
                Unacknowledge.ThrownExceptions, Forget.ThrownExceptions)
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
        _subscriptions.Add(sessions.Subscribe(session => _requests.OnNext(new Request(_session = session, null))));
        _subscriptions.Add(_requests
            .Select(r => Observable.FromAsync(() => Task.Run(() => Read(r)))
                .Select(reading => (Reading: reading, Error: (string?)null))
                .Catch((Exception e) =>
                {
                    Log.For(WorkLog.Category).RequestFailed(nameof(HealthViewModel), e);
                    return Observable.Return<(HealthReading? Reading, string? Error)>((null, ProblemText.Of(e)));
                }))
            .Concat()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a => Show(a.Reading, a.Error)));
    }

    /// <summary>A line per check, the worst first.</summary>
    public IReadOnlyList<CheckRowViewModel> Checks
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The layer whose findings alone are listed, by its ID; null to list every finding.</summary>
    public string? Layer
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Says which layer's findings are listed; null when all are.</summary>
    public string? Filter
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Lists every finding again.</summary>
    public ReactiveCommand<Unit, Unit> ShowAll { get; }

    /// <summary>What the checks found about each layer, by its ID, whichever layer is listed.</summary>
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

    /// <summary>The panel's name and the worst level in words, for the status bar's button.</summary>
    public string Summary => Punctuation.Labeled(Strings.PanelHealth, Worst switch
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

    /// <summary>Ticks when the worst level rises: from ok to worth a look, or to wrong.</summary>
    public IObservable<Unit> Worsened => _worsened;

    public ReactiveCommand<FindingRowViewModel, Unit> CarryOut { get; }

    /// <summary>Selects the records a finding lists in the record list.</summary>
    public ReactiveCommand<FindingRowViewModel, Unit> ChooseRecords { get; }

    public ReactiveCommand<FindingRowViewModel, Unit> Acknowledge { get; }

    public ReactiveCommand<FindingRowViewModel, Unit> AcknowledgeKind { get; }

    public ReactiveCommand<CheckRowViewModel, Unit> AcknowledgeCheck { get; }

    public ReactiveCommand<FindingRowViewModel, Unit> Unacknowledge { get; }

    public ReactiveCommand<UnusedRowViewModel, Unit> Forget { get; }

    /// <summary>Runs a check that runs only when asked.</summary>
    public ReactiveCommand<CheckRowViewModel, Unit> Run { get; }

    /// <summary>Runs a check's fuller, slower run.</summary>
    public ReactiveCommand<CheckRowViewModel, Unit> RunFull { get; }

    /// <summary>Lists only the findings about a layer, or every finding.</summary>
    /// <param name="layer">The layer's ID; null for every finding.</param>
    public void ShowLayer(string? layer)
    {
        Layer = layer;
        List();
    }

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
        _worsened.Dispose();
    }

    private static async Task Acknowledging(Func<IReadOnlyList<ProjectAction>, Task> act, Func<Acknowledgement> acknowledgement) =>
        await act([new AcknowledgeFindings([await Task.Run(acknowledgement).ConfigureAwait(true)])]).ConfigureAwait(true);

    private HealthReading? Read(Request request)
    {
        if (request.Session is not { } session)
        {
            _state = null;
            return null;
        }
        var state = _state is { } kept && ReferenceEquals(kept.Patchers, session.Patchers) ? kept.State : HealthState.Of(session.Patchers);
        var project = new SessionProjectView(session, () => Tools.LayerBuilders.States(session).Where(s => s.Value.Needed)
            .ToDictionary(s => s.Key, s => (IReadOnlyList<string>)(s.Value.Reasons?.Split('\n') ?? [s.Value.Tag!]), StringComparer.Ordinal));
        state = request.Check is { } check ? state.Run(check, request.Thorough, session.Modlist, project, _machine) : state.Refresh(session.Modlist, project, _machine);
        _state = (session.Patchers, state);
        return HealthReading.Of(session, state);
    }

    private void Show(HealthReading? reading, string? error)
    {
        if (error is not null)
        {
            Message = error;
            return;
        }
        var before = Worst;
        _reading = reading;
        (Unused, Worst, Message) = (reading?.Unused ?? [], reading?.Worst ?? HealthLevel.Ok, null);
        Layers = LayerHealth.Of(reading?.Checks ?? []);
        List();
        this.RaisePropertyChanged(nameof(Empty));
        if (Worst > before)
        {
            _worsened.OnNext(Unit.Default);
        }
    }

    private void List()
    {
        var all = _reading?.Checks ?? [];
        if (Layer is not { } layer)
        {
            (Checks, Filter) = (all, null);
            return;
        }
        var about = new LayerSubject(layer);
        Checks =
        [
            .. all.Select(c => c.Findings.Where(f => f.Finding.Subjects.Contains(about)).ToList() is var findings
                    ? c with { Findings = findings, Level = LayerHealth.LevelOf(findings) }
                    : c)
                .Where(c => c.Findings.Count > 0),
        ];
        Filter = Formats.Format(Formats.HealthOnlyLayer, _session?.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Name ?? layer);
    }

    // a check named runs whether live or not; none named refreshes the live ones
    private sealed record Request(ProjectSession? Session, string? Check, bool Thorough = false);
}
