// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Previsibine;

/// <summary>The plugins whose forms a cell names.</summary>
/// <param name="All">Those of everything read of it and of what its winning record and worldspace link to.</param>
/// <param name="Written">Those of the forms a run can write whatever it builds of the cell.</param>
/// <param name="Combined">Those of the references a run can write when it combines the cell.</param>
public sealed record PrevisNames(IReadOnlySet<ModKey> All, IReadOnlySet<ModKey> Written, IReadOnlySet<ModKey> Combined);
