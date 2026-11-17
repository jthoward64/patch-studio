// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A plugin the record list can be narrowed to, with how many of its records are listed.</summary>
/// <param name="Plugin">The plugin that creates the records; null for every plugin.</param>
/// <param name="Label">What the user sees.</param>
internal sealed record PluginChoice(ModKey? Plugin, string Label);
