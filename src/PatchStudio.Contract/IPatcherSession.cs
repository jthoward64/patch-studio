// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>A patcher's offer for one modlist.</summary>
public interface IPatcherSession
{
    /// <summary>Options the user applies to records.</summary>
    IReadOnlyList<ITrait> Traits => [];

    /// <summary>Presets and rules that apply Traits.</summary>
    IReadOnlyList<IRecipe> Recipes => [];

    /// <summary>Output formats the patcher contributes.</summary>
    IReadOnlyList<IWriter> Writers => [];

    /// <summary>What runtime frameworks do to records from the rule files installed.</summary>
    IReadOnlyList<IRuntimeLayer> RuntimeLayers => [];

    /// <summary>How mods will show records in game.</summary>
    IReadOnlyList<IRecordPreview> Previews => [];
}
