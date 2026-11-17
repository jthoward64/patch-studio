// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

/// <summary>Output formats in order of preference; each Edit goes to the first that can express it.</summary>
/// <param name="Name">What the user sees.</param>
/// <param name="WriterIds">Writer IDs, most preferred first.</param>
public sealed record ExportPreset(string Name, IReadOnlyList<string> WriterIds);
