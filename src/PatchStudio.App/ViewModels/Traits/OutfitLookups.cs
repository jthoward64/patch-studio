// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.ViewModels.Traits;

/// <summary>What the Outfit view asks of the records shown.</summary>
/// <param name="Suggestions">
/// Why the outfit patchers' Recipes suggest each Trait they suggest for them, by qualified name, meshes measured on one sex's; null where they read
/// nothing, as with records of different meshes.
/// </param>
/// <param name="SexesDiffer">Whether any gives men and women different meshes.</param>
/// <param name="SyncsOn">Whether Sync may turn itself on where women's and men's keywords match; on when null.</param>
/// <param name="MenWearNothing">Whether every record worn has meshes and none for men, so nothing shows on a man; null for never.</param>
/// <param name="Reset">Takes the records' keywords of the Traits, by qualified name, back to the load order's, as one undo step; null for none.</param>
/// <param name="Piece">The piece their slots make them, the same for all; null for none, or slots that differ.</param>
internal sealed record OutfitLookups(
    Func<MaleFemaleGender, CancellationToken, Task<IReadOnlyDictionary<string, string>?>> Suggestions,
    Func<CancellationToken, Task<bool>> SexesDiffer,
    Func<bool>? SyncsOn = null,
    Action<IReadOnlySet<string>>? Reset = null,
    Func<CancellationToken, Task<bool>>? MenWearNothing = null,
    Func<CancellationToken, Task<string?>>? Piece = null);
