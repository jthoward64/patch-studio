// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>A record list row's tint in <c>Styles/Surfaces.axaml</c>; none for a plain row.</summary>
internal static class RowShades
{
    public static FuncValueConverter<RowShade, IBrush?> Brush { get; } = new(BrushOf);

    /// <summary>How opaque a row is, dimmed when it is listed though the filters no longer match it.</summary>
    public static FuncValueConverter<bool, double> Dimming { get; } = new(kept => kept ? 0.6 : 1);

    public static IBrush? BrushOf(RowShade shade) => shade switch
    {
        RowShade.Edited => Find("RowEdited"),
        _ => null,
    };

    private static IBrush? Find(string key) =>
        Application.Current is { } app && app.TryFindResource(key, app.ActualThemeVariant, out var found) ? found as IBrush : null;
}
