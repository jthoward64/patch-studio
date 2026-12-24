// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <param name="Trait">Its qualified name.</param>
public sealed record TraitMissing(string Trait) : Problem;

/// <summary>A patcher that threw making the Edits of the Traits applied to a record, which are left out.</summary>
/// <param name="Patcher">The patcher's name.</param>
/// <param name="Record">The record.</param>
/// <param name="RecordType">As <see cref="IRecordContext.RecordType"/> names it.</param>
/// <param name="Error">What it threw.</param>
public sealed record TraitsFailed(string Patcher, FormKey Record, string RecordType, Problem Error) : Problem;

/// <summary>A layer holding Edits its writer cannot express, which the export leaves out.</summary>
/// <param name="Layer">The layer's name.</param>
/// <param name="Writer">Its writer; named by its ID alone when not installed.</param>
/// <param name="Edits">The Edits.</param>
public sealed record LayerCannotExpress(string Layer, WriterInfo Writer, IReadOnlyList<Contract.Edits.Edit> Edits) : Problem
{
    public bool Equals(LayerCannotExpress? other) => base.Equals(other) && Layer == other.Layer && Writer == other.Writer && Edits.SequenceEqual(other.Edits);

    public override int GetHashCode() => HashCode.Combine(Layer, Writer, Edits.Count);
}

/// <summary>A framework layer whose writer wrote files it did not say it wrote, or said it wrote files it did not, which the frameworks do not read
/// back.</summary>
/// <param name="Layer">The layer's name.</param>
/// <param name="Files">The files, as data paths.</param>
public sealed record WrittenFilesDiffer(string Layer, IReadOnlyList<string> Files) : Problem
{
    public bool Equals(WrittenFilesDiffer? other) => base.Equals(other) && Layer == other.Layer && Files.SequenceEqual(other.Files);

    public override int GetHashCode() => HashCode.Combine(Layer, Files.Count);
}

/// <summary>A layer standing in for mods, plugins or files the modlist still has active, so the game applies them as well.</summary>
/// <param name="Layer">The layer's name.</param>
/// <param name="Items">What is still active, each with the mod installing it; all for one reason.</param>
/// <param name="Records">How many records the layer reaches, which what is still active reaches again.</param>
public sealed record LayerSupersedes(string Layer, IReadOnlyList<Superseded> Items, int Records) : Problem
{
    public bool Equals(LayerSupersedes? other) => base.Equals(other) && Layer == other.Layer && Records == other.Records && Items.SequenceEqual(other.Items);

    public override int GetHashCode() => HashCode.Combine(Layer, Items.Count, Records);
}

/// <summary>A generated layer kept its type, as the new one cannot hold all it holds and its content changes only by running again.</summary>
/// <param name="Layer">The layer's name.</param>
/// <param name="Target">The type refused.</param>
public sealed record GeneratedKeepsType(string Layer, WriterInfo Target) : Problem;

/// <summary>A record the project names that the modlist no longer has.</summary>
public sealed record RecordGone(FormKey Record) : Problem;

/// <summary>A rule that names no records or record types, so it is left out.</summary>
public sealed record RuleWithoutTargets : Problem;

/// <summary>A record the project created whose type cannot stand in a plugin of its own.</summary>
/// <param name="Record">The record.</param>
/// <param name="EditorId">The editor ID the user gave it.</param>
/// <param name="RecordType">As <see cref="IRecordContext.RecordType"/> names it.</param>
public sealed record CannotCreate(FormKey Record, string? EditorId, string RecordType) : Problem;
