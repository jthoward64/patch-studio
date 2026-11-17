// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets.Swf;
using PatchStudio.Core.Patching;

namespace PatchStudio.ViewModels.Previews;

/// <summary>One mod's preview of the focused record.</summary>
internal sealed class PreviewViewModel(ShownPreview preview, Func<string, Task<SwfMovie?>> movie)
{
    public string Name => preview.Name;

    public string? Description => preview.Description;

    public string? Error => preview.Error;

    public IReadOnlyList<PreviewRowViewModel> Rows { get; } = [.. preview.Rows.Select(r => new PreviewRowViewModel(r, movie))];
}
