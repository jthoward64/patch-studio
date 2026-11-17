// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Projects;

public static class ActionTargets
{
    /// <summary>The records an action names.</summary>
    public static IEnumerable<FormKey> Of(ProjectAction action) => action switch
    {
        ApplyTrait apply => apply.Records,
        RemoveTrait remove => remove.Records,
        ApplyRecipe recipe => recipe.Records,
        AddManualEdit add => [add.Edit.Target],
        RemoveManualEdit remove => [remove.Edit.Target],
        DismissSuggestion dismiss => dismiss.Records,
        SetFlag flag => flag.Records,
        _ => throw new UnreachableException(),
    };
}
