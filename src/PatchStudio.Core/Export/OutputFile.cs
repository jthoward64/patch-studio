// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

/// <param name="Path">Relative to the export's folder.</param>
/// <param name="Size">In bytes.</param>
/// <param name="Text">The contents, for a text file; null for a plugin or another binary file.</param>
public sealed record OutputFile(string Path, long Size, string? Text);
