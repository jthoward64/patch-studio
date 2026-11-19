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

/// <summary>Writes one of the project's own rules over a record type: keywords and a name to find records by, keywords and Traits to give them.</summary>
internal sealed class RuleEditorViewModel : ReactiveObject, IDisposable
{
    private readonly IDisposable _counting;

    /// <param name="session">The project.</param>
    /// <param name="recordType">The type the rule is over.</param>
    /// <param name="editing">The rule it replaces; null for a new one.</param>
    public RuleEditorViewModel(ProjectSession session, string recordType, Rule? editing)
    {
        (RecordType, Editing) = (recordType, editing);
        Title = Formats.Format(editing is null ? Formats.RuleEditorNew : Formats.RuleEditorEdit, recordType);
        Keywords = string.Join(", ", session.KeywordsUsedOn(recordType));
        if (editing is not null && RuleForm.Of(editing, session.Modlist) is { } form)
        {
            (All, Any, None, NameContains, Add, Remove, Traits) =
                (Join(form.All), Join(form.Any), Join(form.None), form.NameContains, Join(form.Add), Join(form.Remove), Join(form.Traits));
        }
        var built = this.WhenAnyValue(e => e.All, e => e.Any, e => e.None, e => e.NameContains, e => e.Add, e => e.Remove, e => e.Traits)
            .Select(_ => Form().Build(session.Modlist));
        _counting = Observable.Switch(built.Throttle(TimeSpan.FromMilliseconds(250))
                .Select(b => Observable.FromAsync(() => Task.Run(() => b.TryGet(out var rule, out var problem) ? Formats.Format(Formats.RuleEditorMatches, session.Matching(rule)) : ProblemText.Of(problem)))))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(said => Said = said);
        Save = ReactiveCommand.Create<Rule?>(() => Built = Form().Build(session.Modlist).Unwrap(), built.Select(b => b.Problem is null));
    }

    public string RecordType { get; }

    /// <summary>The rule being changed; null for a new one.</summary>
    public Rule? Editing { get; }

    public string Title { get; }

    /// <summary>The keywords the load order uses on the type, to pick from.</summary>
    public string Keywords { get; }

    public string All
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Any
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string None
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string NameContains
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Add
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Remove
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Traits
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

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

    private RuleForm Form() => new(RecordType, Split(All), Split(Any), Split(None), NameContains.Trim(), Split(Add), Split(Remove), Split(Traits));

    private static List<string> Split(string text) => [.. text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

    private static string Join(IEnumerable<string> items) => string.Join(", ", items);
}
