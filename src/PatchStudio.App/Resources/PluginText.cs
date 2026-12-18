// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists.LoadOrder;

namespace PatchStudio.Resources;

/// <summary>Words for plugins that do not load.</summary>
internal static class PluginText
{
    /// <returns>The plugin and why it does not load.</returns>
    public static string Of(Plugin plugin) => plugin.Problem switch
    {
        PluginProblem.Unreadable => Formats.Format(Formats.PluginUnreadable, plugin.ModKey.FileName),
        PluginProblem.MasterNotLoaded => Formats.Format(Formats.PluginMasterNotLoaded, plugin.ModKey.FileName, plugin.Master?.FileName),
        _ => Formats.Format(Formats.PluginMissing, plugin.ModKey.FileName),
    };
}
