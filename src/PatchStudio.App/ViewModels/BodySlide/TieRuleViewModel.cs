// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.BodySlide;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>Picks for many conflicts at once by body type, physics and mod order.</summary>
internal sealed class TieRuleViewModel : ReactiveObject, IDisposable
{
    private readonly Func<TieRule, IReadOnlyList<(OutfitsTied Tie, OutfitId Winner)>> _winners;
    private int _unsettled;

    /// <param name="winners">What a rule picks for the conflicts without a pick.</param>
    /// <param name="settle">Picks them.</param>
    public TieRuleViewModel(Func<TieRule, IReadOnlyList<(OutfitsTied Tie, OutfitId Winner)>> winners, Action<IReadOnlyList<(OutfitsTied Tie, OutfitId Winner)>> settle)
    {
        _winners = winners;
        (Body, Physics) = (Bodies[0], PhysicsOptions[0]);
        Resolve = ReactiveCommand.Create(() => settle(Found));
    }

    /// <summary>The bodies the conflicts have outfits for, after any.</summary>
    public IReadOnlyList<BodyOption> Bodies { get; private set; } = [new(Strings.BodySlideAny, null)];

    public BodyOption? Body
    {
        get;
        set
        {
            // null while the bodies are replaced
            if (value is not null && value != field)
            {
                field = value;
                Refresh();
            }
        }
    }

    public IReadOnlyList<PhysicsOption> PhysicsOptions { get; } = [new(Strings.BodySlideAny, null), new(Strings.BodySlidePhysicsWith, true), new(Strings.BodySlidePhysicsWithout, false)];

    public PhysicsOption? Physics
    {
        get;
        set
        {
            if (value is not null && value != field)
            {
                field = value;
                Refresh();
            }
        }
    }

    /// <summary>Whether mod order picks where several are left.</summary>
    public bool ThenModOrder
    {
        get;
        set
        {
            field = value;
            Refresh();
        }
    } = true;

    /// <summary>How many conflicts it would settle.</summary>
    public string Summary => Formats.Format(Formats.BodySlideResolves, Found.Count, _unsettled);

    public bool CanResolve => Found.Count > 0;

    public ReactiveCommand<Unit, Unit> Resolve { get; }

    private IReadOnlyList<(OutfitsTied Tie, OutfitId Winner)> Found { get; set; } = [];

    /// <summary>Shows a layer's conflicts as they are now.</summary>
    /// <param name="shared">All of them.</param>
    /// <param name="unsettled">How many have no pick.</param>
    public void Show(IEnumerable<OutfitsTied> shared, int unsettled)
    {
        _unsettled = unsettled;
        List<BodyOption> bodies = [Bodies[0], .. shared.SelectMany(t => t.Outfits).Select(o => o.Body).OfType<BodyType>().Distinct().Order().Select(b => new BodyOption(BodySlideText.Of(b), b))];
        if (!bodies.SequenceEqual(Bodies))
        {
            Bodies = bodies;
            this.RaisePropertyChanged(nameof(Bodies));
            Body = bodies.Find(b => b == Body) ?? bodies[0];
        }
        Refresh();
    }

    public void Dispose() => Resolve.Dispose();

    private void Refresh()
    {
        Found = _winners(new(Body?.Body, Physics?.Physics, ThenModOrder));
        foreach (var property in new[] { nameof(Body), nameof(Physics), nameof(ThenModOrder), nameof(Summary), nameof(CanResolve) })
        {
            this.RaisePropertyChanged(property);
        }
    }
}

/// <summary>A body type to pick outfits for; null for any.</summary>
internal sealed record BodyOption(string Label, BodyType? Body);

/// <summary>Whether to pick outfits with physics; null for either.</summary>
internal sealed record PhysicsOption(string Label, bool? Physics);
