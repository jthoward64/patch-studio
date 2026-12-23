// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.BodySlide;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.Workspaces;

/// <summary>An outfit built as a layer has it, to look at; built once, and only when it is drawn.</summary>
internal sealed class OutfitLook
{
    private readonly OutfitBuild _build;
    private readonly ProjectQueries _queries;
    private readonly Lazy<Task<IReadOnlyDictionary<string, byte[]>>> _meshes;
    private readonly TaskCompletionSource _begun = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Task _drawing = Task.CompletedTask;

    private OutfitLook(OutfitBuild build, OutfitSettings settings, ModlistOutfits outfits, ProjectQueries queries, OutfitPreview preview)
    {
        (_build, Settings, _queries) = (build, settings, queries);
        _meshes = new(() => Task.Run(() => preview.Build(outfits.Data, build)));
    }

    /// <summary>How it is built.</summary>
    public OutfitSettings Settings { get; }

    public OutfitId Outfit => _build.Outfit.Id;

    /// <summary>Its mesh, with one for each end of the weight slider where it has them.</summary>
    public IReadOnlyList<ModelFile> Files =>
        _build.Outfit.Files(morphs: false).ToList() is [var low, var high]
            ? [new(ModelPart.Model, high) { LowPath = low }]
            : [new(ModelPart.Model, _build.Outfit.Files(morphs: false).Single())];

    /// <summary>Done once it is first asked to be drawn, which it never is while no panel shows it.</summary>
    public Task Begun => _begun.Task;

    /// <summary>Done once nothing of it is being built or drawn, whether that went well or not.</summary>
    public Task Settled => Volatile.Read(ref _drawing);

    /// <returns>Null when the outfit cannot be built so.</returns>
    /// <param name="outfit">The outfit.</param>
    /// <param name="settings">How it is built.</param>
    /// <param name="outfits">What the modlist has.</param>
    /// <param name="queries">Draws it.</param>
    /// <param name="preview">Builds it.</param>
    public static OutfitLook? Of(Outfit outfit, OutfitSettings settings, ModlistOutfits outfits, ProjectQueries queries, OutfitPreview preview) =>
        BuildPlan.BuildOf(outfits.Outfits, "", new OutfitChoices { Custom = new Dictionary<OutfitId, OutfitSettings> { [outfit.Id] = settings } }, outfit) is { } build
            ? new(build, settings, outfits, queries, preview) : null;

    public Task<IReadOnlyList<RenderPart>> DrawAsync(ModelFile file, bool skin)
    {
        var drawing = DrawnAsync(file, skin);
        Volatile.Write(ref _drawing, Task.WhenAll(Volatile.Read(ref _drawing), Task.WhenAny(drawing)));
        _begun.TrySetResult();
        return drawing;
    }

    /// <returns>The same look of an outfit as the modlist read again has it.</returns>
    public OutfitLook? In(Outfit outfit, ModlistOutfits outfits, OutfitPreview preview) => Of(outfit, Settings, outfits, _queries, preview);

    private async Task<IReadOnlyList<RenderPart>> DrawnAsync(ModelFile file, bool skin) =>
        await _queries.DrawAsync((await _meshes.Value.ConfigureAwait(false))[file.Path], skin).ConfigureAwait(false);
}
