// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Adds layers a program makes for far away, changes their settings, and runs it for them.</summary>
internal interface ILodRunner
{
    /// <summary>Asks for the settings, then adds a layer with them.</summary>
    Task AddAsync();

    /// <summary>Asks again for the settings of a layer.</summary>
    Task ChooseAsync(string layer);

    /// <summary>Runs the program for a layer with no window shown.</summary>
    Task BuildAsync(string layer);

    /// <summary>Opens the program for the user to set a layer up, and takes the settings and what it made.</summary>
    Task SetUpAsync(string layer);
}
