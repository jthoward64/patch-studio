// SPDX-FileCopyrightText: 2025 Justin Swanson
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/Mutagen-Modding/Spriggit 5a68e919767f04ab06f2aa1a496eabd2da7dec37: Translation Packages/Spriggit.Yaml.Fallout4/Customizations/Sorting/ImpactDataSetCustomization.cs

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Serialization.Customizations;

namespace PatchStudio.Spriggit.Fallout4.Sorting;

public sealed class ImpactDataSetCustomization : ICustomize<IImpactDataSetGetter>
{
    public void CustomizeFor(ICustomizationBuilder<IImpactDataSetGetter> builder) =>
        builder.SortList(x => x.Impacts).ByField(x => x.Material.FormKey).ThenByField(x => x.Impact.FormKey);
}
