// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Meta;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;

namespace PatchStudio.Patchers.Health;

/// <summary>Enabled plugins the game cannot load: not installed, unreadable, a master not active before them, past the last slot; and ones saved
/// with an older form version.</summary>
internal sealed class PluginsCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("plugins", Strings.CheckPluginsName, Strings.CheckPluginsDescription, Kinds: new Dictionary<string, string>
    {
        ["Missing"] = Strings.KindPluginNotInstalled,
        ["Unreadable"] = Strings.KindPluginUnreadable,
        ["MasterNotListed"] = Strings.KindMasterNotListed,
        ["MasterDisabled"] = Strings.KindMasterDisabled,
        ["MasterCannotLoad"] = Strings.KindMasterCannotLoad,
        ["MasterLater"] = Strings.KindMasterLater,
        ["TooManyFull"] = Strings.KindTooManyFull,
        ["TooManyLight"] = Strings.KindTooManyLight,
        ["OldFormVersion"] = Strings.KindOldFormVersion,
    });

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var listed = ask.Modlist.Plugins;
        var byKey = listed.GroupBy(p => p.Plugin).ToDictionary(g => g.Key, g => g.First());
        var active = listed.Where(p => p.Active).ToList();
        var light = active.Where(p => p.Header?.Light is true).ToList();
        var full = active.Except(light).ToList();
        List<Finding> findings =
        [
            .. listed.Where(p => p.Enabled && p.Problem is not null).Select(p => Of(p, byKey)),
            .. Over(full, PluginSlots.Full, "TooManyFull", Strings.FormatPluginsTooManyFull),
            .. Over(light, PluginSlots.Light, "TooManyLight", Strings.FormatPluginsTooManyLight),
            .. ask.Modlist.Release == GameRelease.SkyrimSE
                ? active.Where(p => p.Header?.FormVersion < GameConstants.SkyrimSE.DefaultFormVersion).Select(p => Found(
                    HealthLevel.Warning, "OldFormVersion", Strings.FormatPluginOldFormVersion(p.Plugin.FileName.String, p.Header!.FormVersion!.Value, GameConstants.SkyrimSE.DefaultFormVersion!.Value), p.Plugin))
                : [],
        ];
        var counts = Strings.FormatCheckPluginsSlots(full.Count, PluginSlots.Full, light.Count, PluginSlots.Light);
        return new HealthResult(findings.Count == 0 ? Strings.FormatCheckPluginsOk(counts) : Strings.FormatCheckPluginsFound(counts), findings);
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

    // the plugins past the last slot, which the game does not load
    private static IEnumerable<Finding> Over(List<ListedPlugin> plugins, int slots, string code, Func<object?, object?, string> text) =>
        plugins.Count <= slots ? [] : [Found(HealthLevel.Problem, code, text(plugins.Count, slots), [.. plugins.Skip(slots).Select(p => p.Plugin)])];

    private static Finding Found(HealthLevel level, string code, string text, params ModKey[] plugins) =>
        new(level, code, new PatcherText(text), [.. plugins.Select(p => new PluginSubject(p))]);
}
