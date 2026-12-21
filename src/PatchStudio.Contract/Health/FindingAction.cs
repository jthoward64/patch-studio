// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Projects;

namespace PatchStudio.Contract.Health;

/// <summary>What the host does to fix a finding when the user asks; the check never does it itself.</summary>
public closed record FindingAction;

/// <param name="Record">The record.</param>
/// <param name="RecordType">Its type's name, as <see cref="IRecordContext.RecordType"/> gives it.</param>
public sealed record OpenRecord(FormKey Record, string RecordType) : FindingAction;

/// <param name="Layer">The project's NPC Appearance layer, by its ID.</param>
/// <param name="Npcs">The NPCs to show in it, flagged for their FaceGen.</param>
public sealed record OpenNpcAppearance(string Layer, IReadOnlyList<FormKey> Npcs) : FindingAction;

/// <param name="Records">The records, selected together in the record list.</param>
public sealed record SelectRecords(IReadOnlyList<FormKey> Records) : FindingAction;

/// <param name="Layer">The project's layer, by its ID.</param>
public sealed record RerunLayer(string Layer) : FindingAction;

/// <param name="Layer">The layer to move, by its ID.</param>
/// <param name="Other">The layer it goes next to, by its ID.</param>
/// <param name="Above">Whether it goes above <paramref name="Other"/>, rather than below.</param>
public sealed record MoveLayer(string Layer, string Other, bool Above) : FindingAction;

/// <param name="Layer">The layer, by its ID.</param>
/// <param name="Setting">The setting to point out, as the layer's settings name it.</param>
public sealed record OpenLayerSettings(string Layer, string Setting) : FindingAction;

/// <param name="Tool">The tool.</param>
public sealed record AddToolLayer(Projects.ToolKind Tool) : FindingAction;

/// <summary>Has the project's BodySlide layer build these outfits, each chosen by itself, adding the layer when the project has none.</summary>
/// <param name="Outfits">The outfits.</param>
public sealed record ChooseOutfits(IReadOnlyList<BodySlideSet> Outfits) : FindingAction;

/// <summary>Adds a generated layer the host builds from the load order's own records, and builds it.</summary>
/// <param name="Kind">Which: <see cref="GeneratorKind.MergedLists"/> or <see cref="GeneratorKind.RestoredFields"/>.</param>
public sealed record AddGeneratedLayer(GeneratorKind Kind) : FindingAction;

/// <summary>Has Microsoft Defender leave alone the files <see cref="IMachine.FolderHelper"/> opens, asking the user to allow it.</summary>
public sealed record ExcludeFolderHelper : FindingAction;

/// <summary>A Recipe run of a type over only some records, made into a layer of its own.</summary>
/// <param name="Type">The <see cref="Contract.RecipeType.Id"/>.</param>
/// <param name="Records">The records it runs over.</param>
public sealed record RunRecipes(string Type, IReadOnlyList<FormKey> Records) : FindingAction
{
    /// <inheritdoc/>
    public bool Equals(RunRecipes? other) => other is not null && Type == other.Type && Records.SequenceEqual(other.Records);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Type, Records.Count);
}

/// <summary>Takes a rule out of the project.</summary>
/// <param name="Rule">The rule.</param>
public sealed record RemoveRule(Rules.Rule Rule) : FindingAction;
