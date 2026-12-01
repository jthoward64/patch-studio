// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Ways a Traits tab shows its records.</summary>
internal enum TraitsDocumentView
{
    /// <summary>The Traits and suggestions.</summary>
    Traits,

    /// <summary>The records' Edits.</summary>
    Edits,

    /// <summary>The rules touching the records.</summary>
    Rules,

    /// <summary>The records as outfits, asked fact by fact.</summary>
    Outfit,
}

/// <summary>A Traits tab's records, shown one of several ways; each tab keeps its own.</summary>
internal sealed class TraitsDocumentViewModel : ReactiveObject
{
    /// <param name="traits">The Traits view.</param>
    /// <param name="edits">Makes the Edits view, told whether it is in sight.</param>
    /// <param name="rules">Makes the Rules view, told whether it is in sight.</param>
    /// <param name="flags">The records' flags.</param>
    public TraitsDocumentViewModel(TraitsViewModel traits, Func<IObservable<bool>, EditsViewModel> edits, Func<IObservable<bool>, RulesViewModel> rules, FlagStripViewModel flags)
    {
        (Traits, Flags) = (traits, flags);
        Edits = edits(this.WhenAnyValue(d => d.View).Select(v => v == TraitsDocumentView.Edits));
        Rules = rules(this.WhenAnyValue(d => d.View).Select(v => v == TraitsDocumentView.Rules));
        this.WhenAnyValue(d => d.View).Subscribe(v => traits.Outfit.IsShown = v == TraitsDocumentView.Outfit);
        // shown first, so the section is drawn to be scrolled to
        Edits.TraitAsked.Subscribe(trait =>
        {
            View = TraitsDocumentView.Traits;
            Traits.Reveal(trait);
        });
    }

    public TraitsViewModel Traits { get; }

    public EditsViewModel Edits { get; }

    public RulesViewModel Rules { get; }

    public FlagStripViewModel Flags { get; }

    public TraitsDocumentView View
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(ShowsTraits));
            this.RaisePropertyChanged(nameof(ShowsEdits));
            this.RaisePropertyChanged(nameof(ShowsRules));
            this.RaisePropertyChanged(nameof(ShowsOutfit));
        }
    }

    /// <summary>Whether the Traits view is the one shown; setting it shows it.</summary>
    public bool ShowsTraits
    {
        get => View == TraitsDocumentView.Traits;
        set => View = value ? TraitsDocumentView.Traits : View;
    }

    /// <summary>Whether the Edits view is the one shown; setting it shows it.</summary>
    public bool ShowsEdits
    {
        get => View == TraitsDocumentView.Edits;
        set => View = value ? TraitsDocumentView.Edits : View;
    }

    /// <summary>Whether the Rules view is the one shown; setting it shows it.</summary>
    public bool ShowsRules
    {
        get => View == TraitsDocumentView.Rules;
        set => View = value ? TraitsDocumentView.Rules : View;
    }

    /// <summary>Whether the records shown are armor, which alone the Outfit view asks about; once they are not, the Traits view takes its place.</summary>
    public bool OffersOutfit
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (!value && View == TraitsDocumentView.Outfit)
            {
                View = TraitsDocumentView.Traits;
            }
        }
    }

    /// <summary>Whether the Outfit view is the one shown; setting it shows it.</summary>
    public bool ShowsOutfit
    {
        get => View == TraitsDocumentView.Outfit;
        set => View = value ? TraitsDocumentView.Outfit : View;
    }
}
