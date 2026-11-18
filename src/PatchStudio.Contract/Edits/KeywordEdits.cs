// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>Gives the record a keyword.</summary>
/// <param name="Keyword">The keyword added.</param>
public sealed record AddKeyword(KeywordRef Keyword) : Change;

/// <summary>Takes a keyword off the record.</summary>
/// <param name="Keyword">The keyword removed.</param>
public sealed record RemoveKeyword(KeywordRef Keyword) : Change;
