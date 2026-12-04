// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>Where in the data folder a framework reads rule files, so a file picked from anywhere on disk can be put where it reads it.</summary>
/// <param name="Roots">Folders, relative to the data folder, that it reads files under; a picked file whose path holds one keeps its path from there.</param>
/// <param name="Folders">Folders, relative to the data folder, the user chooses among for a file placed neither by its path nor by its name.</param>
/// <param name="ByName">Where a file goes by its name alone, such as <c>Foo_KID.ini</c> directly in the data folder; null when its name does not say.</param>
public sealed record RuleFilePlaces(IReadOnlyList<string> Roots, IReadOnlyList<string> Folders, Func<string, string?>? ByName = null);
