// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Sets how an xLODGen layer makes distant terrain.</summary>
internal sealed class TerrainViewModel
{
    /// <summary>How the window was left.</summary>
    public SaveChoice Saving { get; init; } = new(adding: false);

    private static readonly (string Name, string? Tip, string[] Options, string On, string Off)[] Switches =
    [
        (Strings.TerrainTextures, Strings.TerrainTexturesTip, ["TerrainBuildDiffuseTextures", "TerrainBuildNormalTextures"], "1", "0"),
        (Strings.TerrainBorders, Strings.TerrainBordersTip, ["TerrainProtectCellBorders"], "1", "0"),
        (Strings.TerrainBake, Strings.TerrainBakeTip, ["TerrainNormalBakeMaps"], "1", "0"),
        (Strings.TerrainSmall, Strings.TerrainSmallTip, [.. TerrainOptions.Levels.SelectMany(l => new[] { TerrainOptions.Of("DiffuseComp", l), TerrainOptions.Of("NormalComp", l) })], TerrainOptions.Small, TerrainOptions.Fine),
    ];

    private readonly TerrainSettings _before;
    private readonly bool[] _were;

    /// <param name="worlds">The worlds that can have it.</param>
    /// <param name="settings">What the layer sets so far.</param>
    public TerrainViewModel(IReadOnlyList<string> worlds, TerrainSettings settings)
    {
        _before = settings;
        Levels = [.. TerrainOptions.Levels.Select(l => new TerrainLevelRow(l, option => Value(TerrainOptions.Of(option, l))))];
        _were = [.. Switches.Select(s => s.Options.All(o => Value(o) == s.On))];
        Options = [.. Switches.Zip(_were, (s, on) => new SwitchRow(s.Name, s.Tip, on))];
        Worlds = new(worlds, Strings.WorldsAll, worlds, settings.Worlds);
    }

    public IReadOnlyList<TerrainLevelRow> Levels { get; }

    public IReadOnlyList<SwitchRow> Options { get; }

    public WorldChoice Worlds { get; }

    /// <summary>What it comes to; what the user set up in xLODGen itself stays.</summary>
    public TerrainSettings Settings
    {
        get
        {
            var options = new Dictionary<string, string>(_before.Options, StringComparer.Ordinal);
            // a switch left as it was can stand for a mix
            var switched = Switches.Select((s, i) => (Switch: s, Options[i].IsOn, Was: _were[i])).Where(s => s.IsOn != s.Was)
                .SelectMany(s => s.Switch.Options.Select(o => (Option: o, Value: s.IsOn ? s.Switch.On : s.Switch.Off)));
            foreach (var (option, value) in Levels.SelectMany(l => l.Sets).Concat(switched))
            {
                options.Remove(option);
                if (TerrainOptions.Start[option] != value)
                {
                    options[option] = value;
                }
            }
            return new() { Options = options, Worlds = Worlds.Custom };
        }
    }

    private string Value(string option) => _before.Options.GetValueOrDefault(option) ?? TerrainOptions.Start[option];
}
