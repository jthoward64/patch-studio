// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>A winning record's link to a form no active plugin gives.</summary>
/// <param name="Record">The winning record.</param>
/// <param name="RecordType">The record's type's name, such as <c>Armor</c>.</param>
/// <param name="Target">The form it links to.</param>
public sealed record UnresolvedLink(FormKey Record, string RecordType, FormKey Target);
