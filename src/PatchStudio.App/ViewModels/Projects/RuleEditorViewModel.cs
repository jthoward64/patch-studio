// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive;
using System.Reactive.Linq;
using Mutagen.Bethesda;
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
    /// <param name="matching">How many records a rule matches; the session's count when null.</param>
    public RuleEditorViewModel(ProjectSession session, string recordType, Rule? editing, Func<Rule, int>? matching = null)
    {
        matching ??= session.Matching;
        (_session, RecordType, Editing) = (session, recordType, editing);
        Title = Formats.Format(editing is null ? Formats.RuleEditorNew : Formats.RuleEditorEdit, recordType);
        var form = editing is null ? null : RuleForm.Of(editing, session.Modlist);
        var used = Labelled(session.KeywordsUsedOn(recordType));
        All = new(Strings.RuleEditorAll, used, form?.All ?? []);
        Any = new(Strings.RuleEditorAny, used, form?.Any ?? []);
        None = new(Strings.RuleEditorNone, used, form?.None ?? []);
        NameContains = form?.NameContains ?? "";
        var (fields, slots) = session.TestsOn(recordType);
        if (slots)
        {
            var game = session.Modlist.Release.ToCategory();
            Slots = new(Strings.RuleEditorSlots, Core.Records.BipedSlots.All.Select(s => (s, $"{s.ToString(CultureInfo.CurrentCulture)} {SlotNames.Of(game, s)}")), form?.Slots ?? []);
        }
        Plugins = new(Strings.RuleEditorPlugins, Labelled(session.Modlist.LoadOrder.Select(p => p.FileName.String)), form?.Plugins ?? []);
        Ranges = [.. fields.Select(f => new RuleRangeViewModel(f, form?.Ranges.FirstOrDefault(r => r.Field == f)))];
        Add = new(Strings.RuleEditorAdd, Labelled(session.Modlist.Keywords.Select(session.Modlist.KeywordEditorId).OfType<string>().Order(StringComparer.OrdinalIgnoreCase)), form?.Add ?? []);
        Remove = new(Strings.RuleEditorRemove, used, form?.Remove ?? []);
        Traits = new(
            Strings.RuleEditorTraits,
            session.Patchers.Traits.Select(t => (t.QualifiedName, Label: Formats.Format(Formats.RuleEditorTraitChoice, t.Trait.Info.DisplayName, t.Group)))
                .OrderBy(t => t.Label, StringComparer.CurrentCultureIgnoreCase),
            form?.Traits ?? []);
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

    private static List<(string, string)> Labelled(IEnumerable<string> items) => [.. items.Select(i => (i, i))];
}
