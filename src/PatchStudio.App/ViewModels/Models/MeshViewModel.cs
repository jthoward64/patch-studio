// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.Core.Assets;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Models;

/// <summary>One mesh: where it is, and its shapes.</summary>
internal sealed class MeshViewModel(ModelInfo model, Func<string, Task<DdsImage?>> texture)
{
    public string Label => ModelText.Label(model.File);

    public string Path => model.File.Path;

    public string? Error => ProblemText.Optional(model.Error);

    public IReadOnlyList<ShapeViewModel> Shapes { get; } = [.. model.Shapes.Select(s => new ShapeViewModel(s, texture))];
}
