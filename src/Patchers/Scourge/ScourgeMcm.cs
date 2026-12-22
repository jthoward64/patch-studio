// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Scourge;

/// <summary>An MCM <c>config.json</c> with a page per set, laid out as SCOURGE's patch template lays out a race's Globals.</summary>
internal static class ScourgeMcm
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    /// <summary>The menu's folder under <c>MCM/Config</c>, which MCM requires to be its <c>modName</c>.</summary>
    public static string Folder(ModKey plugin) => plugin.Name;

    /// <param name="plugin">The plugin holding the Globals.</param>
    /// <param name="sets">The sets, a page each.</param>
    /// <param name="globals">The form each set's stat field is.</param>
    public static string Of(ModKey plugin, IReadOnlyList<ScourgeSet> sets, IReadOnlyDictionary<(string Set, NpcStat Stat, ScourgeField Field), FormKey> globals)
    {
        var config = new JsonObject
        {
            ["modName"] = Folder(plugin),
            ["displayName"] = plugin.Name,
            ["minMcmVersion"] = 2,
            ["pluginRequirements"] = new JsonArray(plugin.FileName.String),
            ["content"] = new JsonArray(new JsonObject { ["text"] = $"<p align='center'><font size='21'><b>{plugin.Name}</b></font></p>", ["html"] = true, ["type"] = "text" }),
            ["pages"] = new JsonArray([.. sets.Select(s => Page(s, globals))]),
        };
        return config.ToJsonString(Indented);
    }

    private static JsonObject Page(ScourgeSet set, IReadOnlyDictionary<(string Set, NpcStat Stat, ScourgeField Field), FormKey> globals)
    {
        JsonArray content =
        [
            new JsonObject
            {
                ["text"] = "Click me to reset all values on this page",
                ["type"] = "button",
                ["action"] = new JsonObject
                {
                    ["type"] = "CallGlobalFunction",
                    ["script"] = "SCOURGE_Native",
                    ["function"] = "SCOURGE_ResetGlobalsByName",
                    ["params"] = new JsonArray(set.Name),
                },
            },
        ];
        foreach (var (stat, range) in set.Ranges.OrderBy(r => ScourgeStats.Name(r.Key), StringComparer.Ordinal))
        {
            var label = Label(stat);
            string Form(ScourgeField field) => $"{globals[(set.Name, stat, field)].ModKey.FileName}|{globals[(set.Name, stat, field)].ID.ToString("X", CultureInfo.InvariantCulture)}";
            var (low, high, step) = Slider(stat);
            content.Add(new JsonObject { ["text"] = label, ["type"] = "section" });
            content.Add(Switcher($"Enable {label} Recalculation", Form(ScourgeField.Enable)));
            content.Add(Slider($"Minimum {label}", Math.Min(low, Math.Floor(range.Min)), Math.Max(high, Math.Ceiling(range.Min)), step, Form(ScourgeField.Min)));
            content.Add(Slider($"Maximum {label}", Math.Min(low, Math.Floor(range.Max)), Math.Max(high, Math.Ceiling(range.Max)), step, Form(ScourgeField.Max)));
            content.Add(Slider($"{label} Bias", 0, 1, 0.01, Form(ScourgeField.Bias)));
        }
        return new JsonObject { ["pageDisplayName"] = set.Title, ["content"] = content };
    }

    private static JsonObject Switcher(string text, string form) =>
        new() { ["text"] = text, ["type"] = "switcher", ["help"] = "", ["valueOptions"] = new JsonObject { ["sourceType"] = "GlobalValue", ["sourceForm"] = form } };

    private static JsonObject Slider(string text, double min, double max, double step, string form) => new()
    {
        ["text"] = text,
        ["type"] = "slider",
        ["help"] = "",
        ["valueOptions"] = new JsonObject { ["min"] = min, ["max"] = max, ["step"] = step, ["sourceType"] = "GlobalValue", ["sourceForm"] = form },
    };

    // as the template names each stat
    private static string Label(NpcStat stat) => stat switch
    {
        NpcStat.DamageResist => "Damage Resistance",
        NpcStat.ElectricResist => "Electric Resistance",
        NpcStat.EnergyResist => "Energy Resistance",
        NpcStat.FireResist => "Fire Resistance",
        NpcStat.FrostResist => "Frost Resistance",
        NpcStat.PoisonResist => "Poison Resistance",
        NpcStat.RadResist => "Radiation Resistance",
        NpcStat.RangedDamage => "Ranged Damage",
        NpcStat.SpeedMult => "Speed Multiplier",
        NpcStat.UnarmedDamage => "Unarmed Damage",
        _ => stat.ToString(),
    };

    // the template's slider for the stat's minimum and maximum
    private static (double Min, double Max, double Step) Slider(NpcStat stat) => stat switch
    {
        NpcStat.Scale => (0, 3, 0.1),
        NpcStat.RadResist => (0, 9999, 1),
        _ => (0, 1000, 1),
    };
}
