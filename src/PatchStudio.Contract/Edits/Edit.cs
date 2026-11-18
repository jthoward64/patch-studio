// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>A change to one record, independent of how a writer expresses it.</summary>
/// <param name="Target">The record changed.</param>
/// <param name="Change">What changes.</param>
public sealed record Edit(FormKey Target, Change Change);
