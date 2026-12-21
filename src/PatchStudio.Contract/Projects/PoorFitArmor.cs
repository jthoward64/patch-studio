// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Contract.Projects;

/// <summary>An armor the naked body of a wearer of one sex shows through, as where it was made for another body.</summary>
/// <param name="Armor">The armor.</param>
/// <param name="Sex">Whose meshes.</param>
/// <param name="Mod">The mod giving its first worn mesh for that sex.</param>
/// <param name="Meshes">Its worn meshes for that sex, relative to the data folder with forward slashes.</param>
/// <param name="Shared">Those of its meshes the other sex wears too.</param>
public sealed record PoorFitArmor(FormKey Armor, MaleFemaleGender Sex, string Mod, IReadOnlyList<string> Meshes, IReadOnlyList<string> Shared);
