// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.ViewModels.Modlists;

namespace PatchStudio.Views.Modlists;

/// <summary>The glyph in <c>Styles/SourceIcons.axaml</c> for a modlist source or its editor.</summary>
internal sealed class SourceIconConverter : IValueConverter
{
    public static SourceIconConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = value switch
        {
            Mo2Profile or Mo2EditorViewModel => "SourceIconMo2",
            AmethystProfile or AmethystEditorViewModel => "SourceIconAmethyst",
            VortexDeployment or VortexEditorViewModel => "SourceIconVortex",
            GameDataFolder or GameDataEditorViewModel => "SourceIconGameData",
            _ => null,
        };
        return key is not null && Application.Current!.TryFindResource(key, out var geometry) ? geometry : null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
