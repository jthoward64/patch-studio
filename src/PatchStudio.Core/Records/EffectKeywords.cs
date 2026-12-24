// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.Records;

/// <summary>The costliest effect a record carries, as <see cref="Contract.IRecordContext.CostliestEffect"/> and <see cref="Contract.IRecordContext.EffectKeywords"/> give it.</summary>
/// <param name="resolve">A record's winning version by FormKey; null when the load order lacks it.</param>
public sealed class EffectKeywords(Func<FormKey, IMajorRecordGetter?> resolve)
{
    private readonly ConcurrentDictionary<IGame, IRecordEffects?> _games = [];

    /// <returns><see cref="CarriedEffect.None"/> when the record carries no effect; null when a record it links to is missing, or for a game whose effects are not read.</returns>
    public CarriedEffect? Of(IMajorRecordGetter record) => _games.GetOrAdd(KnownGames.Of(record), game => game.Effects(resolve))?.Of(record);
}
