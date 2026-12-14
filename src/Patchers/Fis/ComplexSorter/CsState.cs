// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>What a rule's conditions read besides the record.</summary>
/// <param name="Ident">The tag ident found so far, for <c>SPECIAL:TagIdent</c>.</param>
/// <param name="Settings">The run's setting values by id, for <c>$setting</c> conditions; a setting not among them takes its plugin's default.</param>
internal readonly record struct CsState(string Ident, IReadOnlyDictionary<string, object> Settings);
