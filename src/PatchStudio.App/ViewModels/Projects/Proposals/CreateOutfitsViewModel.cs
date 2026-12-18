// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Sets;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Workspaces;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Proposals;

/// <summary>The outfits proposed from the selected armors, to take or leave.</summary>
internal sealed class CreateOutfitsViewModel : ReactiveObject, IDisposable
{
    private readonly HashSet<string> _existing;
    private readonly CompositeDisposable _changes;

    /// <param name="proposals">Each selected armor's proposals, best first; a card for each that offers its own choices, the armor's best taken.</param>
    /// <param name="pieces">Every piece the proposals offer, and the armors proposed from.</param>
    /// <param name="outfits">Every outfit, the project's own included, whose editor IDs are taken.</param>
    /// <param name="prefix">The project's outfit prefix.</param>
    /// <param name="preview">Makes the view drawing the focused card's outfit.</param>
    /// <param name="wornTogether">The armors as one to draw.</param>
    public CreateOutfitsViewModel(
        IReadOnlyDictionary<FormKey, IReadOnlyList<OutfitProposal>> proposals, IReadOnlyDictionary<FormKey, RecordSummary> pieces, IReadOnlyList<RecordSummary> outfits, string prefix,
        Func<Mesh3DViewModel> preview, Func<IReadOnlyList<RecordSummary>, ISubject> wornTogether)
    {
        Preview = preview();
        Preview.IsShown = true;
        _existing = outfits.Select(o => o.EditorId).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> shown = [];
        Cards =
        [
            .. proposals.Values.SelectMany(p => p.Select((proposal, i) => (proposal, best: i == 0)))
                .Where(c => shown.Add(Choices(c.proposal)))
                .Select(c => new OutfitCardViewModel(c.proposal, pieces, prefix, c.best)),
        ];
        Focused = Cards.Count > 0 ? Cards[0] : null;
        _changes = new CompositeDisposable(
            Cards.SelectMany(c => c.Variants).Select(v => v.WhenAnyValue(x => x.Take, x => x.EditorId, x => x.Pieces)).Merge().Subscribe(_ => Check()),
            Observable.Switch(this.WhenAnyValue(x => x.Focused).Select(Worn))
                .Select(worn => worn.Select(pieces.GetValueOrDefault).OfType<RecordSummary>().OrderBy(r => r.FormKey != Focused?.Seed).ToList())
                .Subscribe(worn => Preview.Show(worn.Count > 0 ? wornTogether(worn) : null)));
        Check();
    }

    public IReadOnlyList<OutfitCardViewModel> Cards { get; }

    /// <summary>The card whose outfit the preview draws.</summary>
    public OutfitCardViewModel? Focused
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public Mesh3DViewModel Preview { get; }

    /// <summary>Says that no set holds the armors; null when outfits are proposed.</summary>
    public string? Empty => Cards.Count == 0 ? Strings.CreateOutfitsEmpty : null;

    public bool CanCreate
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The outfits taken.</summary>
    public IReadOnlyList<TakenOutfit> Taken =>
        [.. Cards.SelectMany(c => c.Variants).Where(v => v.Take).Select(v => new TakenOutfit(v.EditorId.Trim(), [.. v.Pieces]))];

    public void Dispose()
    {
        _changes.Dispose();
        Preview.Dispose();
        foreach (var card in Cards)
        {
            card.Dispose();
        }
    }

    private static IObservable<IReadOnlySet<FormKey>> Worn(OutfitCardViewModel? card) =>
        card is null ? Observable.Return<IReadOnlySet<FormKey>>(new HashSet<FormKey>()) : card.WhenAnyValue(x => x.Worn);

    // proposals offering the same choices are one card, the best of them choosing first
    private static string Choices(OutfitProposal proposal) =>
        string.Join('|', proposal.Roles.Select(r => string.Join(';', r.Alternatives.Select(a => string.Join(',', a.Select(k => k.ToString()).Order(StringComparer.Ordinal))))));

    private void Check()
    {
        var variants = Cards.SelectMany(c => c.Variants).ToList();
        var twice = variants.Where(v => v.Take).GroupBy(v => v.EditorId.Trim(), StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var variant in variants)
        {
            variant.Problem = !variant.Take ? null : variant.EditorId.Trim() switch
            {
                "" => Strings.NewRecordEditorIdMissing,
                var id when !id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') => Strings.NewRecordEditorIdInvalid,
                var id when _existing.Contains(id) => Strings.NewRecordEditorIdTaken,
                var id when twice.Contains(id) => Strings.CreateOutfitsEditorIdTwice,
                _ => null,
            };
        }
        CanCreate = variants.Any(v => v.Take) && variants.All(v => v.Problem is null);
    }
}
