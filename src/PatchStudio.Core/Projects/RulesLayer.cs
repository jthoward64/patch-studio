// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Projects;

/// <summary>A layer of the project: its rules and the records it creates as they stand, written by one target; made by hand, or by a run when
/// <see cref="Run"/> says which.</summary>
/// <param name="Id">Stable for the layer's life; names its file.</param>
/// <param name="Name">What the user calls it.</param>
/// <param name="Target">The ID of the writer that writes it, such as <see cref="Export.EspWriter.Id"/>.</param>
/// <param name="Rules">Its rules in order; a later rule's change to a part wins over an earlier one's.</param>
/// <param name="Created">The records it creates.</param>
public sealed record RulesLayer(string Id, string Name, string Target, IReadOnlyList<Rule> Rules, IReadOnlyList<CreateRecord> Created)
{
    /// <summary>An empty layer.</summary>
    public RulesLayer(string id, string name, string target)
        : this(id, name, target, [], [])
    {
    }

    /// <summary>What made it, for a generated layer, whose content changes only by running again; null for a layer made by hand.</summary>
    public LayerRun? Run { get; init; }

    /// <summary>The records a generated layer stores, whose fields its <see cref="Contract.Edits.CarryField"/> Edits carry; none for most layers.</summary>
    public IReadOnlyList<Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter> Carried { get; init; } = [];

    /// <summary>The files besides records a generated layer's run wrote, which export writes beside the plugin; none
    /// for most layers.</summary>
    public LayerFiles Files { get; init; } = LayerFiles.None;

    /// <summary>The files what made a generated layer keeps from one run to the next, such as its own settings or cache, which no export writes.</summary>
    public LayerFiles State { get; init; } = LayerFiles.None;

    /// <summary>What a BodySlide layer has built; null for any other layer.</summary>
    public OutfitChoices? Outfits { get; init; }

    /// <summary>The faces an NPC Appearance layer gives; null for any other layer.</summary>
    public NpcFaceChoices? Faces { get; init; }

    /// <summary>How a PGPatcher layer patches meshes; null for any other layer.</summary>
    public MeshPatching? Patching { get; init; }

    /// <summary>Which behavior patches a Pandora layer applies; null for any other layer.</summary>
    public BehaviorPatching? Behaviors { get; init; }

    /// <summary>How a DynDOLOD layer makes distant detail; null for any other layer.</summary>
    public LodSettings? Lod { get; init; }

    /// <summary>Which derived layer it is; null for other layers.</summary>
    public DerivedLayer? Derived { get; init; }

    /// <summary>Which fields a Restored Fields layer gives back, as changes from the default; the default with none.</summary>
    public FieldPicks Picks { get; init; } = FieldPicks.Default;

    /// <summary>How an xLODGen layer makes distant terrain; null for any other layer.</summary>
    public TerrainSettings? Terrain { get; init; }

    /// <summary>How a grass cache layer makes the cache; null for any other layer.</summary>
    public GrassSettings? Grass { get; init; }

    /// <summary>Which mods' voice files a LipGenerator layer makes lip data for; null for any other layer.</summary>
    public LipChoices? Lips { get; init; }

    /// <summary>Which silent lines an xVASynth layer makes voice files for; null for any other layer.</summary>
    public VoiceChoices? Voices { get; init; }

    /// <summary>The program that made it; null for a layer no tool made.</summary>
    public Contract.Projects.ToolKind? Tool => Outfits is not null ? Contract.Projects.ToolKind.BodySlide : Lips is not null ? Contract.Projects.ToolKind.LipGenerator
        : Voices is not null ? Contract.Projects.ToolKind.XVaSynth : Run is { } run ? ToolGenerator.ToolOf(run.Generator) : null;

    /// <summary>Whether a run builds all its files at once, so they count only together.</summary>
    public bool BuildsWhole => Patching is not null || Behaviors is not null || Lod is not null || Terrain is not null || Grass is not null || Faces is not null;

    /// <summary>Whether its files are built into the exported mod, which holds the only copy of them.</summary>
    public bool Builds => Outfits is not null || Lips is not null || Voices is not null || BuildsWhole;

    /// <summary>Whether it is made by hand, and Edits go into it.</summary>
    public bool TakesEdits => Run is null && !Builds;

    /// <summary>Everything it holds on disk, by the name of the folder for it.</summary>
    internal IEnumerable<(string Name, LayerFiles Files)> Held => new[] { (FilesName, Files), (StateName, State) }.Where(h => h.Item2.Count > 0);

    internal const string FilesName = "files";

    internal const string StateName = "state";

    /// <summary>What the layer leaves out of what its rules do, kept through reruns.</summary>
    public IReadOnlyList<MaskEntry> Mask { get; init; } = [];

    /// <summary>The ID of the framework writer that writes it, whose framework applies it in game; null when a plugin holds it.</summary>
    public string? Framework => Target == Export.EspWriter.Id ? null : Target;

    /// <inheritdoc/>
    public bool Equals(RulesLayer? other) =>
        other is not null && Id == other.Id && Name == other.Name && Target == other.Target && Rules.SequenceEqual(other.Rules) && Created.SequenceEqual(other.Created)
        && Equals(Run, other.Run) && Equals(Outfits, other.Outfits) && Equals(Faces, other.Faces) && Equals(Patching, other.Patching) && Equals(Behaviors, other.Behaviors) && Equals(Lod, other.Lod) && Derived == other.Derived && Picks.Equals(other.Picks) && Equals(Terrain, other.Terrain) && Equals(Grass, other.Grass) && Equals(Lips, other.Lips) && Equals(Voices, other.Voices)
        && Mask.SequenceEqual(other.Mask)
        && Carried.Count == other.Carried.Count && Carried.Zip(other.Carried).All(p => ReferenceEquals(p.First, p.Second) || p.First.Equals(p.Second))
        && Files.Equals(other.Files) && State.Equals(other.State);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Id, Name, Target, Rules.Count, Created.Count);
}
