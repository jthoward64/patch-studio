// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Modlists.VirtualFiles;

/// <param name="Path">Relative to the data folder.</param>
public sealed record NotInDataFolder(string Path) : Problem;
