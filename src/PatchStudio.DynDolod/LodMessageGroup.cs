// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>Messages of one kind from a run.</summary>
/// <param name="Kind">Its kind; null for one not known here.</param>
/// <param name="Words">What the messages start with, in the program's words.</param>
/// <param name="IsError">Whether any of them is an error rather than a warning.</param>
/// <param name="Page">What DynDOLOD's site says of them; null for a line that is no such message.</param>
/// <param name="Lines">The messages, as written.</param>
public sealed record LodMessageGroup(LodMessageKind? Kind, string Words, bool IsError, Uri? Page, IReadOnlyList<string> Lines);
