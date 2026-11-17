// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup;

/// <summary>A layer whose files sit at the same path in the data folder.</summary>
internal sealed class IdentityMap : IDataPathMap
{
    public static readonly IdentityMap Instance = new();

    public string? ToDataPath(string layerPath) => layerPath;
}
