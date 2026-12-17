// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Layout;

/// <summary>Options of a <see cref="TraitSelect"/> listed together.</summary>
/// <param name="Name">The heading over them, unique within the select; null for none.</param>
/// <param name="Traits">The options, each once.</param>
public sealed record TraitOptions(string? Name, IReadOnlyList<string> Traits);
