// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Settings;
using PatchStudio.Core.Facts;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Sets;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Traits;
using PatchStudio.ViewModels.Traits.Entries;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A tab of Traits: the selection as it changes, or records kept in a tab of their own.</summary>
/// <remarks>Fields set by hand apply to the records the tab last showed.</remarks>
internal sealed class TraitsTab : IDisposable
{
    private readonly Func<Task<ProjectSession>> _session;
    private readonly ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> _act;
    private readonly ReactiveCommand<Func<ProjectSession, IReadOnlyList<ProjectAction>>, Unit> _plan;
    private readonly ReactiveCommand<Func<ProjectSession, Project, ClearedEdits>, Unit>? _clear;
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<TraitsTarget> _requests = new() { IsShown = true };
    private readonly Action<string[]> _problems;
    private readonly BehaviorSubject<TraitsTarget> _shownTargets = new(new TraitsTarget([]));
    private readonly RecordFieldsViewModel _record;
    private readonly DistributeViewModel _distribute;
    private TraitsTarget _shown = new([]);
    // whether the user has moved on from the records shown, so nothing typed since is for them
    private bool _left;
    // what was typed for records shown before and is still being set on them
    private Task _leaving = Task.CompletedTask;
    // how many targets have been asked for, and which of them the Traits and the suggestions shown are for
    private int _asked;
    private int _traitsFor;
    private int _suggestionsFor;

    /// <param name="title">What the tab is called.</param>
    /// <param name="session">The project as it is open now, once it is.</param>
    /// <param name="targets">The records to show, each time they or the project change.</param>
    /// <param name="act">Records project actions as one undo step.</param>
    /// <param name="plan">Records as one undo step the actions worked out from the project as the changes asked before leave it.</param>
    /// <param name="icons">Reads icons.</param>
    /// <param name="problems">Shows failures.</param>
    /// <param name="folds">What is folded away, shared with the project's other Traits tabs.</param>
    /// <param name="presets">The user's presets.</param>
    /// <param name="syncsOn">Whether the Outfit view's Sync may turn itself on where women's and men's keywords match; on when null.</param>
    /// <param name="clear">Takes back as one undo step what is worked out from the project; null for a tab that resets no outfits.</param>
    public TraitsTab(string title, Func<Task<ProjectSession>> session, IObservable<TraitsTarget> targets, ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> act,
        ReactiveCommand<Func<ProjectSession, IReadOnlyList<ProjectAction>>, Unit> plan, IconFiles icons, Action<string[]> problems, Folds folds, UserPresets presets,
        Func<bool>? syncsOn = null, ReactiveCommand<Func<ProjectSession, Project, ClearedEdits>, Unit>? clear = null)
    {
        _clear = clear;
        (Title, _session, _act, _plan, _problems) = (title, session, act, plan, problems);
        _record = new RecordFieldsViewModel(ManualAsync, ClearEditsAsync, PropertyUseAsync, RecordsAsync, Named);
        _distribute = new DistributeViewModel(DistributeChoicesAsync, SuggestedPlacesAsync, DistributeAsync, JoinOutfitAsync);
        Traits = new TraitsViewModel(step => act.Run(step), PlanFromStates, icons, _record, new NpcEntriesViewModel(ChangeAsync, Named), _distribute, folds, presets, new OutfitLookups(SuggestedFactsAsync, SexesDifferAsync, syncsOn, clear is null ? null : ResetOutfit, MenWearNothingAsync, SlotPieceAsync));
        Document = new TraitsDocumentViewModel(
            Traits, shown => new EditsViewModel(session, _shownTargets.Select(EditsSource.Of), shown, act, problems), shown => new RulesViewModel(session, _shownTargets, shown, act, problems),
            new FlagStripViewModel(actions => act.Run(actions)));
        var shared = _requests.Requests.Select((target, index) => (Target: target, Number: index + 1)).Publish();
        _subscriptions.Add(shared.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(t =>
        {
            _asked = t.Number;
            ShowWorking();
        }));
        // suggestions can take seconds on records not seen before, so the Traits show without waiting for them
        _subscriptions.Add(shared.Latest((t, cancel) => SelectionAsync(t.Target, cancel))
            .Subscribe(a =>
            {
                _traitsFor = a.Request.Number;
                _left = false;
                if (a.Error is { } error)
                {
                    problems([ProblemText.Of(error)]);
                    // what was picked is not the records shown, which nothing done now is for
                    if (!_shown.SameRecords(a.Request.Target))
                    {
                        ShowRead(new TraitsTarget([]), TraitSelection.None, []);
                    }
                }
                else
                {
                    ShowRead(a.Request.Target, a.Result.Traits, a.Result.Flags);
                }
                ShowWorking();
            }));
        _subscriptions.Add(shared.Latest((t, cancel) => SuggestionsAsync(t.Target, cancel))
            .Subscribe(a =>
            {
                _suggestionsFor = a.Request.Number;
                if (a.Error is { } error)
                {
                    problems([ProblemText.Of(error)]);
                }
                else
                {
                    Traits.ShowSuggestions(a.Result.Records, a.Result.Suggestions);
                }
                ShowWorking();
            }));
        // connected once every subscriber is on, so a target sent on subscribing reaches them all
        _subscriptions.Add(shared.Connect());
        _subscriptions.Add(targets.Subscribe(target =>
        {
            Asked = target;
            _requests.Request(target);
        }));
    }

    /// <summary>The records as the modlist read again has them, shown at once so nothing read of the modlist before stays.</summary>
    public void Move(TraitsTarget target)
    {
        Leave(target);
        Asked = target;
        _requests.Again(target);
    }

    /// <summary>The type and records a tab of their own was opened on, whether or not the modlist has them now; null for the selection's.</summary>
    public (string Kind, IReadOnlyList<FormKey> Records)? Kept { get; init; }

    public string Title { get; }

    /// <summary>The records the tab was last asked to show, which it may not show yet.</summary>
    public TraitsTarget Asked { get; private set; } = new([]);

    /// <summary>Whether the tab is in view; out of view it holds the latest records back until it is. In view until the dock says otherwise.</summary>
    public bool IsShown
    {
        get => _requests.IsShown;
        set => _requests.IsShown = value;
    }

    public TraitsViewModel Traits { get; }

    /// <summary>The tab's records shown as Traits or as the rules touching them.</summary>
    public TraitsDocumentViewModel Document { get; }

    /// <summary>The records the tab shows, each time they change.</summary>
    public IObservable<TraitsTarget> ShownTargets => _shownTargets;

    /// <summary>Whether anything typed is not set on its records yet.</summary>
    public bool HasTyped => !_leaving.IsCompleted || (!_left && Traits.HasTyped);

    /// <summary>Sets what is typed, and waits for what was typed for records shown before.</summary>
    /// <returns>Why any of what is typed was refused, which stays in its field.</returns>
    public async Task<IReadOnlyList<Exception>> SetTypedAsync()
    {
        var refused = _left ? [] : await Traits.SetTypedAsync().ConfigureAwait(true);
        await _leaving.ConfigureAwait(true);
        return refused;
    }

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
        Document.Edits.Dispose();
        Document.Rules.Dispose();
        _shownTargets.Dispose();
        Traits.Dispose();
        _record.Dispose();
        _distribute.Dispose();
    }

    /// <summary>Sets what is typed on the records shown, as the user moves on to others.</summary>
    /// <param name="next">The records picked, which show later.</param>
    public void Leave(TraitsTarget next)
    {
        if (_left || next.SameRecords(_shown))
        {
            return;
        }
        _left = true;
        if (Traits.HasTyped)
        {
            _leaving = SetLeavingAsync(_leaving, _shown.Rows is [var row] ? row.Name : Formats.Format(Formats.TraitsSelection, _shown.Rows.Count));
        }
    }

    private async Task SetLeavingAsync(Task before, string records)
    {
        var refused = await Traits.SetTypedAsync().ConfigureAwait(true);
        if (refused.Count > 0)
        {
            _problems([.. refused.Select(e => Punctuation.Labeled(records, ProblemText.Of(e)))]);
        }
        await before.ConfigureAwait(true);
    }

    private void ShowRead(TraitsTarget target, TraitSelection traits, IReadOnlyList<(FormKey Record, FlagKind Flag)> flags)
    {
        if (!_shown.SameRecords(target))
        {
            Traits.ForgetTyped();
        }
        _shown = target;
        _shownTargets.OnNext(target);
        Document.OffersOutfit = target.Kind?.Signature == "ARMO";
        Traits.SeveralTypes = target.SeveralTypes;
        Traits.Show(traits, target.Rows.Count);
        Document.Flags.Show(flags);
    }

    private void ShowWorking() => Traits.Working = _traitsFor != _asked || _suggestionsFor != _asked;

    // the records' Traits and the flag each carries
    private async Task<(TraitSelection Traits, IReadOnlyList<(FormKey Record, FlagKind Flag)> Flags)> SelectionAsync(TraitsTarget target, CancellationToken cancel)
    {
        if (target is not { Kind: { } kind, Rows.Count: > 0 })
        {
            return (TraitSelection.None, []);
        }
        var session = await _session().ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var records = session.Contexts(kind, target.Rows.Select(r => r.Record));
            var now = session.Now;
            var manual = ManualEdits.State(records, now.Hand, session.Modlist, now.Writers);
            IReadOnlyList<(FormKey, FlagKind)> flags = [.. records.Select(r => (r.FormKey, now.Project.Flags.GetValueOrDefault(r.FormKey)))];
            return (new TraitSelection(
                session.TraitStates(now, records, cancel), session.Patchers.Layouts, records, manual,
                manual.StatRanged ? now.StatRolls(records) : TraitSelection.None.StatRolls,
                manual.Links.Keys.ToDictionary(l => l, l => LinkChoices.Of(LinkTargets.Of(session, l, records))),
                manual.AttachSlotRecords == 0 ? [] : [.. session.Catalog(session.Records.Kind("Keyword")).Records.Where(k => k.Type == "AttachPoint")],
                PropertyForms(session, manual),
                manual.ObjectModRecords == 0 ? [] : session.Records.Kinds,
                EntriesSelections.Of(session, records),
                DistributeStates.Of(session, now, kind, records),
                session.Patchers.Facts,
                kind.Name == Core.Records.PlacedKinds.ObjectReference ? session.Precombined.Of([.. records.Select(r => r.FormKey)]).Count : 0), flags);
        }, cancel).ConfigureAwait(false);
    }

    // whether any record shown gives men and women different meshes
    // whether every record shown puts meshes on its wearer and none on a man, as a woman's model alone does
    private async Task<bool> MenWearNothingAsync(CancellationToken cancel)
    {
        var session = await _session().ConfigureAwait(false);
        if (_shown is not { Kind: { } kind, Rows.Count: > 0 } shown)
        {
            return false;
        }
        return await Task.Run(
            () => session.Contexts(kind, [.. shown.Rows.Select(r => r.Record)]).All(r => Core.Assets.ModelAssets.Worn(session, r) is { Count: > 0 } worn && worn.All(f => f.Sex != MaleFemaleGender.Male)),
            cancel).ConfigureAwait(false);
    }

    private async Task<bool> SexesDifferAsync(CancellationToken cancel)
    {
        var session = await _session().ConfigureAwait(false);
        if (_shown is not { Kind: { } kind } shown)
        {
            return false;
        }
        return await Task.Run(
            () => session.Contexts(kind, [.. shown.Rows.Select(r => r.Record)]).Any(r => Core.Assets.ModelFiles.SexesDiffer(Core.Assets.ModelAssets.Worn(session, r))), cancel)
            .ConfigureAwait(false);
    }

    // the Traits mesh shape suggests for the first record shown, when every record shown is built from the same meshes; nothing where it is not measured
    private async Task<string?> SlotPieceAsync(CancellationToken cancel)
    {
        var session = await _session().ConfigureAwait(false);
        if (_shown is not { Kind: { } kind, Rows.Count: > 0 } shown)
        {
            return null;
        }
        var game = session.Modlist.Release.ToCategory();
        return await Task.Run(
            () => session.Contexts(kind, [.. shown.Rows.Select(r => r.Record)]).Select(r => SlotPieces.Of(game, r.BipedSlots)).Distinct().ToList() is [var one] ? one : null,
            cancel).ConfigureAwait(false);
    }

    private async Task<IReadOnlyDictionary<string, string>?> SuggestedFactsAsync(MaleFemaleGender sex, CancellationToken cancel)
    {
        var session = await _session().ConfigureAwait(false);
        if (_shown is not { Kind: { } kind, Rows: [var first, ..] } shown)
        {
            return null;
        }
        var saying = session.Patchers.Facts.Entries.SelectMany(e => e.Traits).ToHashSet(StringComparer.Ordinal);
        List<SessionRecipe> outfitting = [.. session.Patchers.Recipes.Where(r => r.Recipe.Traits.Overlaps(saying))];
        if (outfitting.Count == 0)
        {
            return null;
        }
        return await Task.Run(() =>
        {
            List<RecordSummary> summaries = [.. shown.Rows.Select(r => r.Record)];
            var stacks = summaries.Count > 1 ? SameMeshes.Stacks(session.Records, kind, summaries, textures: false) : null;
            if (stacks is not null && (stacks.Count != 1 || stacks[0].Count != summaries.Count))
            {
                return null;
            }
            var records = session.Contexts(kind, [first.Record]);
            var run = session.RunRecipes(records, new SuggestionAsk(outfitting, Running: true, Sex: sex), cancel);
            return (IReadOnlyDictionary<string, string>)run.Suggestions.GroupBy(s => s.Trait.QualifiedName, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => string.Join('\n', g.Select(s => s.Reason).Distinct(StringComparer.Ordinal)), StringComparer.Ordinal);
        }, cancel).ConfigureAwait(false);
    }

    // from the Traits of the records shown as the change finds them, which the Traits shown may not show yet
    private void PlanFromStates(Func<IReadOnlyDictionary<string, TraitState>, IReadOnlyList<ProjectAction>> plan)
    {
        if (_shown is not { Kind: { } kind } shown)
        {
            return;
        }
        _plan.Run(session => plan(session.TraitStates(session.Contexts(kind, shown.Rows.Select(r => r.Record)))
            .ToDictionary(s => s.Trait.QualifiedName, StringComparer.Ordinal)));
    }

    private static Func<FormKey, string> PropertyForms(ProjectSession session, ManualState manual) =>
        FormNames.Of(session, manual.ObjectModProperties.Keys.Select(p => p.Form).OfType<FormKey>().Distinct());

    // the tab lists one record type, so its mods are all of that type
    private async Task<ObjectModPropertyUse> PropertyUseAsync(string name)
    {
        var session = await _session().ConfigureAwait(false);
        return _shown.Kind is { } kind ? await Task.Run(() => session.Records.ObjectModPropertyUse(kind.Name, name)).ConfigureAwait(false) : ObjectModPropertyUse.None;
    }

    private async Task<IReadOnlyList<RecordSummary>> RecordsAsync(RecordKind kind)
    {
        var session = await _session().ConfigureAwait(false);
        return await Task.Run(() => session.Catalog(kind).Records).ConfigureAwait(false);
    }

    // a link holding one type offers that type's records; a base object offers the types the records' current bases are
    private async Task<(IReadOnlyList<FormKey> Records, IReadOnlyList<SuggestionState> Suggestions)> SuggestionsAsync(TraitsTarget target, CancellationToken cancel)
    {
        if (target is not { Kind: { } kind, Rows.Count: > 0 })
        {
            return ([], []);
        }
        var session = await _session().ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var records = session.Contexts(kind, target.Rows.Select(r => r.Record));
            return ((IReadOnlyList<FormKey>)[.. records.Select(r => r.FormKey)], session.Suggest(records, cancel));
        }, cancel).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<(DistributePick Pick, string Label)>> DistributeChoicesAsync(string recordType, Core.Projects.DistributionPlace place)
    {
        var session = await _session().ConfigureAwait(false);
        return await Task.Run(() => DistributeChoices.Of(session, session.Records.Kind(recordType), place)).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<DistributeSuggestion>> SuggestedPlacesAsync(string recordType, IReadOnlyList<FormKey> records)
    {
        var session = await _session().ConfigureAwait(false);
        return await Task.Run(() => DistributeSuggestions.Of(session, session.Records.Kind(recordType), records)).ConfigureAwait(false);
    }

    // worked out from the project's own rules as they stand when the change is made
    private async Task DistributeAsync(Func<IReadOnlyList<Contract.Rules.Rule>, IReadOnlyList<ProjectAction>> change)
    {
        var session = await _session().ConfigureAwait(true);
        var actions = change(session.Replay.Rules);
        if (actions.Count > 0)
        {
            await _act.Execute(actions);
        }
    }

    private async Task JoinOutfitAsync(FormKey worn, FormKey outfit)
    {
        var session = await _session().ConfigureAwait(true);
        var actions = await Task.Run(() =>
            {
                var (outfits, lists) = (session.Records.Kind("Outfit"), session.Records.Kind("LeveledItem"));
                IRecordContext? Context(RecordKind kind, FormKey form) => session.Catalog(kind).Find(form) is { } found ? session.Contexts(kind, [found]).SingleOrDefault() : null;
                WornOutfit Read(FormKey form) =>
                    Context(outfits, form) is { } context ? new(form, context.EditorId ?? "", [.. (context.Items ?? []).Select(i => i.Item)]) : new(form, "", []);
                var made = session.Project.Layers.SelectMany(l => l.Created).ToLookup(c => c.EditorId, c => c.Record, StringComparer.Ordinal);
                return OutfitJoin.Plan(session.Project, session.Modlist.Release, Read(worn), Read(outfit), id => made[id].Cast<FormKey?>().FirstOrDefault(),
                    form => Context(lists, form)?.Flag(Contract.Edits.RecordFlagKind.UseAll) == true);
            })
            .ConfigureAwait(true);
        await _act.Execute(actions);
    }

    private Task<ManualEditStep> ManualAsync(ManualChange change) => ChangeAsync((r, p, _, m, w) => change(r, p, m, w));

    private async Task<ManualEditStep> ChangeAsync(EntriesChange change)
    {
        if (_shown is not { Kind: { } kind } shown)
        {
            return new ManualEditStep([], []);
        }
        var session = await _session().ConfigureAwait(true);
        var step = await Task.Run(() =>
            {
                var now = session.Now;
                return change(session.Contexts(kind, shown.Rows.Select(r => r.Record)), now.Hand, now.Baseline, session.Modlist, now.Writers);
            })
            .ConfigureAwait(true);
        if (step.Actions.Count > 0)
        {
            await _act.Execute(step.Actions);
        }
        return step;
    }

    private void ResetOutfit(IReadOnlySet<string> traits)
    {
        if (_shown is { Kind: { } kind } shown)
        {
            _clear!.Run((session, project) => OutfitReset.Of(session, project, session.Contexts(kind, shown.Rows.Select(r => r.Record)), traits));
        }
    }

    private string Named(FormKey record) => _shown.Rows.FirstOrDefault(r => r.Record.FormKey == record)?.Name ?? record.ToString();

    private async Task ClearEditsAsync()
    {
        var session = await _session().ConfigureAwait(true);
        await _act.Execute(ManualEdits.Clear(session.Hand, _shown.Rows.Select(r => r.Record.FormKey).ToHashSet()));
    }
}
