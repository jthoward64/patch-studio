// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.BodySlide;
using PatchStudio.Contract;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.ViewModels.BodySlide;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.Workspaces;

/// <summary>An outfit in focus, shown as it is built, or as the mesh it is made from.</summary>
/// <param name="outfit">The outfit.</param>
/// <param name="outfits">What the modlist has.</param>
/// <param name="queries">Reads its mesh.</param>
/// <param name="look">How it is built; null where no layer has it built.</param>
/// <param name="preview">Builds it to look at.</param>
internal sealed class OutfitSubject(Outfit outfit, ModlistOutfits outfits, ProjectQueries queries, OutfitLook? look, OutfitPreview preview) : ISubject
{
    public object Key => outfit.Id;

    public object? Look => look;

    public string Name => outfit.Id.Name;

    public string Title => $"{outfit.Id.Name}  {outfit.Id.File}";

    public Task<InspectedRecord?> InspectAsync() => Task.FromResult<InspectedRecord?>(null);

    public Task<InspectedRecord?> CompareAsync() => Task.FromResult<InspectedRecord?>(null);

    public async Task<RecordPreviews> PreviewAsync()
    {
        var membership = outfits.Memberships[outfit.Id];
        (string Label, IEnumerable<string> Values)[] rows =
        [
            (Strings.OutfitFile, [outfit.Id.File]),
            (Strings.OutfitBuilds, outfit.Files(outfit.Morphs)),
            (Strings.OutfitBody, outfit.Body is { } body ? [BodySlideText.Of(body)] : []),
            (Strings.BodySlideGroups, membership.Groups),
            (Strings.BodySlideZaps, await outfits.ZapsOfAsync(outfit).ConfigureAwait(false)),
            (Strings.OutfitPresets, outfits.Presets.Where(p => membership.Presets.Contains(p.Id)).Select(p => p.Label)),
        ];
        return new RecordPreviews(
            true, [new ShownPreview(outfit.Id.Name, null, [.. rows.Where(r => r.Values.Any()).Select(r => new PreviewRow(r.Label, Punctuation.List(r.Values)))], null)]);
    }

    public async Task<IReadOnlyList<ModelInfo>> ModelsAsync() => Mesh is { } mesh ? [await queries.ModelAsync(mesh).ConfigureAwait(false)] : [];

    public Task<IReadOnlyList<ModelFile>> MeshesAsync() => Task.FromResult(look?.Files ?? (Mesh is { } mesh ? [mesh] : []));

    public Task<IReadOnlyList<ModelFile>> BodyAsync() => Task.FromResult<IReadOnlyList<ModelFile>>([]);

    public Task<IReadOnlyList<RenderPart>> DrawAsync(ModelFile file, bool skin) => look?.DrawAsync(file, skin) ?? queries.DrawAsync(file, skin);

    public Task<IReadOnlyList<RenderPart>> RaysAsync(MaleFemaleGender sex) => Task.FromResult<IReadOnlyList<RenderPart>>([]);

    public ISubject? In(ProjectSession session) =>
        ModlistOutfits.Read(session) is var now && now.Outfits.Find(outfit.Id) is { } found ? new OutfitSubject(found, now, queries, look?.In(found, now, preview), preview) : null;

    private ModelFile? Mesh => outfit.Mesh is { } path ? new(ModelPart.Model, path) : null;
}
