// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records.Sets;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Proposals;

/// <summary>A card's complete outfit or one of its lighter ones: whether it is taken and as which editor ID.</summary>
/// <param name="kind">What it leaves off; null for the complete outfit.</param>
internal sealed class OutfitVariantViewModel(LighterOutfit? kind) : ReactiveObject
{
    private bool _named;
    private bool _levelled;

    public LighterOutfit? Kind => kind;

    public string Label => kind switch
    {
        LighterOutfit.WithoutHead => Strings.CreateOutfitsWithoutHead,
        LighterOutfit.WithoutHeadAndArms => Strings.CreateOutfitsWithoutHeadAndArms,
        _ => Strings.CreateOutfitsComplete,
    };

    /// <summary>Its pieces; empty when the chosen pieces leave no such outfit.</summary>
    public IReadOnlySet<FormKey> Pieces
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Offered));
            if (!Offered)
            {
                Take = false;
            }
        }
    } = new HashSet<FormKey>();

    /// <summary>The pieces' names.</summary>
    public string Shown
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>Whether the chosen pieces make this outfit.</summary>
    public bool Offered => Pieces.Count > 0;

    public bool Take
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string EditorId
    {
        get;
        set
        {
            _named = true;
            this.RaiseAndSetIfChanged(ref field, value);
        }
    } = "";

    /// <summary>The level it is picked from when joined with the other outfits taken.</summary>
    public string Level
    {
        get;
        set
        {
            _levelled = true;
            this.RaiseAndSetIfChanged(ref field, value);
        }
    } = "1";

    /// <summary>Why it cannot be made as it stands; null when it can or is not taken.</summary>
    public string? Problem
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gives the level proposed, unless the user has given one.</summary>
    public void ProposeLevel(short level)
    {
        if (!_levelled)
        {
            Level = level.ToString(System.Globalization.CultureInfo.CurrentCulture);
            _levelled = false;
        }
    }

    /// <summary>Gives the editor ID proposed, unless the user has given one.</summary>
    public void Propose(string editorId)
    {
        if (!_named)
        {
            EditorId = editorId;
            _named = false;
        }
    }
}
