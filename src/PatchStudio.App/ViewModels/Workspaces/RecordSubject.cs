// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.Workspaces;

/// <summary>A record in focus.</summary>
/// <param name="kind">The type it is listed as.</param>
/// <param name="record">The record.</param>
/// <param name="queries">Reads it.</param>
internal sealed class RecordSubject(RecordKind kind, RecordSummary record, ProjectQueries queries) : ISubject
{
    public object Key { get; } = (kind, record.FormKey);

    public object? Look => null;

    public string Name => record.Name ?? record.EditorId ?? record.FormKey.ToString();

    public string Title => record.Name is { Length: > 0 } name ? $"{name}  {record.FormKey}" : $"{record.EditorId}  {record.FormKey}";

    public async Task<InspectedRecord?> InspectAsync() => await queries.InspectAsync(kind, record).ConfigureAwait(false);

    public async Task<InspectedRecord?> CompareAsync() => await queries.CompareAsync(kind, record).ConfigureAwait(false);

    public Task<RecordPreviews> PreviewAsync() => queries.PreviewAsync(kind, record);

    public Task<IReadOnlyList<ModelInfo>> ModelsAsync() => queries.ModelsAsync(kind, record);

    public Task<IReadOnlyList<ModelFile>> MeshesAsync() => queries.MeshFilesAsync(kind, record);

    public Task<IReadOnlyList<ModelFile>> BodyAsync() => queries.BodyFilesAsync(kind, record);

    public Task<IReadOnlyList<RenderPart>> DrawAsync(ModelFile file, bool skin) => queries.DrawAsync(file, skin);

    public Task<IReadOnlyList<RenderPart>> RaysAsync(MaleFemaleGender sex) => queries.RaysAsync(kind, record, sex);

    public ISubject? In(ProjectSession session) => session.Catalog(kind).Find(record.FormKey) is { } now ? new RecordSubject(kind, now, queries) : null;
}
