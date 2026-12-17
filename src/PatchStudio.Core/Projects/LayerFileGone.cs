// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Projects;

/// <summary>A file a generated layer holds that is no longer where its content was kept.</summary>
/// <param name="Path">Its path in the data folder.</param>
public sealed record LayerFileGone(string Path) : Problem;
