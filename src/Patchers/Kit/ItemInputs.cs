// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Patchers.Kit;

/// <summary>What the item model reads of an item.</summary>
/// <param name="Game">The game.</param>
/// <param name="Type">The record type: Ingestible, MiscItem or Ingredient.</param>
/// <param name="Name">Its name.</param>
/// <param name="EditorId">Its editor ID.</param>
/// <param name="Mesh">Its mesh path.</param>
/// <param name="Preview">The editor ID of its preview transform.</param>
/// <param name="Effects">The editor IDs of its effects' base effects, null for one that does not resolve.</param>
/// <param name="Keywords">The editor IDs of its keywords.</param>
/// <param name="Value">Its value.</param>
/// <param name="Weight">Its weight.</param>
/// <param name="Placed">How many times it is placed in the world.</param>
/// <param name="Quests">How many quests point at it.</param>
/// <param name="Series">How many other items of its plugin share each of its <see cref="ItemWords.SeriesKeys"/>, nothing
/// for an empty key; null when they were not counted, for an output that does not read them.</param>
public sealed record ItemInputs(
    GameCategory Game,
    string Type,
    string Name,
    string? EditorId,
    string? Mesh,
    string? Preview,
    IReadOnlyList<string?> Effects,
    IReadOnlyList<string> Keywords,
    double Value,
    double Weight,
    int Placed,
    int Quests,
    IReadOnlyList<int>? Series = null);
