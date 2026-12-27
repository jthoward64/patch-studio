// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Adds layers a program makes for far away, changes their settings, and runs it for them.</summary>
internal interface ILodRunner
{
    /// <summary>Asks for the settings, then adds a layer with them.</summary>
    /// <returns>The new layer's ID when the user asked for it to be built as well; null otherwise.</returns>
    Task<string?> AddAsync();

    /// <summary>Asks again for the settings of a layer.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="highlight">The anchor key of the setting to focus.</param>
    Task ChooseAsync(string layer, string? highlight = null);

    /// <summary>Runs the program for a layer with no window shown.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="fresh">Whether nothing an earlier run made is used again.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    /// <returns>As <see cref="Tools.ILayerBuilder.BuildAsync"/>.</returns>
    Task<bool> BuildAsync(string layer, bool fresh, CancellationToken batch);

    /// <summary>Opens the program for the user to set a layer up, and takes the settings and what it made.</summary>
    Task SetUpAsync(string layer);
}
