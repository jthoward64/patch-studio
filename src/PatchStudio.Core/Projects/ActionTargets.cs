// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Projects;

public static class ActionTargets
{
    /// <summary>The records an action names; none for a rule not limited to named forms.</summary>
    public static IEnumerable<FormKey> Of(ProjectAction action) => action switch
    {
        ApplyTrait apply => apply.Records,
        RemoveTrait remove => remove.Records,
        ApplyRecipe recipe => recipe.Records,
        AddRule add => RuleScope.Forms(add.Rule.Filter) ?? Enumerable.Empty<FormKey>(),
        RemoveRule remove => RuleScope.Forms(remove.Rule.Filter) ?? Enumerable.Empty<FormKey>(),
        ReplaceRule replace => new[] { replace.Old }.Concat(replace.New).SelectMany(r => RuleScope.Forms(r.Filter) ?? Enumerable.Empty<FormKey>()),
        CreateRecord create => [create.Record],
        DismissSuggestion dismiss => dismiss.Records,
        SetFlag flag => flag.Records,
        IgnoreRuleFiles => [],
        _ => throw new UnreachableException(),
    };
}
