// SPDX-FileCopyrightText: 2025 Justin Swanson
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/Mutagen-Modding/Spriggit 5a68e919767f04ab06f2aa1a496eabd2da7dec37: Translation Packages/Spriggit.Yaml.Fallout4/Customizations/Sorting/NpcCustomization.cs

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Serialization.Customizations;

namespace PatchStudio.Spriggit.Fallout4.Sorting;

public sealed class NpcCustomization : ICustomize<INpcGetter>
{
    public void CustomizeFor(ICustomizationBuilder<INpcGetter> builder)
    {
        builder.SortList(x => x.ActorEffect)
            .ByField(x => x.FormKey);
        builder.SortList(x => x.Factions)
            .ByField(x => x.Faction.FormKey)
            .ThenByField(x => x.Rank);
        builder.SortList(x => x.Items)
            .ByField(x => x.Item.Item.FormKey)
            .ThenByField(x => x.Item.Count);
        builder.SortList(x => x.Attacks)
            .ByField(x => x.AttackEvent);
    }
}
