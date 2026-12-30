// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Patching;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Workspaces;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>A face an NPC can take, in focus: drawn as its FaceGen head over the body it is made for, its fields those of the NPC.</summary>
/// <param name="npc">The NPC.</param>
/// <param name="option">The face, as a plugin gives it.</param>
/// <param name="face">The NPC whose face it is: the NPC itself, or another whose face it takes.</param>
/// <param name="queries">Reads it.</param>
internal sealed class NpcOptionSubject(RecordSubject npc, NpcOption option, FormKey face, ProjectQueries queries) : ISubject
{
    private readonly Lazy<Task<(ModelFile? Head, IReadOnlyList<ModelFile> Body)?>> _files = new(() => queries.NpcFaceAsync(face, option.Plugin, option.FaceGenMod));

    public object Key { get; } = (npc.Key, option.Plugin, face);

    public object? Look => null;

    public string Name => npc.Name;

    public string Title => $"{npc.Title}  {option.Plugin.FileName}";

    public Task<InspectedRecord?> InspectAsync() => npc.InspectAsync();

    public Task<InspectedRecord?> CompareAsync() => npc.CompareAsync();

    public Task<RecordPreviews> PreviewAsync() => npc.PreviewAsync();

    public async Task<IReadOnlyList<ModelInfo>> ModelsAsync() => await _files.Value.ConfigureAwait(false) is { Head: { } head } ? [await queries.ModelAsync(head).ConfigureAwait(false)] : [];

    public async Task<IReadOnlyList<ModelFile>> MeshesAsync() => await _files.Value.ConfigureAwait(false) is { Head: { } head } ? [head] : [];

    public async Task<IReadOnlyList<ModelFile>> BodyAsync() => (await _files.Value.ConfigureAwait(false))?.Body ?? [];

    public Task<IReadOnlyList<RenderPart>> DrawAsync(ModelFile file, bool skin) => queries.DrawAsync(file, skin);

    public Task<IReadOnlyList<RenderPart>> RaysAsync(MaleFemaleGender sex) => Task.FromResult<IReadOnlyList<RenderPart>>([]);

    public ISubject? In(ProjectSession session) => npc.In(session) is RecordSubject now ? new NpcOptionSubject(now, option, face, queries) : null;
}
