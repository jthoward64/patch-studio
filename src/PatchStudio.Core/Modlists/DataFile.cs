// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists;

/// <summary>A loose file in the data folder.</summary>
/// <param name="Path">Relative to the data folder, <c>/</c> separated.</param>
/// <param name="Layer">The layer that wins this path.</param>
/// <param name="LayerPath">Where the file is within the layer's root.</param>
public readonly record struct DataFile(string Path, DataLayer Layer, string LayerPath)
{
    public string FullPath => System.IO.Path.Combine(Layer.Root, LayerPath.Replace('/', System.IO.Path.DirectorySeparatorChar));
}
