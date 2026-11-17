// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects;

/// <summary>An outfit the record list can be narrowed to, with how many of the listed records it holds.</summary>
/// <param name="Outfit">The outfit; null for every record.</param>
/// <param name="Label">What the user sees.</param>
internal sealed record OutfitChoice(OutfitGroup? Outfit, string Label);
