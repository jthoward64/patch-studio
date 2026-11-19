// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;

namespace PatchStudio.ViewModels.Traits.Entries;

/// <summary>Gives the selected NPCs a faction, perk, spell or item, or takes it out.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Form">The faction, perk, spell or item.</param>
/// <param name="Held">Whether they are to hold it.</param>
/// <param name="Count">How many of an item an NPC without it is given.</param>
internal sealed record EntryChange(NpcEntryKind Kind, FormKey Form, bool Held, short Count = 1);
