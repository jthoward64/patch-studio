// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>Gives the record a keyword.</summary>
/// <param name="Target">The record changed.</param>
/// <param name="Keyword">The keyword added.</param>
public sealed record AddKeyword(FormKey Target, KeywordRef Keyword) : Edit;

/// <summary>Takes a keyword off the record.</summary>
/// <param name="Target">The record changed.</param>
/// <param name="Keyword">The keyword removed.</param>
public sealed record RemoveKeyword(FormKey Target, KeywordRef Keyword) : Edit;
