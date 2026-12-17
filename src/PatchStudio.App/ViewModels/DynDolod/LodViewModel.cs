// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Sets how a DynDOLOD layer makes distant detail.</summary>
internal sealed class LodViewModel : ReactiveObject
{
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
    public LodViewModel(LodPreset preset, IReadOnlyList<string> worlds, LodSettings settings)
    {
        (_preset, _before) = (preset, settings);
        Qualities =
        [
            new(null, preset.Options.GetValueOrDefault(LodPreset.Quality) is { Length: > 0 } quality ? Formats.Format(Formats.LodQualityPreset, quality) : Strings.LodQualityDefault),
            new("Low", Strings.LodLow), new("Medium", Strings.LodMedium), new("High", Strings.LodHigh),
        ];
        Quality = Qualities.FirstOrDefault(q => q.Quality == settings.Quality) ?? Qualities[0];
        Options = [.. Switches.Select(s => new LodSwitchRow(s.Name, s.Tip, Value(s.Sets[0].Option) is { } value ? value == s.Sets[0].On : s.Default))];
        var on = (settings.Worlds ?? preset.On(worlds)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Worlds = [.. worlds.Select(w => new LodSwitchRow(w, null, on.Contains(w)))];
        All = ReactiveCommand.Create(() => Turn(true));
        None = ReactiveCommand.Create(() => Turn(false));
        Observable.Merge(Worlds.Select(w => w.WhenAnyValue(r => r.IsOn))).Subscribe(_ => this.RaisePropertyChanged(nameof(CanSave)));
    }

    public IReadOnlyList<LodQualityRow> Qualities { get; }

    public LodQualityRow Quality
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<LodSwitchRow> Options { get; }

    public IReadOnlyList<LodSwitchRow> Worlds { get; }

    public ReactiveCommand<Unit, Unit> All { get; }

    public ReactiveCommand<Unit, Unit> None { get; }

    /// <summary>Whether it is made for a world.</summary>
    public bool CanSave => Worlds.Any(w => w.IsOn);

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
            var now = _before with { Quality = Quality.Quality, Options = options, Worlds = Chosen() };
            // the rules are those of the quality, candles and glow they were loaded for
            return now.LoadsAs(_before) ? now : now with { Rules = null };
        }
    }

    private List<string>? Chosen()
    {
        List<string> on = [.. Worlds.Where(w => w.IsOn).Select(w => w.Name)];
        return on.SequenceEqual(_preset.On(Worlds.Select(w => w.Name))) ? null : on;
    }

    private string? Value(string option) => _before.Options.GetValueOrDefault(option) ?? _preset.Options.GetValueOrDefault(option);

    private void Turn(bool on)
    {
        foreach (var world in Worlds)
        {
            world.IsOn = on;
        }
    }
}
