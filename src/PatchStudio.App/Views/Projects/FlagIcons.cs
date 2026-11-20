// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>A flag's glyph in <c>Styles/MarkIcons.axaml</c>, its theme colour and its name; nothing for no flag.</summary>
internal static class FlagIcons
{
    public static FuncValueConverter<FlagKind, Geometry?> Glyph { get; } = new(GlyphOf);

    public static FuncValueConverter<FlagKind, IBrush?> Brush { get; } = new(BrushOf);

    public static FuncValueConverter<FlagKind, string?> Name { get; } = new(flag => flag == FlagKind.None ? null : FlagNames.Of(flag));

    public static Geometry? GlyphOf(FlagKind flag) => Find<Geometry>(flag switch
    {
        FlagKind.Suspect => "FlagIconSuspect",
        FlagKind.Important => "FlagIconImportant",
        FlagKind.Done => "FlagIconDone",
        FlagKind.Flagged => "FlagIconFlagged",
        _ => null,
    });

    public static IBrush? BrushOf(FlagKind flag) => Find<IBrush>(BrushKey(flag));

    /// <returns>The key of the brush a flag's glyph is drawn in; null for no flag.</returns>
    public static string? BrushKey(FlagKind flag) => flag switch
    {
        FlagKind.Suspect => "TextWarning",
        FlagKind.Important => "TextDanger",
        FlagKind.Done => "TextSuccess",
        FlagKind.Flagged => "SemiColorPrimary",
        _ => null,
    };

    private static T? Find<T>(string? key)
        where T : class =>
        key is not null && Application.Current is { } app && app.TryFindResource(key, app.ActualThemeVariant, out var found) ? found as T : null;
}
