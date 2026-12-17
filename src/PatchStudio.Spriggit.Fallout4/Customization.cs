// SPDX-FileCopyrightText: 2023 Justin Swanson
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/Mutagen-Modding/Spriggit 5a68e919767f04ab06f2aa1a496eabd2da7dec37: Translation Packages/Spriggit.Yaml.Fallout4/Customization.cs

using Mutagen.Bethesda.Serialization.Customizations;

namespace PatchStudio.Spriggit.Fallout4;

public sealed class Customization : ICustomize
{
    public void Customize(ICustomizationBuilder builder) =>
        builder.OmitLastModifiedData().OmitTimestampData().OmitUnknownGroupData().OmitUnusedConditionDataFields().FilePerRecord();
}
