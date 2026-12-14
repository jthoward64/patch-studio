// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>
/// Links the record to one form wherever it links to another: in every field, list and entry, as changes before it leave them, and in what
/// later changes give it.
/// </summary>
/// <param name="From">The form no longer linked to.</param>
/// <param name="To">The form linked to in its place.</param>
public sealed record ReplaceLinks(FormKey From, FormKey To) : Change;
