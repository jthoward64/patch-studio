// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.DynDolod;

/// <summary>A kind of message as TexGen and DynDOLOD write it.</summary>
/// <param name="Kind">The kind.</param>
/// <param name="Body">Matches the message after its severity.</param>
/// <param name="Title">The title of DynDOLOD's page for it.</param>
/// <param name="Page">DynDOLOD's page for it.</param>
public sealed record LodMessageKindInfo(LodMessageKind Kind, Regex Body, string Title, Uri Page);
