// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Projects;

/// <summary>One field of one record, as a Restored Fields layer picks it.</summary>
/// <param name="Record">The record.</param>
/// <param name="Field">Mutagen's name for the field, or for a flag the flag's.</param>
public sealed record FieldPick(FormKey Record, string Field);
