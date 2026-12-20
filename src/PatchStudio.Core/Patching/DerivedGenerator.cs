// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What a derived layer gives, built again whole from the load order, so out of date when a plugin changes.</summary>
public sealed class DerivedGenerator : IGenerator
{
    private static readonly IReadOnlyDictionary<DerivedLayer, DerivedGenerator> All = new Dictionary<DerivedLayer, DerivedGenerator>
    {
        [DerivedLayer.MergedLists] = new(DerivedLayer.MergedLists, "merged-lists", "1", GeneratorKind.MergedLists),
        [DerivedLayer.RestoredFields] = new(DerivedLayer.RestoredFields, "restored-fields", "1", GeneratorKind.RestoredFields),
    };

    private DerivedGenerator(DerivedLayer layer, string id, string version, GeneratorKind kind) => (Layer, Id, Version, Kind) = (layer, id, version, kind);

    public DerivedLayer Layer { get; }

    /// <summary>Its runs' <see cref="LayerRun.Generator"/>.</summary>
    public string Id { get; }

    /// <summary>Changes when the same load order would be built otherwise.</summary>
    public string Version { get; }

    public GeneratorKind Kind { get; }

    public bool Reruns => true;

    public static DerivedGenerator Of(DerivedLayer layer) => All[layer];

    /// <summary>The generator making runs named so; null for another.</summary>
    public static DerivedGenerator? For(string generator) => All.Values.FirstOrDefault(g => g.Id == generator);

    /// <summary>The derived layer that a finding's kind of generated layer is; null for a kind no derived layer is.</summary>
    public static DerivedLayer? LayerOf(GeneratorKind kind) => All.Values.FirstOrDefault(g => g.Kind == kind)?.Layer;

    string? IGenerator.Version(LayerRun run) => Version;

    public IReadOnlyList<Superseded> StillActive(LayerRun run, IModlistContext read, GameData data, IReadOnlyList<LayerRun> runs) => [];

    /// <summary>What a build gives the layer, reading the session's active plugins.</summary>
    /// <param name="session">The open project.</param>
    /// <param name="name">The layer's name.</param>
    /// <param name="actions">The rules it holds.</param>
    /// <param name="carried">The records its rules carry fields from.</param>
    public GeneratedStep Step(ProjectSession session, string name, IReadOnlyList<ProjectAction> actions, IReadOnlyList<Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter> carried)
    {
        ArgumentNullException.ThrowIfNull(session);
        var run = new LayerRun(Id, Version, new Dictionary<string, object>(StringComparer.Ordinal), DateTimeOffset.Now)
        {
            Inputs = session.FileInputs(session.Records.Data.LoadOrder.Active.Select(p => p.ModKey.FileName.String)),
        };
        return new GeneratedStep(name, EspWriter.Id, run, actions) { Carried = carried };
    }
}
