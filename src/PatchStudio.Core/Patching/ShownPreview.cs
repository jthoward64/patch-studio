// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <param name="Name">The preview's name.</param>
/// <param name="Description">What it shows, and anything that affects every record.</param>
/// <param name="Rows">What it shows.</param>
/// <param name="Error">Why it failed, when it did.</param>
public sealed record ShownPreview(string Name, string? Description, IReadOnlyList<PreviewRow> Rows, Problem? Error);
