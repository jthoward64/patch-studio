// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.PgPatcher;

/// <summary>What a run of PGPatcher gave; its files are in the mod, and count once the layer takes the step.</summary>
/// <param name="Step">What the layer holds from now on.</param>
/// <param name="Files">How many files the mod has from it.</param>
/// <param name="LeftOut">The mods it was not shown, as it does not run with them: its own earlier output and DynDOLOD's.</param>
/// <param name="Unbuilt">The outfits it was not shown, as they could not be built.</param>
/// <param name="Errors">What it could not patch, in its own words.</param>
public sealed record PatchOutcome(GeneratedStep Step, int Files, IReadOnlyList<string> LeftOut, IReadOnlyList<string> Unbuilt, IReadOnlyList<string> Errors);
