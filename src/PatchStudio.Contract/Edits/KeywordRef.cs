// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>A keyword: one a plugin defines, or one only created at runtime (by KID, say).</summary>
public closed record KeywordRef;

/// <summary>A keyword a plugin defines.</summary>
/// <param name="FormKey">The keyword record.</param>
public sealed record KeywordForm(FormKey FormKey) : KeywordRef;

/// <summary>A keyword no plugin defines; a runtime distributor creates it by editor ID.</summary>
/// <param name="EditorId">The keyword's editor ID.</param>
public sealed record RuntimeKeyword(string EditorId) : KeywordRef;
