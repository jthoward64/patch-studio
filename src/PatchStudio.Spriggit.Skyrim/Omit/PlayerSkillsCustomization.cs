// SPDX-FileCopyrightText: 2025 Justin Swanson
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/Mutagen-Modding/Spriggit 5a68e919767f04ab06f2aa1a496eabd2da7dec37: Translation Packages/Spriggit.Yaml.Skyrim/Customizations/Omit/PlayerSkillsCustomization.cs

using Mutagen.Bethesda.Serialization.Customizations;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Spriggit.Skyrim.Omit;

public sealed class PlayerSkillsCustomization : ICustomize<IPlayerSkillsGetter>
{
    public void CustomizeFor(ICustomizationBuilder<IPlayerSkillsGetter> builder)
    {
        builder.Omit(x => x.Unused);
        builder.Omit(x => x.Unused2);
    }
}
