// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games.Fallout4;
using PatchStudio.Core.Games.Skyrim;

namespace PatchStudio.Core.Games;

/// <summary>The games Core supports, each found from its release or from one of its records.</summary>
internal static class KnownGames
{
    public static IReadOnlyList<IGame> All { get; } = [new SkyrimGame(), new Fallout4Game()];

    public static IGame For(GameRelease release) =>
        All.FirstOrDefault(g => g.Category == release.ToCategory()) ?? throw new NotSupportedException($"Unsupported game: {release.ToCategory()}");

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, IGame> ByType = [];

    public static IGame Of(IMajorRecordGetter record) => ByType.TryGetValue(record.GetType(), out var game) ? game : Found(record);

    private static IGame Found(IMajorRecordGetter record) =>
        ByType[record.GetType()] = All.FirstOrDefault(g => g.Owns(record)) ?? throw new NotSupportedException($"Unsupported record: {record.GetType().Name}");
}
