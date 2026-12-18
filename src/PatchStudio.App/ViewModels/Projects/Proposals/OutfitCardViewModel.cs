// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Sets;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Proposals;

/// <summary>A proposed outfit: a choice for each role, then the complete outfit and its lighter ones, each taken or left.</summary>
internal sealed class OutfitCardViewModel : ReactiveObject, IDisposable
{
    private readonly OutfitProposal _proposal;
    private readonly IReadOnlyDictionary<FormKey, RecordSummary> _pieces;
    private readonly string _prefix;
    private readonly IDisposable _choices;

    /// <param name="proposal">The proposal.</param>
    /// <param name="pieces">Every piece the proposal offers, and the armor proposed from.</param>
    /// <param name="prefix">The project's outfit prefix.</param>
    /// <param name="take">Whether its complete outfit starts taken.</param>
    public OutfitCardViewModel(OutfitProposal proposal, IReadOnlyDictionary<FormKey, RecordSummary> pieces, string prefix, bool take)
    {
        (_proposal, _pieces, _prefix) = (proposal, pieces, prefix);
        Roles = [.. proposal.Roles.Select((r, i) => new OutfitRoleViewModel(r, i == 0, Shown))];
        Variants = [new(null), .. Enum.GetValues<LighterOutfit>().Select(k => new OutfitVariantViewModel(k))];
        Previewed = Variants[0];
        Choose();
        Variants[0].Take = take;
        _choices = Roles.Select(r => r.WhenAnyValue(x => x.Selected)).Merge().Skip(Roles.Count).Subscribe(_ => Choose());
    }

    /// <summary>The armor proposed from.</summary>
    public string Title => Label(_proposal.Seed);

    public FormKey Seed => _proposal.Seed;

    /// <summary>Whether a role is filled from the mod's other pieces.</summary>
    public bool Mixed => _proposal.Mixed;

    public IReadOnlyList<OutfitRoleViewModel> Roles { get; }

    /// <summary>The complete outfit, then those leaving off the head, and the head and arms.</summary>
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

    public void Dispose() => _choices.Dispose();

    private void Choose()
    {
        HashSet<FormKey> pieces = [.. Roles.SelectMany(r => r.Selected.Pieces)];
        var lighter = _proposal.LighterOf(pieces);
        IReadOnlyList<string?> named = [.. pieces.OrderBy(k => k != _proposal.Seed).Select(k => _pieces.GetValueOrDefault(k)?.EditorId)];
        foreach (var variant in Variants)
        {
            var kept = variant.Kind is { } kind ? lighter.FirstOrDefault(l => l.Kind == kind)?.Pieces ?? new HashSet<FormKey>() : pieces;
            variant.Pieces = kept;
            variant.Shown = Shown([.. Roles.SelectMany(r => r.Selected.Pieces).Where(kept.Contains)]);
            variant.Propose(OutfitNames.Of(_prefix, named, variant.Kind));
        }
        Wear();
    }

    private void Wear() => Worn = Previewed.Offered ? Previewed.Pieces : Variants[0].Pieces;

    private string Shown(IReadOnlyList<FormKey> pieces) => Punctuation.List(pieces.Select(Label));

    private string Label(FormKey piece) => _pieces.GetValueOrDefault(piece) is { } record ? record.Name ?? record.EditorId ?? piece.ToString() : piece.ToString();
}
