// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.Workspaces;

/// <summary>Armors worn together, drawn as one over the first one's body.</summary>
/// <param name="kind">The armors' type.</param>
/// <param name="armors">The armors.</param>
/// <param name="queries">Reads them.</param>
internal sealed class WornTogetherSubject(RecordKind kind, IReadOnlyList<RecordSummary> armors, ProjectQueries queries) : ISubject
{
    public object Key { get; } = (kind, string.Join(' ', armors.Select(a => a.FormKey.ToString()).Order(StringComparer.Ordinal)));

    public object? Look => null;

    public string Name => Punctuation.List(armors.Select(a => a.Name ?? a.EditorId ?? a.FormKey.ToString()));

    public string Title => Name;

    public Task<InspectedRecord?> InspectAsync() => Task.FromResult<InspectedRecord?>(null);

    public Task<InspectedRecord?> CompareAsync() => Task.FromResult<InspectedRecord?>(null);

    public Task<RecordPreviews> PreviewAsync() => Task.FromResult(new RecordPreviews(false, []));

    public async Task<IReadOnlyList<ModelInfo>> ModelsAsync() => [.. (await Task.WhenAll(armors.Select(a => queries.ModelsAsync(kind, a))).ConfigureAwait(false)).SelectMany(m => m)];

    public async Task<IReadOnlyList<ModelFile>> MeshesAsync() => [.. (await Task.WhenAll(armors.Select(a => queries.MeshFilesAsync(kind, a))).ConfigureAwait(false)).SelectMany(f => f).Distinct()];

    public Task<IReadOnlyList<ModelFile>> BodyAsync() => armors is [var first, ..] ? queries.BodyFilesAsync(kind, first) : Task.FromResult<IReadOnlyList<ModelFile>>([]);

    public Task<IReadOnlyList<RenderPart>> DrawAsync(ModelFile file, bool skin) => queries.DrawAsync(file, skin);

    public Task<IReadOnlyList<RenderPart>> RaysAsync(MaleFemaleGender sex) => Task.FromResult<IReadOnlyList<RenderPart>>([]);

    public ISubject? In(ProjectSession session) =>
        armors.Select(a => session.Catalog(kind).Find(a.FormKey)).OfType<RecordSummary>().ToList() is { Count: > 0 } now ? new WornTogetherSubject(kind, now, queries) : null;
}
