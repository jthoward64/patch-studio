// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.ViewModels.Previews;

/// <summary>A preview row and its icon.</summary>
/// <param name="row">The row shown.</param>
/// <param name="files">Reads the row's icon.</param>
internal sealed class PreviewRowViewModel(PreviewRow row, IconFiles files)
{
    public PreviewRow Row => row;

    public IconViewModel? Icon { get; } = row.Icon is { } icon ? new IconViewModel(icon, files) : null;
}
