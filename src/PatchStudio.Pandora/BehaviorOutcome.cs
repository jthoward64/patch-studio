// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Pandora;

/// <summary>What a run gave.</summary>
/// <param name="Step">What its layer is to take.</param>
/// <param name="Files">How many files are in the mod.</param>
/// <param name="LeftOut">Mods it was not shown, as they hold another run's output.</param>
/// <param name="Unsupported">Patches the layer asks for that come with a program of their own, by name.</param>
/// <param name="Errors">What went wrong with patches while the rest was applied.</param>
public sealed record BehaviorOutcome(GeneratedStep Step, int Files, IReadOnlyList<string> LeftOut, IReadOnlyList<string> Unsupported, IReadOnlyList<string> Errors);
