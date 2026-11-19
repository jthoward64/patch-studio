// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Writes one of the project's own rules over a record type: what to find records by, and keywords and Traits to give them.</summary>
internal sealed class RuleEditorViewModel : ReactiveObject, IDisposable
{
    private readonly ProjectSession _session;
    private readonly IDisposable _counting;

    /// <param name="session">The project.</param>
    /// <param name="recordType">The type the rule is over.</param>
    /// <param name="editing">The rule it replaces; null for a new one.</param>
    /// <param name="choices">What the rule can pick from, read for the type.</param>
    /// <param name="matching">How many records a rule matches; the session's count when null.</param>
    private RuleEditorViewModel(ProjectSession session, string recordType, Rule? editing, RuleChoices choices, Func<Rule, int>? matching)
    {
        matching ??= session.Matching;
        (_session, RecordType, Editing) = (session, recordType, editing);
        Title = Formats.Format(editing is null ? Formats.RuleEditorNew : Formats.RuleEditorEdit, recordType);
        var form = editing is null ? null : RuleForm.Of(editing, session.Modlist);
        All = new(Strings.RuleEditorAll, choices.Used, form?.All ?? []);
        Any = new(Strings.RuleEditorAny, choices.Used, form?.Any ?? []);
        None = new(Strings.RuleEditorNone, choices.Used, form?.None ?? []);
        NameContains = form?.NameContains ?? "";
        if (choices.Slots is { } slots)
        {
            Slots = new(Strings.RuleEditorSlots, slots, form?.Slots ?? []);
        }
        Plugins = new(Strings.RuleEditorPlugins, choices.Plugins, form?.Plugins ?? []);
        Ranges = [.. choices.Fields.Select(f => new RuleRangeViewModel(f, form?.Ranges.FirstOrDefault(r => r.Field == f)))];
        Add = new(Strings.RuleEditorAdd, choices.Keywords, form?.Add ?? []);
        Remove = new(Strings.RuleEditorRemove, choices.Used, form?.Remove ?? []);
        Traits = new(Strings.RuleEditorTraits, choices.Traits, form?.Traits ?? [], choices.TraitTips.Of);
        var built = Observable.Merge(
            [
                // Chosen is the only property picks raise
                .. new[] { All, Any, None, Plugins, Add, Remove, Traits }.Select(p => p.Changed.Select(_ => Unit.Default)),
                Slots?.Changed.Select(_ => Unit.Default) ?? Observable.Empty<Unit>(),
                this.WhenAnyValue(e => e.NameContains).Select(_ => Unit.Default),
                .. Ranges.Select(r => r.WhenAnyValue(e => e.Min, e => e.Max).Select(_ => Unit.Default)),
            ])
            .Select(_ => Build());
        _counting = built.Throttle(TimeSpan.FromMilliseconds(250))
            .Latest((b, cancel) => Task.Run(() => b.Rule is { } rule ? Formats.Format(Formats.RuleEditorMatches, matching(rule)) : b.Problem, cancel))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(counted => Said = ProblemText.Optional(counted.Error) ?? counted.Result);
        Save = ReactiveCommand.Create(() => Built = Build().Rule, built.Select(b => b.Rule is not null));
        AddNewKeyword = ReactiveCommand.Create(
            () =>
            {
                Add.Pick(NewKeyword.Trim());
                NewKeyword = "";
            },
            this.WhenAnyValue(e => e.NewKeyword).Select(k => k.Trim().Length > 0));
    }

    /// <summary>An editor for a rule over the type, its choices read off the UI thread.</summary>
    /// <param name="session">The project.</param>
    /// <param name="recordType">The type the rule is over.</param>
    /// <param name="editing">The rule it replaces; null for a new one.</param>
    /// <param name="matching">How many records a rule matches; the session's count when null.</param>
    public static async Task<RuleEditorViewModel> OpenAsync(ProjectSession session, string recordType, Rule? editing, Func<Rule, int>? matching = null) =>
        new(session, recordType, editing, await Task.Run(() => RuleChoices.Of(session, recordType)).ConfigureAwait(true), matching);

    public string RecordType { get; }

    /// <summary>The rule being changed; null for a new one.</summary>
    public Rule? Editing { get; }

    public string Title { get; }

    /// <summary>Keywords a record must carry every one of, by editor ID.</summary>
    public RulePicks<string> All { get; }

    /// <summary>Keywords it must carry one of.</summary>
    public RulePicks<string> Any { get; }

    /// <summary>Keywords it must carry none of.</summary>
    public RulePicks<string> None { get; }

    public string NameContains
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Biped slots it must take one of; null for a type without slots.</summary>
    public RulePicks<int>? Slots { get; }

    /// <summary>Plugins, by file name, one of which must define it.</summary>
    public RulePicks<string> Plugins { get; }

    /// <summary>Bounds on each number field the type carries.</summary>
    public IReadOnlyList<RuleRangeViewModel> Ranges { get; }

    /// <summary>Keywords given, by editor ID.</summary>
    public RulePicks<string> Add { get; }

    /// <summary>Keywords taken off.</summary>
    public RulePicks<string> Remove { get; }

    /// <summary>Traits applied, by qualified name.</summary>
    public RulePicks<string> Traits { get; }

    /// <summary>The editor ID of a keyword to give that no plugin defines.</summary>
    public string NewKeyword
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public ReactiveCommand<Unit, Unit> AddNewKeyword { get; }

    /// <summary>How many records the rule matches, or why there is no rule yet.</summary>
    public string? Said
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The rule saved; null until then.</summary>
    public Rule? Built { get; private set; }

    public ReactiveCommand<Unit, Rule?> Save { get; }

    /// <summary>The action saving records: the rule added, or put in place of the one edited.</summary>
    public ProjectAction? Action => Built is not { } rule ? null : Editing is { } old ? new ReplaceRule(old, [rule]) : new AddRule(rule);

    public void Dispose() => _counting.Dispose();

    private (Rule? Rule, string? Problem) Build()
    {
        var ranges = Ranges.Select(r => r.Read()).ToList();
        if (ranges.Select(r => r.Problem).OfType<string>().FirstOrDefault() is { } problem)
        {
            return (null, problem);
        }
        var built = new RuleForm(
            RecordType, All.Chosen, Any.Chosen, None.Chosen, NameContains.Trim(), Slots?.Chosen ?? [], Plugins.Chosen, [.. ranges.Select(r => r.Range).OfType<InRange>()],
            Add.Chosen, Remove.Chosen, Traits.Chosen).Build(_session.Modlist);
        return built.TryGet(out var rule, out var error) ? (rule, null) : (null, ProblemText.Of(error));
    }

}
