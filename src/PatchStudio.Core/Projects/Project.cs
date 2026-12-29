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
public sealed record Project(string Name, ModlistIdentity? Modlist, IReadOnlyList<RulesLayer> Layers, IReadOnlyList<StackItem> Stack)
{
    /// <summary>The ID <see cref="Of"/> gives its one layer.</summary>
    public const string FirstLayer = "1";

    /// <summary>The file each target writes, by target ID, without extension; a target not listed takes its default.</summary>
    public IReadOnlyDictionary<string, string> OutputNames { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Identifies the project wherever its folder or exports go; the Plugin export stamps it into its plugins' headers.</summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>Whether created records may take IDs from 0x001; null for Mutagen's rule for the game and header.</summary>
    public bool? LowerRange { get; init; }

    /// <summary>Whether the editor leaves the modlist's installed framework rule files unread; the project's own framework layers still apply.</summary>
    public bool PluginsOnly { get; init; }

    /// <summary>Whether builds of its layers keep what their next build can use.</summary>
    public bool CacheBuildData { get; init; } = true;

    /// <summary>What the editor IDs of outfits created from proposals start with; empty for nothing.</summary>
    public string OutfitPrefix { get; init; } = "";

    /// <summary>Each flagged record's review flag.</summary>
    public IReadOnlyDictionary<FormKey, FlagKind> Flags { get; init; } = new Dictionary<FormKey, FlagKind>();

    /// <summary>The suggested Traits the user dismissed, by qualified name, for each record with any; Recipes no longer suggest them there.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlySet<string>> Dismissals { get; init; } = new Dictionary<FormKey, IReadOnlySet<string>>();

    /// <summary>Health findings the user set aside, each once.</summary>
    public IReadOnlyList<Health.Acknowledgement> Acknowledged { get; init; } = [];

    /// <summary>Where the project's own forms stand in its exported plugins, given on the first export that carries each and kept.</summary>
    public IdRegistry Ids { get; init; } = IdRegistry.Empty;

    /// <summary>How the project was last exported; null before its first export.</summary>
    public ExportSettings? LastExport { get; init; }

    /// <summary>The files this session read the project from and saves it to; every version of it made from this one shares them.</summary>
    internal SavedFiles Saved { get; init; } = new();

    /// <summary>A project with one empty Plugin layer.</summary>
    public static Project New(string name, ModlistIdentity? modlist) => Of([], name, modlist);

    /// <summary>A project whose one Plugin layer holds what the actions leave.</summary>
    public static Project Of(IReadOnlyList<ProjectAction> actions, string name = "Project", ModlistIdentity? modlist = null) =>
        LayerEdits.Apply(new(name, modlist, [new RulesLayer(FirstLayer, name, EspWriter.Id)], [new LayerItem(FirstLayer)]), FirstLayer, actions);

    /// <summary>The enabled layers in game order, lowest first, those of one section in stack order.</summary>
    public IReadOnlyList<RulesLayer> Enabled(LayerOrder order) => InOrder(order, l => l.Enabled);

    /// <summary>Every layer, enabled or not, in game order, lowest first, those of one section in stack order.</summary>
    public IReadOnlyList<RulesLayer> InGameOrder(LayerOrder order) => InOrder(order, _ => true);

    private List<RulesLayer> InOrder(LayerOrder order, Func<LayerItem, bool> keep)
    {
        ArgumentNullException.ThrowIfNull(order);
        var byId = Layers.ToDictionary(l => l.Id, StringComparer.Ordinal);
        return [.. order.Of(StackOrder.Layers(Stack).Where(keep).Select(l => byId.GetValueOrDefault(l.Layer)).OfType<RulesLayer>())];
    }

    /// <summary>The project as actions replaying to it: each enabled layer's created records and rules in game order.</summary>
    public IReadOnlyList<ProjectAction> Actions(LayerOrder order) =>
    [
        .. Enabled(order).SelectMany(l => l.Created.Concat<ProjectAction>(l.Rules.Select(r => new AddRule(r) { Layer = new(l.Id, l.Framework) }))),
    ];

    /// <summary>The name a target writes its file under, without extension.</summary>
    /// <param name="target">The target's writer ID.</param>
    public string OutputName(string target) => Export.FileNames.Safe(OutputNames.GetValueOrDefault(target) ?? Name);

    /// <summary>The file name of its plugin, the first when it is split.</summary>
    public string PluginName => $"{OutputName(EspWriter.Id)}.esp";

    /// <summary>Whether the projects hold the same layers, stack and settings.</summary>
    public bool SameAs(Project other) =>
        Name == other.Name
        && Modlist == other.Modlist
        && LowerRange == other.LowerRange
        && PluginsOnly == other.PluginsOnly
        && CacheBuildData == other.CacheBuildData
        && OutfitPrefix == other.OutfitPrefix
        && LastExport == other.LastExport
        && Stack.SequenceEqual(other.Stack)
        && Layers.OrderBy(l => l.Id, StringComparer.Ordinal).SequenceEqual(other.Layers.OrderBy(l => l.Id, StringComparer.Ordinal))
        && Same(OutputNames, other.OutputNames)
        && Ids.SameAs(other.Ids)
        && Flags.Count == other.Flags.Count && Flags.All(f => other.Flags.GetValueOrDefault(f.Key) == f.Value)
        && Dismissals.Count == other.Dismissals.Count && Dismissals.All(d => other.Dismissals.TryGetValue(d.Key, out var traits) && traits.SetEquals(d.Value))
        && Acknowledged.ToHashSet().SetEquals(other.Acknowledged);

    private static bool Same(IReadOnlyDictionary<string, string> first, IReadOnlyDictionary<string, string> second) =>
        first.Count == second.Count && first.All(f => second.TryGetValue(f.Key, out var value) && f.Value == value);
}
