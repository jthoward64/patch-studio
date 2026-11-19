// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>One effect of a spell, scroll, enchantment, ingestible or ingredient.</summary>
/// <param name="Effect">Its magic effect; null for one without.</param>
/// <param name="Magnitude">Its magnitude.</param>
/// <param name="Area">Its area.</param>
/// <param name="Duration">Its duration, in seconds.</param>
/// <param name="Source">Which of the record's own effects it is, by position, its conditions kept; null for one a change added.</param>
public sealed record RecordEffect(FormKey? Effect, float Magnitude, int Area, int Duration, int? Source);
