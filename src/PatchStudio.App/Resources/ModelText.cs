// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Data.Converters;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;

namespace PatchStudio.Resources;

internal static class ModelText
{
    public static FuncValueConverter<ModelFile?, string?> LabelConverter { get; } = new(file => file is null ? null : Label(file));

    /// <summary>Which model of its record the file is, such as <c>Female, armor addon IronCuirassAA</c>.</summary>
    public static string Label(ModelFile file) => file.Part switch
    {
        ModelPart.Ground => Strings.ModelGround,
        ModelPart.Addon => Formats.Format(file.Sex == MaleFemaleGender.Female ? Formats.ModelAddonFemale : Formats.ModelAddonMale, file.Addon),
        _ => Strings.ModelModel,
    };
}
