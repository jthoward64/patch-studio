// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Sets;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Proposals;

/// <summary>A proposed outfit: the alternatives ticked for each role, how its helmet is worn, then the complete outfit and its lighter ones, each taken or left.</summary>
internal sealed class OutfitCardViewModel : ReactiveObject, IDisposable
{
    private readonly OutfitProposal _proposal;
    private readonly IReadOnlyDictionary<FormKey, RecordSummary> _pieces;
    private readonly string _prefix;
    private readonly Func<IReadOnlySet<FormKey>, short> _level;
    private readonly IDisposable _choices;

    /// <param name="proposal">The proposal.</param>
    /// <param name="pieces">Every piece the proposal offers, and the armor proposed from.</param>
    /// <param name="prefix">The project's outfit prefix.</param>
    /// <param name="take">Whether its complete outfit starts taken.</param>
    /// <param name="level">The level pieces are handed out from.</param>
    public OutfitCardViewModel(OutfitProposal proposal, IReadOnlyDictionary<FormKey, RecordSummary> pieces, string prefix, bool take, Func<IReadOnlySet<FormKey>, short> level)
    {
        (_proposal, _pieces, _prefix, _level) = (proposal, pieces, prefix, level);
        Roles = [.. proposal.Roles.Select((r, i) => new OutfitRoleViewModel(r, i == 0, Head(r), Shown))];
        Variants = [new(null), .. Enum.GetValues<LighterOutfit>().Select(k => new OutfitVariantViewModel(k))];
        Previewed = Variants[0];
        Choose();
        Variants[0].Take = take;
        _choices = Roles.Select(r => r.Ticks).Merge().Skip(Roles.Sum(r => r.Choices.Count))
            .Merge(this.WhenAnyValue(x => x.Helmet).Skip(1).Select(_ => System.Reactive.Unit.Default))
            .Subscribe(_ => Choose());
    }

    /// <summary>The armor proposed from.</summary>
    public string Title => Label(_proposal.Seed);

    public FormKey Seed => _proposal.Seed;

    /// <summary>Whether a role is filled from the mod's other pieces.</summary>
    public bool Mixed => _proposal.Mixed;

    public IReadOnlyList<OutfitRoleViewModel> Roles { get; }

    /// <summary>Whether a role is worn only on the head, so how the helmet is worn is asked.</summary>
    public bool HasHelmet => Roles.Any(r => r.Head);

    public HelmetWear Helmet
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HelmetPicked));
            this.RaisePropertyChanged(nameof(Sometimes));
        }
    } = HelmetWear.Sometimes;

    public HelmetChoice HelmetPicked
    {
        get => HelmetChoice.All.First(c => c.Wear == Helmet);
        set => Helmet = value?.Wear ?? HelmetWear.Sometimes;
    }

    /// <summary>Whether the helmet is worn by a chance, which is asked.</summary>
    public bool Sometimes => Helmet == HelmetWear.Sometimes;

    /// <summary>The chance in percent that the helmet is not worn, when it is worn sometimes.</summary>
    public string Chance
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "50";

    /// <summary>Why the card's outfits cannot be made as they stand; null when they can.</summary>
    public string? Problem
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The complete outfit, then those leaving off the head, and the head and arms; the lighter ones offered only with the helmet taken separately.</summary>
    public IReadOnlyList<OutfitVariantViewModel> Variants { get; }

    /// <summary>The outfit drawn in the preview: the one last pointed at, else the complete one.</summary>
    public OutfitVariantViewModel Previewed
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            Wear();
        }
    }

    /// <summary>The pieces the preview draws, the armor proposed from first.</summary>
    public IReadOnlySet<FormKey> Worn
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = new HashSet<FormKey>();

    /// <summary>The chance typed; null when it is not a whole number from 0 to 100.</summary>
    public byte? ChanceNone => byte.TryParse(Chance.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var chance) && chance <= 100 ? chance : null;

    /// <summary>The variant as an outfit to make: each role it keeps with the alternatives ticked, the helmet's with its chance of none.</summary>
    public TakenOutfit Taken(OutfitVariantViewModel variant, short level) => new(
        variant.EditorId.Trim(),
        [
            .. Roles.Where(r => r.Worn.Count > 0 && r.Worn.All(variant.Pieces.Contains))
                .Select(r => new TakenRole([.. r.Ticked.Select(c => c.Pieces)], r.Head && Helmet == HelmetWear.Sometimes ? ChanceNone ?? 0 : (byte)0)),
        ],
        level);

    public void Dispose() => _choices.Dispose();

    private bool Head(ProposedRole role) =>
        role.Alternatives.SelectMany(a => a).All(p => _proposal.LeftOff.TryGetValue(p, out var off) && off == LighterOutfit.WithoutHead);

    private void Choose()
    {
        HashSet<FormKey> pieces = [.. Roles.SelectMany(r => r.Worn)];
        var lighter = HasHelmet && Helmet != HelmetWear.Separate ? [] : _proposal.LighterOf(pieces);
        IReadOnlyList<string?> named = [.. pieces.OrderBy(k => k != _proposal.Seed).Select(k => _pieces.GetValueOrDefault(k)?.EditorId)];
        foreach (var variant in Variants)
        {
            var kept = variant.Kind is { } kind ? lighter.FirstOrDefault(l => l.Kind == kind)?.Pieces ?? new HashSet<FormKey>() : pieces;
            variant.Pieces = kept;
            variant.Shown = Shown([.. Roles.SelectMany(r => r.Worn).Where(kept.Contains)]);
            variant.Propose(OutfitNames.Of(_prefix, named, variant.Kind));
            if (variant.Offered)
            {
                variant.ProposeLevel(_level(kept));
            }
        }
        foreach (var role in Roles)
        {
            role.Refresh();
        }
        Wear();
    }

    private void Wear() => Worn = Previewed.Offered ? Previewed.Pieces : Variants[0].Pieces;

    private string Shown(IReadOnlyList<FormKey> pieces) => Punctuation.List(pieces.Select(Label));

    private string Label(FormKey piece) => _pieces.GetValueOrDefault(piece) is { } record ? record.Name ?? record.EditorId ?? piece.ToString() : piece.ToString();
}
