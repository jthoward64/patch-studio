// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.PgPatcher;

/// <summary>What PGPatcher's runs keep between them, at paths that stay the same, as its quick update goes by the game's folder. Any of it can be made
/// again.</summary>
/// <param name="root">The folder.</param>
/// <exception cref="PatchFailedException">Another PatchStudio uses it.</exception>
internal sealed class PatcherCache(string root) : IDisposable
{
    private readonly ToolCache _held = ToolCache.Hold(root, host: null) ?? throw new PatchFailedException(PatchFailure.Running);

    /// <summary>The records of layers below, as plugins.</summary>
    public string Below => Path.Combine(_held.Root, "below");

    /// <summary>An empty folder that goes with this run.</summary>
    public string Run(string name) => _held.Run(name);

    /// <summary>What PGPatcher kept from its last run for a layer, its own plugins among it.</summary>
    /// <param name="project">The project.</param>
    /// <param name="layer">The layer.</param>
    public string State(Guid project, string layer) => Path.Combine(_held.Root, "state", $"{project:N}-{layer}");

    public void Dispose() => _held.Dispose();
}
