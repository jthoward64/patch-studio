// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>A field of an NPC a face mod can give.</summary>
/// <param name="Name">Mutagen's name for it.</param>
/// <param name="ByDefault">Whether a face mod gives it unless its settings say otherwise.</param>
public sealed record FaceField(string Name, bool ByDefault);

/// <summary>The fields a face mod can give, per game.</summary>
public static class FaceFields
{
    /// <returns>Every field, the defaults first.</returns>
    public static IReadOnlyList<FaceField> Of(GameRelease release) => [.. KnownGames.For(release).NpcAppearance.Fields.Select(f => new FaceField(f.Name, f.On))];
}
