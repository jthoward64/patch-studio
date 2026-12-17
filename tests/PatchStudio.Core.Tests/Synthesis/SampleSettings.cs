// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.Serialization;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis.Settings;
using Mutagen.Bethesda.WPF.Reflection.Attributes;
using Newtonsoft.Json;

namespace PatchStudio.Core.Tests.Synthesis;

internal enum Mood
{
    Merry,
    [EnumMember(Value = "very grim")] Grim,
}

internal sealed class Inner
{
    public int Depth { get; set; } = 1;
}

internal sealed class Branch
{
    public string Leaf { get; set; } = "";

    public Branch? Next { get; set; }
}

internal sealed class Listed
{
    public List<string> Names { get; set; } = ["one", "two"];
}

[ObjectNameMember(nameof(Called))]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "Newtonsoft.Json makes it as an entry of a list")]
internal sealed class Rule(string called)
{
    public string Note { get; set; } = "";

    public string Called { get; set; } = called;

    public List<int> Steps { get; set; } = [];
}

internal sealed class Collected
{
    public List<string> Names { get; set; } = ["one"];

    public HashSet<int> Counts { get; set; } = [3];

    public Inner[] Inners { get; set; } = [];

    public List<Rule>? Rules { get; set; }

    public Dictionary<Mood, float> Weights { get; set; } = new() { [Mood.Grim] = 2 };

    public Dictionary<string, Inner> Named { get; set; } = [];

    public Dictionary<int, string> Numbered { get; set; } = new() { [4] = "four" };

    public List<DateTime> Dates { get; set; } = [];
}

internal sealed class Linked
{
    public FormKey Form { get; set; }

    public FormKey? Maybe { get; set; }

    public FormLink<IKeywordGetter> Keyword { get; set; } = new();

    public IFormLinkGetter<IItemGetter> Item { get; set; } = new FormLink<IItemGetter>();

    public HashSet<IFormLinkGetter<IRaceGetter>> Races { get; set; } = [];

    public FormLinkInformation? Any { get; set; }

    public ModKey Plugin { get; set; }

    public ModKey? Other { get; set; }

    public HashSet<ModKey> Plugins { get; set; } = [];
}

internal sealed class Everything
{
    public bool On { get; set; }

    public sbyte Small { get; set; }

    public ulong Big { get; set; }

    public long Long { get; set; }

    [SettingName("Size"), Tooltip("How large")]
    public float Scale { get; set; }

    public float Reach { get; set; }

    public double Never { get; set; }

    public decimal Exact { get; set; }

    public int? Maybe { get; set; }

    public bool? Perhaps { get; set; }

    public string Text { get; set; } = "";

    [SynthesisSettingName("How it feels"), SynthesisTooltip("Pick one"), SynthesisDescription("It matters")]
    public Mood Mood { get; set; }

    [SynthesisIgnoreSetting]
    public int Hidden { get; set; }

    [JsonIgnore]
    public int Skipped { get; set; }

    [JsonProperty("other_name")]
    public int Renamed { get; set; }

    public DateTime When { get; set; }

    [JsonConverter(typeof(LoudConverter))]
    public Mood Oddly { get; set; }

    public int Fixed { get; } = 3;

    public Inner Nested { get; set; } = new();

    [MaintainOrder(2)]
    public int Second { get; set; }

    [MaintainOrder(1)]
    public int First { get; set; }
}

[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "Newtonsoft.Json makes it from the attribute naming it")]
internal sealed class LoudConverter : JsonConverter<Mood>
{
    public override Mood ReadJson(JsonReader reader, Type objectType, Mood existingValue, bool hasExistingValue, JsonSerializer serializer) =>
        Enum.Parse<Mood>(((string)reader.Value!).TrimEnd('!'));

    public override void WriteJson(JsonWriter writer, Mood value, JsonSerializer serializer) => writer.WriteValue($"{value}!");
}
