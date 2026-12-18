// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.ViewModels.Projects.Proposals;

/// <summary>What can be worn in a role: its pieces, or none.</summary>
/// <param name="Pieces">The pieces; empty for none.</param>
/// <param name="Label">The pieces' names.</param>
internal sealed record RoleChoice(IReadOnlyList<FormKey> Pieces, string Label);
