// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Layout;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Previews;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>
/// Brings a patcher's node view models in line with the selection, each value taken from the selection's Trait states;
/// nodes are kept in <paramref name="cache"/> by path and updated in place, and a choice's content is made only for the chosen branch.
/// </summary>
/// <param name="patcher">The patcher laid out.</param>
/// <param name="cache">The patcher's nodes, kept across selections.</param>
/// <param name="states">The selection's Trait states, by qualified name; a Trait without one applies to none of the records.</param>
/// <param name="records">The selected records, for sidecars.</param>
/// <param name="plan">Records as one undo step the actions worked out from the records' Trait states, by qualified name, as the change finds them.</param>
/// <param name="row">A Trait's row, kept across selections.</param>
/// <param name="traitIcon">A Trait's icon.</param>
/// <param name="branchIcon">A choice branch's icon, by its path.</param>
/// <param name="chosen">The branch the user last chose for each choice, by its path; kept across selections.</param>
/// <param name="tips">Spells out the short group names in node names.</param>
/// <param name="suggested">What is suggested for the records, by qualified name, shown under selects and lists.</param>
/// <param name="folds">What is folded away, by node path.</param>
internal sealed class TraitNodeBuilder(
    PatcherManifest patcher,
    TraitLayoutCache cache,
    IReadOnlyDictionary<string, TraitState> states,
    IReadOnlyList<IRecordContext> records,
    PlanOnStates plan,
    Func<TraitState, TraitRowViewModel> row,
    Func<SessionTrait, IconViewModel?> traitIcon,
    Func<string, PreviewIcon, IconViewModel> branchIcon,
    IDictionary<string, string> chosen,
    GroupTips tips,
    IReadOnlyDictionary<string, SuggestionViewModel> suggested,
    Folds folds)
{
    private List<TraitState> _unlisted = [];

    /// <returns>Null when none of its Traits apply to the records.</returns>
    public TraitNodeViewModel? Build(TraitNode layout)
    {
        var listed = Traits(layout);
        _unlisted = [.. states.Values.Where(s => s.Trait.Patcher.Id == patcher.Id && !s.PresentOnNone && !listed.Contains(s.Trait.QualifiedName))];
        cache.Layout.Missing = Missing(layout);
        var root = Build(layout, patcher.Id, true, false, cache.Layout.Missing is not null);
        return root is null || HasCard(layout) ? root : Node(patcher.Id + "#card", null, () => new TraitCardViewModel(null)).Update([root]);
    }

    private static bool HasCard(TraitNode node) => node switch
    {
        TraitSection section => section.Card || section.Children.Any(HasCard),
        TraitSelect { Refinement: { } refinement } => HasCard(refinement),
        TraitChoice choice => choice.Branches.Any(b => HasCard(b.Content)),
        _ => false,
    };

    // nested: under a named section or a choice; covered: a heading above already says the mod its Traits need is missing
    private TraitNodeViewModel? Build(TraitNode node, string path, bool enabled, bool nested, bool covered) => node switch
    {
        TraitSection section => Section(section, path, enabled, nested, covered),
        TraitCheckboxes checkboxes => Checks(checkboxes, checkboxes.Traits, false, path, nested, covered),
        TraitRadios radios => Checks(radios, radios.Traits, true, path, nested, covered),
        TraitList list => List(list, path, covered),
        TraitField field => Field(field, path, covered),
        TraitSelect select => Select(select, path, enabled, covered),
        TraitPair pair => Pair(pair, path, enabled, covered),
        TraitChoice choice => Choice(choice, path, enabled, covered),
    };

    private TraitSectionViewModel? Section(TraitSection section, string path, bool enabled, bool nested, bool covered)
    {
        var missing = covered || section.Name is null ? null : Missing(section);
        var children = section.Children.Select((c, i) => Build(c, $"{path}/{i}", enabled, nested || section.Name is not null, covered || missing is not null))
            .OfType<TraitNodeViewModel>().ToList();
        if (children.Count == 0)
        {
            return null;
        }
        var node = section.Card ? Node(path, section, () => new TraitCardViewModel(section.Name)).Update(children)
            : children.Any(c => c is TraitCardViewModel or TraitBandViewModel) ? Node(path, section, () => new TraitBandViewModel(section.Name)).Update(children)
            : Node(path, section, () => new TraitSectionViewModel(section.Name)).Update(children);
        node.Missing = missing;
        node.Fold = folds.Of(path, !section.Collapsed);
        node.SharesRowWithNext = section.SharesRowWithNext;
        return node;
    }

    private TraitChecksViewModel? Checks(TraitNode checks, IReadOnlyList<string> traits, bool radio, string path, bool nested, bool covered)
    {
        var missing = covered || checks.Name is null ? null : Missing(checks);
        var rows = Rows(traits, covered || missing is not null);
        if (rows.Count == 0)
        {
            return null;
        }
        var node = Node(path, checks, () => new TraitChecksViewModel(checks.Name, radio, nested)).Update(rows);
        node.Missing = missing;
        return node;
    }

    private TraitNodeViewModel? Select(TraitSelect select, string path, bool enabled, bool covered)
    {
        var fitting = Fitting(select.Traits);
        TraitState?[] taken = [.. fitting, Other(fitting)];
        string[] names = [.. taken.OfType<TraitState>().Select(s => s.Trait.QualifiedName)];
        TraitSidecarViewModel? sidecar = null;
        if (select.Sidecar is { } side)
        {
            sidecar = new(side.Label, side.Description, () =>
            {
                if (TraitSidecars.Pick(side, records) is { } pick)
                {
                    ApplyNow(QualifiedNames.Of(patcher.Id, pick));
                }
            });
        }
        return Select(select, path, enabled, covered, key => plan(now => key is not null ? Applying(now, key) : [.. Remove(names.Select(now.GetValueOrDefault))]), sidecar, locked: Locked(taken));
    }

    // pick: called with the qualified name of the Trait picked, or null for none; label: what an option shows, its Trait's name when null
    private TraitNodeViewModel? Select(
        TraitSelect select, string path, bool enabled, bool covered, Action<string?> pick, TraitSidecarViewModel? sidecar, Func<TraitState, string>? label = null, bool locked = false)
    {
        var options = Fitting(select.Traits);
        var on = options.FirstOrDefault(s => s.PresentOnAll);
        var mixed = on is null && options.Any(s => !s.PresentOnNone);
        var other = on is null && !mixed ? Other(options) : null;
        var refinement = select.Refinement is { } r ? Build(r, path + "/r", enabled && on is null && !mixed && other is null, true, covered) : null;
        if (options.Count == 0)
        {
            var alone = select.Toggles is { } t ? Checks(select, t, false, path + "/t", true, covered) : null;
            return (alone, refinement) switch
            {
                (null, var only) => only,
                (var only, null) => only,
                var (checks, refined) => Node(path + "/s", null, () => new TraitSectionViewModel(null)).Update([checks, refined]),
            };
        }
        var entries = new List<TraitOptionViewModel> { TraitOptionViewModel.None(locked) };
        entries.AddRange(select.Sections.SelectMany(section => Fitting(section.Traits).Select(s => Entry(s, section.Name, label?.Invoke(s)))));
        var value = on is not null ? entries.First(e => e.Key == on.Trait.QualifiedName)
            : mixed ? Add(entries, new TraitOptionViewModel(null, Strings.TraitsMixed, enabled: false, tip: Counts(options)))
            : other is not null ? Add(entries, new TraitOptionViewModel(null, Formats.Format(Formats.TraitsOther, other.Trait.Trait.Info.DisplayName), enabled: false))
            : entries[0];
        var node = Node(path, select, () => new TraitSelectViewModel(select.Name));
        node.Dropdown.Update(entries, value, e => pick(e.Key), enabled, sidecar, (on ?? other) is { } held ? held.Applied > 0 : options.Any(o => o.Applied > 0));
        node.Suggested.Show([.. options.Select(o => o.Trait.QualifiedName)], suggested);
        return node.Update(Rows(select.Toggles ?? [], covered), refinement, Warning(select.WarnOnReplace, options));
    }

    private TraitFieldViewModel? Field(TraitField field, string path, bool covered)
    {
        if (State(field.Trait) is not { Trait.Trait: IValueTrait } state)
        {
            return null;
        }
        var made = Row(state, covered);
        return Node(path, field, () => new TraitFieldViewModel(field.Name, made, plan)).Update(made);
    }

    // the Traits some of the records have as chips, the rest to add
    private TraitListViewModel? List(TraitList list, string path, bool covered)
    {
        var options = Fitting(list.Traits);
        if (options.Count == 0)
        {
            return null;
        }
        var node = Node(path, list, () => new TraitListViewModel(list.Name));
        node.Suggested.Show([.. options.Select(o => o.Trait.QualifiedName)], suggested);
        return node.Update(
            [.. options.Where(s => !s.PresentOnNone).Select(s => Row(s, covered))],
            [.. options.Where(s => s.PresentOnNone).Select(Entry)],
            ApplyNow,
            Warning(list.WarnOnReplace, options));
    }

    // what the records' plugins gave that the project has taken away
    private static string? Warning(bool warns, IEnumerable<TraitState> options) =>
        warns && options.Where(s => s.Replaced).Select(s => s.Trait.Trait.Info.DisplayName).ToList() is { Count: > 0 } replaced
            ? Formats.Format(Formats.TraitsReplaces, Punctuation.List(replaced))
            : null;

    // how many records have each of the options any have, a line each
    private string Counts(IEnumerable<TraitState> options) =>
        string.Join('\n', options.Where(s => !s.PresentOnNone).Select(s => Formats.Format(Formats.TraitsCountOf, s.Trait.Trait.Info.DisplayName, s.Present, records.Count)));

    // a Trait of the options' exclusive group the records have and the patcher's layout lists nowhere
    private TraitState? Other(List<TraitState> options) =>
        options.FirstOrDefault()?.Trait.Trait.Info.ExclusiveGroup is { } group ? _unlisted.FirstOrDefault(s => s.Trait.Trait.Info.ExclusiveGroup == group) : null;

    private TraitSectionViewModel? Pair(TraitPair pair, string path, bool enabled, bool covered)
    {
        // a pick or swap can come before the pair shows the last one, so each plans from the slots the change finds
        void Act(Func<TraitPairState, IReadOnlyList<ProjectAction>> change) =>
            plan(now => change(new TraitPairState(pair, name => now.GetValueOrDefault(QualifiedNames.Of(patcher.Id, name)))));
        string? Named(TraitSelect select, string? key) => key is null ? null : select.Traits.First(t => QualifiedNames.Of(patcher.Id, t) == key);
        var held = new TraitPairState(pair, State);
        if (Select(pair.First, path + "/1", enabled, covered, key => Act(now => now.PickFirst(Named(pair.First, key))), null) is not { } first)
        {
            return null;
        }
        // the second slot's options read as the first's do
        var shown = pair.Options.Where(o => State(o.FirstSlot) is not null)
            .ToDictionary(o => QualifiedNames.Of(patcher.Id, o.SecondSlot), o => State(o.FirstSlot)!.Trait.Trait.Info.DisplayName, StringComparer.Ordinal);
        var swap = new TraitSidecarViewModel(Strings.TraitsSwap, Strings.TraitsSwapTip, () => Act(now => now.Swap()), enabled && held.CanSwap);
        var second = Select(
            pair.Second, path + "/2", enabled && held.HasFirst, covered, key => Act(now => now.PickSecond(Named(pair.Second, key))), swap,
            s => shown.GetValueOrDefault(s.Trait.QualifiedName) ?? s.Trait.Trait.Info.DisplayName);
        return Node(path, pair, () => new TraitSectionViewModel(null)).Update(second is null ? [first] : [first, second]);
    }

    private TraitChoiceViewModel? Choice(TraitChoice choice, string path, bool enabled, bool covered)
    {
        var shown = new List<TraitBranch>();
        var holders = new List<(string Name, bool Own)>();
        foreach (var branch in choice.Branches)
        {
            var traits = Traits(branch.Content);
            if (!traits.Any(states.ContainsKey))
            {
                continue;
            }
            shown.Add(branch);
            if (traits.Any(t => states.GetValueOrDefault(t) is { PresentOnNone: false }))
            {
                holders.Add((branch.Name, traits.Any(t => states.GetValueOrDefault(t) is { Applied: > 0 })));
            }
        }
        if (shown.Count == 0)
        {
            return null;
        }
        // what the records have sits under several branches: the one last chosen, else the one the choice's own sidecar picks for them, else the first
        var last = chosen.TryGetValue(path, out var remembered) && shown.Any(b => b.Name == remembered) ? remembered : null;
        var fitting = holders.Count > 1 && choice.Sidecar is { } guess ? TraitSidecars.Pick(guess, records) : null;
        var (holding, own) = new[] { last, fitting }.OfType<string>().SelectMany(n => holders.Where(h => h.Name == n)).Concat(holders).FirstOrDefault();
        var options = new List<TraitOptionViewModel> { TraitOptionViewModel.None(Locked(Traits(choice).Select(states.GetValueOrDefault))) };
        options.AddRange(shown.Select(b => new TraitOptionViewModel(b.Name, b.Name, b.Icon is { } icon ? () => branchIcon($"{path}/{b.Name}", icon) : null)));
        TraitNodeViewModel? Content(string name) =>
            shown.FirstOrDefault(b => b.Name == name) is { } branch ? Build(branch.Content, $"{path}/{name}", enabled, true, covered) : null;
        // none takes off what the records have under the choice
        void Choose(string? name)
        {
            if (name is not null)
            {
                chosen[path] = name;
                return;
            }
            chosen.Remove(path);
            var under = Traits(choice);
            plan(now => [.. Remove(under.Select(now.GetValueOrDefault))]);
        }
        Func<Action<string>, TraitSidecarViewModel>? sidecar = null;
        if (choice.Sidecar is { } side)
        {
            sidecar = pick => new TraitSidecarViewModel(side.Label, side.Description, () =>
            {
                if (TraitSidecars.Pick(side, records) is { } branch)
                {
                    pick(branch);
                }
            });
        }
        return Node(path, choice, () => new TraitChoiceViewModel(choice.Name)).Update(options, holding ?? last, Content, Choose, sidecar, own);
    }

    private List<TraitRowViewModel> Rows(IEnumerable<string> traits, bool covered) => [.. Fitting(traits).Select(s => Row(s, covered))];

    private TraitRowViewModel Row(TraitState state, bool covered)
    {
        var made = row(state);
        made.MissingAbove = covered;
        return made;
    }

    // one line per mod, when every Trait under the node that applies to the records needs one that is not installed
    private string? Missing(TraitNode node)
    {
        var applying = Traits(node).Select(states.GetValueOrDefault).OfType<TraitState>().ToList();
        return applying.Count > 0 && applying.All(s => s.Trait.Trait.Info.Missing is not null)
            ? string.Join('\n', applying.Select(s => s.Trait.Trait.Info.Missing).Distinct(StringComparer.Ordinal).Select(m => Formats.Format(Formats.TraitsMissing, m)))
            : null;
    }

    private IReadOnlySet<string> Traits(TraitNode node) =>
        cache.Traits(node, n => TraitLayouts.Traits(n).Select(t => QualifiedNames.Of(patcher.Id, t)).ToHashSet(StringComparer.Ordinal));

    private TraitState? State(string name) => states.GetValueOrDefault(QualifiedNames.Of(patcher.Id, name));

    // the Traits that apply, best fitting the records first, in the layout's order within each fit
    private List<TraitState> Fitting(IEnumerable<string> traits) => [.. traits.Select(State).OfType<TraitState>().OrderBy(s => s.Fit)];

    private TraitOptionViewModel Entry(TraitState state) => Entry(state, null);

    private TraitOptionViewModel Entry(TraitState state, string? section, string? label = null) =>
        new(state.Trait.QualifiedName, label ?? state.Trait.Trait.Info.DisplayName, state.Trait.Trait.Info.Icon is null ? null : () => traitIcon(state.Trait),
            usedOn: state.UsedOn, tip: TraitTips.Of(state, records.Count), section: section, count: TraitTips.Count(state, records.Count));

    // after the entry for none, before any section
    private static TraitOptionViewModel Add(List<TraitOptionViewModel> entries, TraitOptionViewModel entry)
    {
        entries.Insert(1, entry);
        return entry;
    }

    private static ApplyTrait Apply(TraitState state) => new(state.Trait.QualifiedName, state.Records);

    // nothing when the Trait no longer applies to any of the records
    private static IReadOnlyList<ProjectAction> Applying(IReadOnlyDictionary<string, TraitState> now, string name) => now.TryGetValue(name, out var state) ? [Apply(state)] : [];

    private void ApplyNow(string name) => plan(now => Applying(now, name));

    // whether the records have any of the Traits and none can be taken off
    private static bool Locked(IEnumerable<TraitState?> options) =>
        options.OfType<TraitState>().Where(s => !s.PresentOnNone).ToList() is { Count: > 0 } held && !held.Exists(s => s.CanRemove);

    private static IEnumerable<ProjectAction> Remove(IEnumerable<TraitState?> options) =>
        options.OfType<TraitState>().Where(s => s.CanRemove).Select(s => new RemoveTrait(s.Trait.QualifiedName, s.Records));

    private T Node<T>(string path, TraitNode? layout, Func<T> make)
        where T : TraitNodeViewModel => cache.Node(path, () =>
        {
            var node = make();
            node.Tip = tips.Of(node.Name);
            node.Help = layout?.Help;
            return node;
        });
}
