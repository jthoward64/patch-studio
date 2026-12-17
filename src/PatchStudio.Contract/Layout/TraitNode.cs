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

/// <summary>A box typing the value of an <see cref="IValueTrait"/>, empty for none.</summary>
/// <param name="Name">Shown as a label before it.</param>
/// <param name="Trait">The Trait.</param>
public sealed record TraitField(string? Name, string Trait) : TraitNode(Name);

/// <summary>A dropdown choosing one Trait or none; they should share an exclusive group.</summary>
/// <param name="Name">Shown as a label before it.</param>
/// <param name="Sections">Its options, under a heading per named section; a Trait may be in several.</param>
/// <param name="Sidecar">A button beside it whose pick is a Trait name.</param>
/// <param name="Refinement">More specific choices shown under it, enabled while it is set to none.</param>
/// <param name="WarnOnReplace">Warns when its value replaces one the records' plugins gave, such as an item's type.</param>
/// <param name="Toggles">Traits any number of which can be on, shown as checkboxes on its line; null for none.</param>
public sealed record TraitSelect(
    string? Name, IReadOnlyList<TraitOptions> Sections, TraitSidecar? Sidecar = null, TraitNode? Refinement = null, bool WarnOnReplace = false, IReadOnlyList<string>? Toggles = null)
    : TraitNode(Name)
{
    /// <summary>A dropdown of options under no heading.</summary>
    /// <param name="name">Shown as a label before it.</param>
    /// <param name="traits">Its options.</param>
    /// <param name="Sidecar">A button beside it whose pick is a Trait name.</param>
    /// <param name="Refinement">More specific choices shown under it, enabled while it is set to none.</param>
    /// <param name="WarnOnReplace">Warns when its value replaces one the records' plugins gave, such as an item's type.</param>
    /// <param name="Toggles">Traits any number of which can be on, shown as checkboxes on its line; null for none.</param>
    public TraitSelect(
        string? name, IReadOnlyList<string> traits, TraitSidecar? Sidecar = null, TraitNode? Refinement = null, bool WarnOnReplace = false, IReadOnlyList<string>? Toggles = null)
        : this(name, [new TraitOptions(null, traits)], Sidecar, Refinement, WarnOnReplace, Toggles)
    {
    }

    /// <summary>Every option once, in the order first listed.</summary>
    public IReadOnlyList<string> Traits { get; } = [.. Sections.SelectMany(s => s.Traits).Distinct(StringComparer.Ordinal)];
}

/// <summary>
/// Two dropdowns writing the two slots of an ordered pair, one under the other, with a button swapping what the slots
/// hold. The second is enabled once the first slot is set.
/// </summary>
/// <param name="First">Fills the first slot.</param>
/// <param name="Second">Fills the second slot.</param>
/// <param name="Options">What can be in either slot, as the Trait that puts it in each.</param>
public sealed record TraitPair(TraitSelect First, TraitSelect Second, IReadOnlyList<SlotOption> Options) : TraitNode((string?)null);

/// <summary>A dropdown of branches showing only the chosen one; the branch holding a Trait the records have is chosen.</summary>
/// <param name="Name">Shown as a label before it.</param>
/// <param name="Branches">Its options.</param>
/// <param name="Sidecar">A button beside it whose pick is a branch name.</param>
public sealed record TraitChoice(string? Name, IReadOnlyList<TraitBranch> Branches, TraitSidecar? Sidecar = null) : TraitNode(Name);
