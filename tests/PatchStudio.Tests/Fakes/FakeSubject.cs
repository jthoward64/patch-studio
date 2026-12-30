// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Patching;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Workspaces;

namespace PatchStudio.Tests.Fakes;

/// <summary>A subject answering what a test gives it, and with nothing otherwise.</summary>
internal sealed class FakeSubject(string name) : ISubject
{
    public Func<Task<InspectedRecord>>? Inspected { get; init; }

    public Func<Task<RecordPreviews>>? Previewed { get; init; }

    public IReadOnlyList<ModelInfo> Models { get; init; } = [];

    public IReadOnlyList<ModelFile> Meshes { get; init; } = [];

    public IReadOnlyList<ModelFile> Body { get; init; } = [];

    public object? Look { get; init; }

    /// <summary>Draws a mesh, skin with its own textures when asked.</summary>
    public Func<ModelFile, bool, IReadOnlyList<RenderPart>> Drawn { get; init; } = (_, _) => [];

    /// <summary>Told when its rays are cast.</summary>
    public Action<string> Cast { get; init; } = _ => { };

    public object Key => name;

    public string Name => name;

    public string Title => $"{name} title";

    public async Task<InspectedRecord?> InspectAsync() => await Inspected!().ConfigureAwait(true);

    public Task<InspectedRecord?> CompareAsync() => InspectAsync();

    public Task<RecordPreviews> PreviewAsync() => Previewed!();

    public Task<IReadOnlyList<ModelInfo>> ModelsAsync() => Task.FromResult(Models);

    public Task<IReadOnlyList<ModelFile>> MeshesAsync() => Task.FromResult(Meshes);

    public Task<IReadOnlyList<ModelFile>> BodyAsync() => Task.FromResult(Body);

    public Task<IReadOnlyList<RenderPart>> DrawAsync(ModelFile file, bool skin) => Task.FromResult(Drawn(file, skin));

    public Task<IReadOnlyList<RenderPart>> RaysAsync(MaleFemaleGender sex)
    {
        Cast(name);
        return Task.FromResult<IReadOnlyList<RenderPart>>([]);
    }

    public ISubject? In(ProjectSession session) => this;
}
