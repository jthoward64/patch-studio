// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>What building an NPC Appearance layer gives, worked out without writing anything.</summary>
/// <param name="Actions">What the layer's step does.</param>
/// <param name="Carried">The records whose fields its Edits carry.</param>
/// <param name="Files">The files to build, by the data path each goes to.</param>
/// <param name="Retargets">FaceGen meshes taken from another NPC, by their data path, with the texture paths each is to name instead.</param>
/// <param name="Problems">What the layer's log names.</param>
/// <param name="Read">The plugins and files the build depends on.</param>
public sealed record NpcFacePlan(
    IReadOnlyList<ProjectAction> Actions,
    IReadOnlyList<IMajorRecordGetter> Carried,
    IReadOnlyDictionary<string, GameFile> Files,
    IReadOnlyList<(string Nif, IReadOnlyDictionary<string, string> Textures)> Retargets,
    IReadOnlyList<Problem> Problems,
    IReadOnlyList<string> Read);
