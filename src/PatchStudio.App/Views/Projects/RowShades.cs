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

    public static IBrush? BrushOf(RowShade shade) => shade switch
    {
        RowShade.Edited => Find("RowEdited"),
        RowShade.Overridden => Find("RowOverridden"),
        _ => null,
    };

    private static IBrush? Find(string key) =>
        Application.Current is { } app && app.TryFindResource(key, app.ActualThemeVariant, out var found) ? found as IBrush : null;
}
