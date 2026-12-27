// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Which Edit a row is, whatever value it gives.</summary>
/// <param name="Record">The record it changes.</param>
/// <param name="What">What it changes, for a change given a value in the list; the change itself for any other.</param>
/// <param name="Layer">The ID of the project's layer holding it; null for none.</param>
/// <param name="Trait">The Trait that made it; null for none.</param>
/// <param name="Rule">The framework's rule making it; null for the project's own.</param>
/// <param name="Groups">Whether the row is of a group whose first Edit this is.</param>
internal sealed record EditKey(FormKey Record, object What, string? Layer, string? Trait, RuleSource? Rule, bool Groups = false)
{
    public static EditKey Of(AppliedEdit made)
    {
        var own = made.Origin.Own();
        return new(made.Edit.Target, WhatOf(made.Edit.Change), own?.Layer, own?.Trait, (made.Origin as RuntimeOrigin)?.Rule);
    }

    private static object WhatOf(Change change) => change switch
    {
        SetName or SetDescription => change.GetType(),
        AddNameTag tag => tag.Position,
        SetField set => set.Field,
        SetRecordFlag set => set.Flag,
        SetLink set => set.Link,
        _ => change,
    };
}
