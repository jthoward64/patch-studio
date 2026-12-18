// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records.Sets;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Proposals;

/// <summary>A role of a proposed outfit and the alternative chosen for it.</summary>
internal sealed class OutfitRoleViewModel : ReactiveObject
{
    /// <param name="role">The role as proposed.</param>
    /// <param name="own">Whether it is the role of the armor proposed from, which cannot be left empty.</param>
    /// <param name="label">The pieces' names.</param>
    public OutfitRoleViewModel(ProposedRole role, bool own, Func<IReadOnlyList<Mutagen.Bethesda.Plugins.FormKey>, string> label)
    {
        IReadOnlyList<RoleChoice> alternatives = [.. role.Alternatives.Select(a => new RoleChoice(a, label(a)))];
        Choices = own ? alternatives : [new([], Strings.CreateOutfitsNone), .. alternatives];
        Selected = role.Chosen is { } chosen ? alternatives[chosen] : Choices[0];
        Filled = role.Filled;
    }

    public IReadOnlyList<RoleChoice> Choices { get; }

    public RoleChoice Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether its alternatives are the mod's other pieces, the set having none for it.</summary>
    public bool Filled { get; }

    /// <summary>Says the role is filled from the mod's other pieces; null when it is the set's own.</summary>
    public string? Tip => Filled ? Strings.CreateOutfitsFilledTip : null;
}
