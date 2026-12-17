// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>A file a run wrote.</summary>
/// <param name="Real">Where it is on disk.</param>
/// <param name="Written">Its last write time; that of the file on disk when null.</param>
public sealed record WrittenFile(string Real, DateTime? Written = null);
