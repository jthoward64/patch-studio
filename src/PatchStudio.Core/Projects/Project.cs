// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Export;

namespace PatchStudio.Core.Projects;

/// <summary>A stack of layers patching a modlist's records, and how its output is named: what a project stores.</summary>
/// <param name="Name">What the user calls the project; output names default from it.</param>
/// <param name="Modlist">The modlist it patches; null for none bound.</param>
/// <param name="Layers">Every layer, in no order; <paramref name="Stack"/> orders them.</param>
/// <param name="Stack">The layers in game order, lowest first, in folders.</param>
/// <param name="ActiveLayer">The ID of the layer edits go into; null for none.</param>
public sealed record Project(string Name, ModlistIdentity? Modlist, IReadOnlyList<RulesLayer> Layers, IReadOnlyList<StackItem> Stack, string? ActiveLayer)
{
    /// <summary>The ID <see cref="Of"/> gives its one layer.</summary>
    public const string FirstLayer = "1";

    /// <summary>The file each target writes, by target ID, without extension; a target not listed takes its default.</summary>
    public IReadOnlyDictionary<string, string> OutputNames { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>The plugin the Plugin target's block loads after; null for the end of the load order.</summary>
    public ModKey? PluginAnchor { get; init; }

    /// <summary>Whether created records may take IDs from 0x001; null for Mutagen's rule for the game and header.</summary>
    public bool? LowerRange { get; init; }

    /// <summary>Each flagged record's review flag.</summary>
    public IReadOnlyDictionary<FormKey, FlagKind> Flags { get; init; } = new Dictionary<FormKey, FlagKind>();

    /// <summary>The suggested Traits the user dismissed, by qualified name, for each record with any; Recipes no longer suggest them there.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlySet<string>> Dismissals { get; init; } = new Dictionary<FormKey, IReadOnlySet<string>>();

    /// <summary>The ID each keyword no plugin defines takes in a plugin export, by editor ID, given on the first export that needs it and kept.</summary>
    public IReadOnlyDictionary<string, uint> KeywordIds { get; init; } = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);

    /// <summary>A project with one empty Plugin layer, active.</summary>
    public static Project New(string name, ModlistIdentity? modlist) => Of([], name, modlist);

    /// <summary>A project whose one Plugin layer, active, holds what the actions leave.</summary>
    public static Project Of(IReadOnlyList<ProjectAction> actions, string name = "Project", ModlistIdentity? modlist = null) =>
        LayerEdits.Apply(new(name, modlist, [new RulesLayer(FirstLayer, name, EspWriter.Id)], [new LayerItem(FirstLayer)], FirstLayer), FirstLayer, actions);

    /// <summary>The enabled layers in game order, lowest first.</summary>
    public IReadOnlyList<RulesLayer> Enabled
    {
        get
        {
            var byId = Layers.ToDictionary(l => l.Id, StringComparer.Ordinal);
            return [.. StackOrder.Layers(Stack).Where(l => l.Enabled).Select(l => byId.GetValueOrDefault(l.Layer)).OfType<RulesLayer>()];
        }
    }

    /// <summary>The project as actions replaying to it: each enabled layer's created records and rules in game order, then the flags.</summary>
    public IReadOnlyList<ProjectAction> Actions =>
    [
        .. Enabled.SelectMany(l => l.Created.Concat<ProjectAction>(l.Rules.Select(r => new AddRule(r) { Layer = new(l.Id, l.Framework) }))),
        .. Flags.GroupBy(f => f.Value).OrderBy(g => g.Key).Select(g => new SetFlag(g.Key, [.. g.Select(f => f.Key).OrderBy(k => k.ToString(), StringComparer.Ordinal)])),
    ];

    /// <summary>The name a target writes its file under, without extension.</summary>
    /// <param name="target">The target's writer ID.</param>
    public string OutputName(string target) => OutputNames.GetValueOrDefault(target) ?? Name;

    /// <summary>The layer edits go into.</summary>
    public RulesLayer? Active => Layers.FirstOrDefault(l => l.Id == ActiveLayer);

    /// <summary>Whether the projects hold the same layers, stack and settings.</summary>
    public bool SameAs(Project other) =>
        Name == other.Name
        && Modlist == other.Modlist
        && ActiveLayer == other.ActiveLayer
        && PluginAnchor == other.PluginAnchor
        && LowerRange == other.LowerRange
        && Stack.SequenceEqual(other.Stack)
        && Layers.OrderBy(l => l.Id, StringComparer.Ordinal).SequenceEqual(other.Layers.OrderBy(l => l.Id, StringComparer.Ordinal))
        && Same(OutputNames, other.OutputNames, StringComparer.Ordinal)
        && Same(KeywordIds, other.KeywordIds, EqualityComparer<uint>.Default)
        && Flags.Count == other.Flags.Count && Flags.All(f => other.Flags.GetValueOrDefault(f.Key) == f.Value)
        && Dismissals.Count == other.Dismissals.Count && Dismissals.All(d => other.Dismissals.TryGetValue(d.Key, out var traits) && traits.SetEquals(d.Value));

    private static bool Same<T>(IReadOnlyDictionary<string, T> first, IReadOnlyDictionary<string, T> second, IEqualityComparer<T> values) =>
        first.Count == second.Count && first.All(f => second.TryGetValue(f.Key, out var value) && values.Equals(f.Value, value));
}
