// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;

namespace PatchStudio.Patchers.Health;

/// <summary>Enabled plugins the game cannot load: not installed, unreadable, or a master not active before them.</summary>
internal sealed class PluginsCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("plugins", Strings.CheckPluginsName, Strings.CheckPluginsDescription);

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var listed = ask.Modlist.Plugins;
        var byKey = listed.GroupBy(p => p.Plugin).ToDictionary(g => g.Key, g => g.First());
        List<Finding> findings = [.. listed.Where(p => p.Enabled && p.Problem is not null).Select(p => Of(p, byKey))];
        return findings.Count == 0 ? HealthResult.Ok(Strings.CheckPluginsOk) : new HealthResult(Strings.CheckPluginsFound, findings);
    }

    private static Finding Of(ListedPlugin plugin, Dictionary<ModKey, ListedPlugin> byKey)
    {
        var name = plugin.Plugin.FileName.String;
        if (plugin is not { Problem: PluginProblem.MasterNotLoaded, Master: { } master })
        {
            return plugin.Problem == PluginProblem.Missing
                ? Found(HealthLevel.Warning, "Missing", Strings.FormatPluginNotInstalled(name), plugin.Plugin)
                : Found(HealthLevel.Problem, "Unreadable", Strings.FormatPluginUnreadable(name), plugin.Plugin);
        }
        var needed = master.FileName.String;
        return byKey.GetValueOrDefault(master) switch
        {
            null => Found(HealthLevel.Problem, "MasterNotListed", Strings.FormatPluginMasterNotListed(name, needed), plugin.Plugin, master),
            { Enabled: false } => Found(HealthLevel.Problem, "MasterDisabled", Strings.FormatPluginMasterDisabled(name, needed), plugin.Plugin, master),
            { Problem: not null } => Found(HealthLevel.Problem, "MasterCannotLoad", Strings.FormatPluginMasterCannotLoad(name, needed), plugin.Plugin, master),
            _ => Found(HealthLevel.Problem, "MasterLater", Strings.FormatPluginMasterLater(name, needed), plugin.Plugin, master),
        };
    }

    private static Finding Found(HealthLevel level, string code, string text, params ModKey[] plugins) =>
        new(level, code, new PatcherText(text), [.. plugins.Select(p => new PluginSubject(p))]);
}
