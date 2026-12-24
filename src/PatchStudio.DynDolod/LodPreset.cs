// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Projects;

namespace PatchStudio.DynDolod;

/// <summary>A preset file of DynDOLOD or TexGen: its options by name, worlds among them, and its mesh rules.</summary>
/// <param name="Options">The options in order.</param>
/// <param name="Rules">The rules without their numbers, first matched first.</param>
public sealed record LodPreset(IReadOnlyDictionary<string, string> Options, IReadOnlyList<string> Rules)
{
    /// <summary>The option that names the quality its rules are for.</summary>
    public const string Quality = "Preset";

    internal const string OutputPath = "OutputPath";

    private const string Rule = "LODGen";

    private const string RulesSection = "[Skyrim LODGen]";

    // the options that choose among the rules a quality has
    private static readonly string[] Choosing = ["LoadCandles", "LoadFXGlow"];

    /// <summary>One that sets nothing.</summary>
    public static LodPreset Empty { get; } = new(new Dictionary<string, string>(), []);

    /// <param name="path">The file; one that is not there sets nothing.</param>
    public static LodPreset Read(string path)
    {
        if (!File.Exists(path))
        {
            return Empty;
        }
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var rules = new SortedDictionary<int, string>();
        foreach (var line in File.ReadLines(path))
        {
            if (line.Split('=', 2) is not [var name, var value] || name.StartsWith(';', StringComparison.Ordinal))
            {
                continue;
            }
            if (name.StartsWith(Rule, StringComparison.Ordinal) && int.TryParse(name.AsSpan(Rule.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number) && value.Contains(',', StringComparison.Ordinal))
            {
                rules[number] = value;
            }
            else
            {
                options[name.Trim()] = value.Trim();
            }
        }
        return new(options, [.. rules.Values]);
    }

    /// <summary>The worlds it is on for; DynDOLOD takes one a preset does not name as on.</summary>
    /// <param name="worlds">The worlds that can have distant detail.</param>
    public IEnumerable<string> On(IEnumerable<string> worlds) => worlds.Where(w => Options.GetValueOrDefault(w, "1") == "1");

    /// <summary>With what a layer sets over it. Without rules the quality has to be chosen in DynDOLOD, which loads them.</summary>
    /// <param name="settings">What the layer sets.</param>
    /// <param name="worlds">The worlds that can have distant detail.</param>
    internal LodPreset With(LodSettings settings, IReadOnlyCollection<string> worlds)
    {
        var options = Over(settings.Options);
        var on = (settings.Worlds ?? On(worlds)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var world in worlds)
        {
            options[world] = on.Contains(world) ? "1" : "0";
        }
        if (settings.Quality is { } quality)
        {
            options[Quality] = quality;
        }
        return new(options, settings.Rules ?? (Choosing.Append(Quality).All(o => options.GetValueOrDefault(o) == Options.GetValueOrDefault(o)) ? Rules : []));
    }

    /// <summary>Whether DynDOLOD loads the same rules for both.</summary>
    /// <param name="one">One layer's settings.</param>
    /// <param name="other">The other's.</param>
    public static bool LoadSameRules(LodSettings one, LodSettings other)
    {
        ArgumentNullException.ThrowIfNull(one);
        ArgumentNullException.ThrowIfNull(other);
        return one.Quality == other.Quality && Choosing.All(o => one.Options.GetValueOrDefault(o) == other.Options.GetValueOrDefault(o));
    }

    /// <summary>A layer's settings with what this sets filled in under them.</summary>
    /// <param name="settings">What the layer sets.</param>
    public LodSettings Under(LodSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings with { Quality = settings.Quality ?? Options.GetValueOrDefault(Quality), Options = Over(settings.Options) };
    }

    /// <summary>What a layer has to set over others for DynDOLOD and TexGen to start with these.</summary>
    /// <param name="texGen">TexGen's.</param>
    /// <param name="before">DynDOLOD's it is set over.</param>
    /// <param name="texGenBefore">TexGen's it is set over.</param>
    /// <param name="worlds">The worlds that can have distant detail.</param>
    internal LodSettings Over(LodPreset texGen, LodPreset before, LodPreset texGenBefore, IReadOnlyCollection<string> worlds)
    {
        var known = worlds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var on = On(worlds).ToList();
        var quality = Options.GetValueOrDefault(Quality);
        var settings = new LodSettings
        {
            Quality = quality == before.Options.GetValueOrDefault(Quality) ? null : quality,
            Worlds = on.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(before.On(worlds)) ? null : on,
            Options = Others(this, before, o => o != Quality && !known.Contains(o)),
            TexGen = Others(texGen, texGenBefore, _ => true),
        };
        return before.With(settings, worlds).Rules.SequenceEqual(Rules) ? settings : settings with { Rules = Rules };
    }

    private static Dictionary<string, string> Others(LodPreset now, LodPreset before, Func<string, bool> counts) =>
        now.Options.Where(o => o.Key != OutputPath && counts(o.Key) && before.Options.GetValueOrDefault(o.Key) != o.Value).ToDictionary(StringComparer.Ordinal);

    /// <summary>With other options over it, and no folder to write to, so that it takes the one beside it.</summary>
    internal Dictionary<string, string> Over(IReadOnlyDictionary<string, string> set)
    {
        static bool Kept(KeyValuePair<string, string> option) => !option.Key.AsSpan().Trim().Equals(OutputPath, StringComparison.OrdinalIgnoreCase);
        var options = Options.Where(Kept).ToDictionary(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in set.Where(Kept))
        {
            options[name.Trim()] = value;
        }
        return options;
    }

    internal void Write(string path, string section)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllLines(path, [$"[{section}]", .. OptionLines.Of(Options), "", RulesSection, .. Rules.Where(OptionLines.One).Select((r, i) => $"{Rule}{i + 1}={r}")]);
    }
}
