// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Layout;

/// <summary>Part of how a patcher lays out its Traits; Traits are named as in <see cref="TraitInfo.Name"/>.</summary>
/// <param name="Name">Shown as a subheader; null for none.</param>
public closed record TraitNode(string? Name)
{
    /// <summary>Shown under its name: what its Traits mean in game, where their names do not say; null for none.</summary>
    public string? Help { get; init; }
}

/// <summary>Nodes shown one after another.</summary>
/// <param name="Name">Shown as a subheader.</param>
/// <param name="Children">The nodes.</param>
/// <param name="Collapsed">Folded away under its name until opened, for what is rarely changed.</param>
/// <param name="Card">Shown as a card of its own, its name its title; a layout without one shows as a single card.</param>
/// <param name="SharesRowWithNext">A card shown in a row with the card after it, up to four to a row, where there is room, rather than across the whole width.</param>
public sealed record TraitSection(string? Name, IReadOnlyList<TraitNode> Children, bool Collapsed = false, bool Card = false, bool SharesRowWithNext = false) : TraitNode(Name);

/// <summary>Traits any number of which can be on at once.</summary>
public sealed record TraitCheckboxes(string? Name, IReadOnlyList<string> Traits) : TraitNode(Name);

/// <summary>Traits at most one of which is on; they should share an exclusive group.</summary>
public sealed record TraitRadios(string? Name, IReadOnlyList<string> Traits) : TraitNode(Name);

/// <summary>Traits any number of which can be on, too many for checkboxes: the records' own as removable chips, and a search to add more.</summary>
/// <param name="Name">Shown as a label before it.</param>
/// <param name="Traits">Its options.</param>
/// <param name="WarnOnReplace">Warns when a Trait the records' plugins gave has been taken off.</param>
public sealed record TraitList(string? Name, IReadOnlyList<string> Traits, bool WarnOnReplace = false) : TraitNode(Name);

/// <summary>A dropdown choosing one Trait or none; they should share an exclusive group.</summary>
/// <param name="Name">Shown as a label before it.</param>
/// <param name="Traits">Its options.</param>
/// <param name="Sidecar">A button beside it whose pick is a Trait name.</param>
/// <param name="Refinement">More specific choices shown under it, enabled while it is set to none.</param>
/// <param name="WarnOnReplace">Warns when its value replaces one the records' plugins gave, such as an item's type.</param>
/// <param name="Toggles">Traits any number of which can be on, shown as checkboxes on its line; null for none.</param>
public sealed record TraitSelect(
    string? Name, IReadOnlyList<string> Traits, TraitSidecar? Sidecar = null, TraitNode? Refinement = null, bool WarnOnReplace = false, IReadOnlyList<string>? Toggles = null)
    : TraitNode(Name);

/// <summary>
/// Two dropdowns writing the two slots of an ordered pair, with a button between them swapping which list fills the
/// first slot. The second is enabled once the first slot is set.
/// </summary>
/// <param name="Name">Shown as a subheader.</param>
/// <param name="FirstName">The list shown on the left, which fills the first slot until swapped.</param>
/// <param name="First">Its options.</param>
/// <param name="SecondName">The list shown on the right.</param>
/// <param name="Second">Its options.</param>
public sealed record TraitPair(string? Name, string FirstName, IReadOnlyList<SlotOption> First, string SecondName, IReadOnlyList<SlotOption> Second)
    : TraitNode(Name);

/// <summary>A dropdown of branches showing only the chosen one; the branch holding a Trait the records have is chosen.</summary>
/// <param name="Name">Shown as a label before it.</param>
/// <param name="Branches">Its options.</param>
/// <param name="Sidecar">A button beside it whose pick is a branch name.</param>
public sealed record TraitChoice(string? Name, IReadOnlyList<TraitBranch> Branches, TraitSidecar? Sidecar = null) : TraitNode(Name);
