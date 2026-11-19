// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Traits;

/// <summary>Something some of the selected records hold, such as a slot, as a chip.</summary>
/// <param name="Label">What the chip says.</param>
/// <param name="IsPartial">Whether only some of the records hold it.</param>
/// <param name="RemoveName">What taking it off is called, for its button.</param>
/// <param name="GiveName">What giving it to the rest is called, for its button.</param>
/// <param name="Tip">Explains the label; null for none.</param>
internal abstract record RecordChip(string Label, bool IsPartial, string RemoveName, string GiveName, string? Tip = null)
{
    /// <summary>Takes it off every selected record, as the section's change.</summary>
    public abstract object Remove { get; }

    /// <summary>Gives it to the selected records that lack it, as the section's change.</summary>
    public abstract object Fill { get; }
}

/// <summary>A chip for a slot, or whatever else the section holds, of this type.</summary>
internal sealed record RecordChip<TSlot>(TSlot Slot, string Label, bool IsPartial, string RemoveName, string GiveName, string? Tip = null)
    : RecordChip(Label, IsPartial, RemoveName, GiveName, Tip)
{
    public override ChipChange<TSlot> Remove => new(Slot, false);

    public override ChipChange<TSlot> Fill => new(Slot, true);
}

/// <summary>Gives the selected records something, or takes it off them.</summary>
internal sealed record ChipChange<TSlot>(TSlot Slot, bool Held);

/// <summary>Something none of the selected records hold, to add.</summary>
/// <param name="Label">What the search lists it as.</param>
/// <param name="Tip">Explains the label; null for none.</param>
internal record ChipOption(string Label, string? Tip = null);

/// <param name="Slot">What it is.</param>
/// <param name="Label">What the search lists it as.</param>
/// <param name="Tip">Explains the label; null for none.</param>
internal sealed record ChipOption<TSlot>(TSlot Slot, string Label, string? Tip = null) : ChipOption(Label, Tip);
