// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>An entry of a leveled list, container, outfit or NPC's inventory.</summary>
/// <param name="Item">The form it gives.</param>
/// <param name="Level">The level it needs, for a leveled list's; null for others.</param>
/// <param name="Count">How many it gives, for a leveled list's, a container's or an NPC's; null for an outfit's.</param>
public sealed record RecordItem(FormKey Item, int? Level, int? Count);

/// <summary>A name a Fallout 4 instance naming rule set gives items carrying keywords.</summary>
/// <param name="Text">Its text, such as <c>[Pistol]</c>.</param>
/// <param name="Keywords">The keywords an item needs, all of them; none for every item.</param>
public sealed record NamingRuleName(string Text, IReadOnlyList<Edits.KeywordRef> Keywords);
