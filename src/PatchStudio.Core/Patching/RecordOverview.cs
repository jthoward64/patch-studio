// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>A record once runtime frameworks and then the project's Edits apply.</summary>
/// <param name="Effective">The record with those Edits applied.</param>
/// <param name="Keywords">Its keywords, each with what put it there or took it off.</param>
public sealed record RecordOverview(IRecordContext Effective, IReadOnlyList<RecordKeyword> Keywords);
