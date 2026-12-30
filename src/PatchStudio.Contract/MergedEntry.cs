// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>A form a merge gives or takes out against the winner's version.</summary>
/// <param name="Form">The form.</param>
/// <param name="Plugin">The plugin whose entry the merge takes, or the one taking the form out.</param>
public sealed record MergedEntry(FormKey Form, ModKey Plugin);
