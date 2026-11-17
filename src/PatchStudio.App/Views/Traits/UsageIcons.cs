// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using PatchStudio.Resources;

namespace PatchStudio.Views.Traits;

/// <summary>The glyph in <c>Styles/UsageIcons.axaml</c> for the record types a Trait is used on, and what it means; nothing when unknown.</summary>
internal static class UsageIcons
{
    public static FuncValueConverter<IReadOnlySet<string>?, Geometry?> Glyph { get; } = new(GlyphOf);

    public static FuncValueConverter<IReadOnlySet<string>?, string?> Tip { get; } = new(TipOf);

    public static Geometry? GlyphOf(IReadOnlySet<string>? usedOn) => Find(usedOn switch
    {
        null => null,
        { Count: 0 } => "UsageIconUnused",
        { Count: > 1 } => "FlagIconSuspect",
        _ => usedOn.Single() switch
        {
            "Armor" => "UsageIconArmor",
            "Weapon" => "UsageIconWeapon",
            "Ingestible" => "UsageIconIngestible",
            "Book" => "UsageIconBook",
            "Ammunition" => "UsageIconAmmunition",
            "MiscItem" => "UsageIconMisc",
            _ => "UsageIconOther",
        },
    });

    public static string? TipOf(IReadOnlySet<string>? usedOn) => usedOn switch
    {
        null => null,
        { Count: 0 } => Strings.TraitsUsedOnNone,
        _ => Formats.Format(Formats.TraitsUsedOn, string.Join(", ", usedOn.Order(StringComparer.Ordinal))),
    };

    private static Geometry? Find(string? key) =>
        key is not null && Application.Current is { } app && app.TryFindResource(key, app.ActualThemeVariant, out var found) ? found as Geometry : null;
}
