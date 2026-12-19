// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Sets how a DynDOLOD layer makes distant detail.</summary>
internal sealed class LodViewModel : ReactiveObject
{
    /// <summary>How the window was left.</summary>
    public SaveChoice Saving { get; init; } = new(adding: false);

    // what each has in a preset when it is on and when it is off
    private static readonly (string Name, string? Tip, (string Option, string On, string Off)[] Sets, bool Default)[] Switches =
    [
        (Strings.LodTrees, null, [("UltraTreeLOD", "1", "0"), ("DoTreeLOD", "0", "1")], false),
        (Strings.LodGrass, Strings.LodGrassTip, [("DoGrass", "1", "0")], false),
        (Strings.LodDynamic, null, [("DoDynamicLOD", "1", "0")], true),
        (Strings.LodCandles, null, [("LoadCandles", "1", "0")], false),
        (Strings.LodGlow, null, [("LoadFXGlow", "1", "0")], false),
        (Strings.LodOcclusion, Strings.LodOcclusionTip, [("DoOcclusion", "1", "0")], true),
        (Strings.LodSeasons, Strings.LodSeasonsTip, [("DoSeasons", "1", "0")], false),
    ];

    private readonly LodPreset _preset;
    private readonly LodSettings _before;

    /// <param name="preset">The preset DynDOLOD has.</param>
    /// <param name="worlds">The worlds it offers.</param>
    /// <param name="settings">What the layer sets over it so far.</param>
    /// <param name="hints">What was found to say options should be, by option.</param>
    public LodViewModel(LodPreset preset, IReadOnlyList<string> worlds, LodSettings settings, IReadOnlyDictionary<string, SwitchHint>? hints = null)
    {
        (_preset, _before) = (preset, settings);
        Qualities =
        [
            new(null, preset.Options.GetValueOrDefault(LodPreset.Quality) is { Length: > 0 } quality ? Formats.Format(Formats.LodQualityPreset, quality) : Strings.LodQualityDefault),
            new("Low", Strings.LodLow), new("Medium", Strings.LodMedium), new("High", Strings.LodHigh),
        ];
        Quality = Qualities.FirstOrDefault(q => q.Quality == settings.Quality) ?? Qualities[0];
        Options = [.. Switches.Select(s => new SwitchRow(s.Name, s.Tip, Value(s.Sets[0].Option) is { } value ? value == s.Sets[0].On : s.Default, hints?.GetValueOrDefault(s.Sets[0].Option), s.Sets[0].Option))];
        Worlds = new(worlds, Strings.WorldsPreset, preset.On(worlds), settings.Worlds);
    }

    public IReadOnlyList<LodQualityRow> Qualities { get; }

    public LodQualityRow Quality
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<SwitchRow> Options { get; }

    public WorldChoice Worlds { get; }

    /// <summary>What it comes to; what the user set up in DynDOLOD itself stays.</summary>
    public LodSettings Settings
    {
        get
        {
            var options = new Dictionary<string, string>(_before.Options, StringComparer.Ordinal);
            foreach (var (row, (option, on, off)) in Options.Zip(Switches).SelectMany(o => o.Second.Sets.Select(s => (o.First, s))))
            {
                var value = row.IsOn ? on : off;
                options.Remove(option);
                if (_preset.Options.GetValueOrDefault(option) != value)
                {
                    options[option] = value;
                }
            }
            var now = _before with { Quality = Quality.Quality, Options = options, Worlds = Worlds.Custom };
            // the rules are those of the quality, candles and glow they were loaded for
            return LodPreset.LoadSameRules(now, _before) ? now : now with { Rules = null };
        }
    }

    private string? Value(string option) => _before.Options.GetValueOrDefault(option) ?? _preset.Options.GetValueOrDefault(option);
}
