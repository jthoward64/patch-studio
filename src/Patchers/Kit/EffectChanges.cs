// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>The changes to a magic item's effects.</summary>
public static class EffectChanges
{
    public static readonly Type[] Types = [typeof(AddEffect), typeof(RemoveEffect), typeof(ClearEffects), typeof(SetEffectValues), typeof(AddToEffectValues)];
}
