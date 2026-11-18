// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A race the record list can be narrowed to, with how many of the listed records are built for it.</summary>
/// <param name="Race">The race; null for every record.</param>
/// <param name="Label">What the user sees.</param>
internal sealed record RaceChoice(FormKey? Race, string Label);
