// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records.Sets;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Proposals;

/// <summary>A role of a proposed outfit: the alternatives ticked, one of which is worn; more than one makes it a list picking one.</summary>
internal sealed class OutfitRoleViewModel : ReactiveObject
{
    /// <param name="role">The role as proposed.</param>
    /// <param name="own">Whether it is the role of the armor proposed from, which cannot be left empty.</param>
    /// <param name="head">Whether its pieces are worn only on the head.</param>
    /// <param name="label">The pieces' names.</param>
    public OutfitRoleViewModel(ProposedRole role, bool own, bool head, Func<IReadOnlyList<FormKey>, string> label)
    {
        Choices = [.. role.Alternatives.Select(a => new RoleChoice(a, label(a)))];
        if (role.Chosen is { } chosen)
        {
            Choices[chosen].Tick = true;
        }
        (Own, Head, Filled) = (own, head, role.Filled);
        Ticks = Choices.Select(c => c.WhenAnyValue(x => x.Tick).Skip(1)).Merge().Select(_ => System.Reactive.Unit.Default);
    }

    public IReadOnlyList<RoleChoice> Choices { get; }

    public bool Own { get; }

    public bool Head { get; }

    /// <summary>Whether its alternatives are the mod's other pieces, the set having none for it.</summary>
    public bool Filled { get; }

    /// <summary>Fires when an alternative is ticked or unticked.</summary>
    public IObservable<System.Reactive.Unit> Ticks { get; }

    public IReadOnlyList<RoleChoice> Ticked => [.. Choices.Where(c => c.Tick)];

    /// <summary>The pieces the preview and the outfit's name go by: the first ticked.</summary>
    public IReadOnlyList<FormKey> Worn => Ticked is [var first, ..] ? first.Pieces : [];

    /// <summary>What is ticked, or none.</summary>
    public string Summary => Ticked is { Count: > 0 } ticked ? Punctuation.List(ticked.Select(c => c.Label)) : Strings.CreateOutfitsNone;

    /// <summary>Says the role is filled from the mod's other pieces; null when it is the set's own.</summary>
    public string? Tip => Filled ? Strings.CreateOutfitsFilledTip : null;

    public void Refresh() => this.RaisePropertyChanged(nameof(Summary));
}
