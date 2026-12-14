// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Patching;

namespace PatchStudio.Resources;

/// <summary>What the host's Copy From Mesh Siblings Recipe is called and says.</summary>
internal static class MeshSiblingsText
{
    public static MeshSiblingsWords Words => new(
        Strings.MeshSiblingsPatcher,
        new RecipeType("host:mesh-siblings", Strings.MeshSiblingsType, Strings.MeshSiblingsDescription),
        Strings.MeshSiblingsRecipe,
        PresetText.Fact,
        count => Formats.Format(Formats.MeshSiblingsShared, count),
        (reason, facts) => Formats.Format(Formats.MeshSiblingsDisagree, reason, Punctuation.List(facts)));
}
