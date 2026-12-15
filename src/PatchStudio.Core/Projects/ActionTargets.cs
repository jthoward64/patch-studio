// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Projects;

public static class ActionTargets
{
    /// <summary>The records an action names; none for a rule not limited to named forms.</summary>
    public static IEnumerable<FormKey> Of(ProjectAction action) => action switch
    {
        ApplyTrait apply => apply.Records,
        RemoveTrait remove => remove.Records,
        AddRule add => RuleForms.Of(add.Rule.Filter) ?? Enumerable.Empty<FormKey>(),
        RemoveRule remove => RuleForms.Of(remove.Rule.Filter) ?? Enumerable.Empty<FormKey>(),
        ReplaceRule replace => new[] { replace.Old }.Concat(replace.New).SelectMany(r => RuleForms.Of(r.Filter) ?? Enumerable.Empty<FormKey>()),
        CreateRecord create => [create.Record],
        RemoveRecord remove => [remove.Record],
        DismissSuggestion dismiss => dismiss.Records,
        SetFlag flag => flag.Records,
        MaskEdits mask => mask.Entries.Select(e => e.Record),
        _ => throw new UnreachableException(),
    };
}
