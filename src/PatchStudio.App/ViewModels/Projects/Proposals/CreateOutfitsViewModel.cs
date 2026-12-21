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
    private readonly IReadOnlyDictionary<FormKey, RecordSummary> _pieces;
    private readonly CompositeDisposable _changes;

    /// <param name="proposals">Each selected armor's proposals, best first; a card for each that offers its own choices, the armor's best taken.</param>
    /// <param name="pieces">Every piece the proposals offer, and the armors proposed from.</param>
    /// <param name="taken">The editor IDs of every outfit and leveled list, the project's own included.</param>
    /// <param name="prefix">The project's outfit prefix.</param>
    /// <param name="level">The level pieces are handed out from.</param>
    /// <param name="preview">Makes the view drawing the focused card's outfit.</param>
    /// <param name="wornTogether">The armors as one to draw.</param>
    public CreateOutfitsViewModel(
        IReadOnlyDictionary<FormKey, IReadOnlyList<OutfitProposal>> proposals, IReadOnlyDictionary<FormKey, RecordSummary> pieces, IEnumerable<string> taken, string prefix,
        Func<IReadOnlySet<FormKey>, short> level, Func<Mesh3DViewModel> preview, Func<IReadOnlyList<RecordSummary>, ISubject> wornTogether)
    {
        Preview = preview();
        Preview.IsShown = true;
        _pieces = pieces;
        _existing = taken.ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> shown = [];
        Cards =
        [
            .. proposals.Values.SelectMany(p => p.Select((proposal, i) => (proposal, best: i == 0)))
                .Where(c => shown.Add(Choices(c.proposal)))
                .Select(c => new OutfitCardViewModel(c.proposal, pieces, prefix, c.best, level)),
        ];
        Focused = Cards.Count > 0 ? Cards[0] : null;
        _changes = new CompositeDisposable(
            Cards.SelectMany(c => c.Variants).Select(v => v.WhenAnyValue(x => x.Take, x => x.EditorId, x => x.Pieces, x => x.Level, (_, _, _, _) => System.Reactive.Unit.Default).Skip(1))
                .Concat(Cards.Select(c => c.WhenAnyValue(x => x.Helmet, x => x.Chance, (_, _) => System.Reactive.Unit.Default).Skip(1)))
                .Concat(Cards.SelectMany(c => c.Roles).Select(r => r.Ticks))
                .Append(this.WhenAnyValue(x => x.Join, x => x.JoinedId, (_, _) => System.Reactive.Unit.Default).Skip(1))
                .Merge().Subscribe(_ => Check()),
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

    /// <summary>Whether the outfits taken are joined in one outfit picking one of them by level.</summary>
    public bool Join
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (value && JoinedId.Length == 0)
            {
                JoinedId = Taken is [var first, ..] ? first.EditorId + "Leveled" : "";
            }
        }
    }

    /// <summary>The editor ID of the outfit they are joined in.</summary>
    public string JoinedId
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>Why the outfits cannot be made as they stand, past what each card says; null when they can.</summary>
    public string? Problem
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool CanCreate
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The outfits taken.</summary>
    public IReadOnlyList<TakenOutfit> Taken =>
        [.. Cards.SelectMany(c => c.Variants.Where(v => v.Take).Select(v => c.Taken(v, Level(v) ?? 1)))];

    /// <summary>The editor ID of the outfit they are joined in; null when each is its own.</summary>
    public string? Joined => Join ? JoinedId.Trim() : null;

    /// <summary>A piece's editor ID.</summary>
    public string? EditorIdOf(FormKey piece) => _pieces.GetValueOrDefault(piece)?.EditorId;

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

    private static short? Level(OutfitVariantViewModel variant) =>
        short.TryParse(variant.Level.Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.CurrentCulture, out var level) && level >= 1 ? level : null;

    private static string? Invalid(string editorId) => editorId switch
    {
        "" => Strings.NewRecordEditorIdMissing,
        var id when !id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') => Strings.NewRecordEditorIdInvalid,
        _ => null,
    };

    private void Check()
    {
        foreach (var card in Cards)
        {
            card.Problem = card.Roles.Any(r => r.Own && r.Ticked.Count == 0) ? Strings.CreateOutfitsOwnRoleEmpty
                : card.HasHelmet && card.Helmet == HelmetWear.Sometimes && card.ChanceNone is null ? Strings.CreateOutfitsChanceBad
                : null;
        }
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
                _ when Join && Level(variant) is null => Formats.Format(Formats.DistributeBadNumber, Strings.DistributeLevel, short.MaxValue),
                _ => null,
            };
        }
        var taken = Taken;
        var names = OutfitRecords.Names(taken, Joined, EditorIdOf);
        var own = taken.Select(t => t.EditorId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var counts = names.CountBy(n => n, StringComparer.OrdinalIgnoreCase).ToDictionary(StringComparer.OrdinalIgnoreCase);
        Problem = (Join ? Invalid(JoinedId.Trim()) : null)
            ?? names.Where(n => !own.Contains(n)).FirstOrDefault(n => _existing.Contains(n) || counts[n] > 1) switch
            {
                { } clash => Formats.Format(Formats.CreateOutfitsNameClash, clash),
                null => null,
            };
        CanCreate = variants.Any(v => v.Take) && variants.All(v => v.Problem is null) && Cards.All(c => c.Problem is null) && Problem is null;
    }
}
