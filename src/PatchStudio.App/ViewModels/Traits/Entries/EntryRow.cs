// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Traits.Entries;

/// <summary>A faction, perk, spell or item the selected NPCs hold, or one an Edit took out of all of them, and what did.</summary>
/// <param name="Label">The form's name.</param>
/// <param name="Detail">A faction's rank or an item's count, when the NPCs share one; null otherwise.</param>
/// <param name="Source">The plugins, Traits, project or frameworks that put it there, or that took it out.</param>
/// <param name="SourceTip">Each runtime rule among them, with its mod and line; null for none.</param>
/// <param name="IsPartial">Whether only some of the NPCs hold it.</param>
/// <param name="IsRemoved">Whether none hold it any more.</param>
/// <param name="IsOwn">Whether the project put it on any of them.</param>
/// <param name="RemoveName">What taking it out is called.</param>
/// <param name="GiveName">What giving it to those without it is called.</param>
/// <param name="Remove">Takes it out of every NPC.</param>
/// <param name="Fill">Gives it to the NPCs without it.</param>
internal sealed record EntryRow(
    string Label, string? Detail, string Source, string? SourceTip, bool IsPartial, bool IsRemoved, bool IsOwn, string RemoveName, string GiveName, EntryChange Remove, EntryChange Fill)
{
    /// <summary>Whether the row offers giving it rather than taking it out.</summary>
    public bool Gives => IsPartial || IsRemoved;
}
