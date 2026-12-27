// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Patching;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A Trait for the selected records: on all, some or none of them.</summary>
internal sealed class TraitRowViewModel : ReactiveObject
{
    private TraitState _state;

    // the tip and the state it was worked out for
    private (TraitState For, int Selected, string? Text)? _tip;

    /// <param name="state">The Trait and where it is applied.</param>
    /// <param name="plan">Records the toggle as the change finds the Trait.</param>
    public TraitRowViewModel(TraitState state, PlanOnStates plan)
    {
        _state = state;
        var name = state.Trait.QualifiedName;
        Toggle = ReactiveCommand.Create(
            () => plan(now => now.GetValueOrDefault(name)?.Toggle() is { } toggle ? [toggle] : []), this.WhenAnyValue(r => r.State).Select(s => s.Toggle() is not null));
    }

    /// <summary>The Trait and where it is applied; updated in place while the selection shows the same Traits.</summary>
    public TraitState State
    {
        get => _state;
        set
        {
            if (_state.SameAs(value))
            {
                _state = value;
                return;
            }
            this.RaiseAndSetIfChanged(ref _state, value);
            this.RaisePropertyChanged(nameof(IsChecked));
            this.RaisePropertyChanged(nameof(IsPartial));
            this.RaisePropertyChanged(nameof(IsSet));
            this.RaisePropertyChanged(nameof(IsOwn));
            this.RaisePropertyChanged(nameof(UsedOn));
            this.RaisePropertyChanged(nameof(Count));
            this.RaisePropertyChanged(nameof(Tip));
        }
    }

    /// <summary>How many records are selected, whether or not it applies to them.</summary>
    public int Selected
    {
        get;
        set
        {
            if (field != value)
            {
                this.RaiseAndSetIfChanged(ref field, value);
                this.RaisePropertyChanged(nameof(Count));
                this.RaisePropertyChanged(nameof(Tip));
            }
        }
    }

    /// <summary>How many of the selected records have what it gives, such as <c>3 of 8</c>; null when none or all do.</summary>
    public string? Count => TraitTips.Count(State, Selected);

    /// <summary>What suggests it for the selected records; null when nothing does.</summary>
    public SuggestionViewModel? Suggestion
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The record types the load order uses it on, when that is worth showing.</summary>
    public IReadOnlySet<string>? UsedOn => State.UsedOn;

    public string DisplayName => State.Trait.Trait.Info.DisplayName;

    public string? Description => State.Trait.Trait.Info.Description;

    /// <summary>Says which mod it needs that is not installed; null when it needs none.</summary>
    public string? Missing => TraitTips.Missing(State);

    /// <summary>Whether a heading above it already says its mod is missing, so it does not repeat it.</summary>
    public bool MissingAbove
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(ShowsMissing));
            this.RaisePropertyChanged(nameof(MissingUnderHeading));
        }
    }

    /// <summary>Whether it marks itself as needing a missing mod.</summary>
    public bool ShowsMissing => Missing is not null && !MissingAbove;

    /// <summary>Whether only a heading above it marks its missing mod.</summary>
    public bool MissingUnderHeading => Missing is not null && MissingAbove;

    /// <summary>The mod it needs that is not installed, its description, how many of the selected records it fits when not all, the runtime rules that give it to the records in game, then why it cannot be unchecked.</summary>
    public string? Tip => _tip is { } known && ReferenceEquals(known.For, State) && known.Selected == Selected ? known.Text : (_tip = (State, Selected, TraitTips.Of(State, Selected))).Value.Text;

    /// <summary>True when all the selected records it applies to have what it gives, null when some do.</summary>
    public bool? IsChecked => State.PresentOnAll ? true : State.PresentOnNone ? false : null;

    /// <summary>Whether only some of the selected records it applies to have what it gives.</summary>
    public bool IsPartial => IsChecked is null;

    /// <summary>Whether any of the selected records it applies to have what it gives.</summary>
    public bool IsSet => !State.PresentOnNone;

    /// <summary>Whether the project applied it to any of the selected records.</summary>
    public bool IsOwn => State.Applied > 0;

    public ReactiveCommand<Unit, Unit> Toggle { get; }

    /// <summary>Whether the search matches its name, description, or the patcher, category and section it is grouped under.</summary>
    public bool Matches(string search) =>
        DisplayName.Contains(search, StringComparison.CurrentCultureIgnoreCase)
        || State.Trait.Patcher.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)
        || (Description?.Contains(search, StringComparison.CurrentCultureIgnoreCase) ?? false)
        || (State.Trait.Trait.Info.Category?.Contains(search, StringComparison.CurrentCultureIgnoreCase) ?? false)
        || (State.Trait.Trait.Info.Section?.Contains(search, StringComparison.CurrentCultureIgnoreCase) ?? false);
}
