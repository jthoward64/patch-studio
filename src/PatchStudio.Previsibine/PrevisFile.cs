// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>A file to install.</summary>
/// <param name="Path">Data-relative, with backslashes.</param>
/// <param name="Bytes">Its content.</param>
public sealed record PrevisFile(string Path, ReadOnlyMemory<byte> Bytes);
