// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Health;

internal static class FindingActionText
{
    public static string Of(FindingAction action) => action switch
    {
        OpenRecord => Strings.HealthActionOpenRecord,
        RerunLayer => Strings.LayersBuild,
        MoveLayer => Strings.HealthActionMoveLayer,
        OpenLayerSettings => Strings.HealthActionOpenSettings,
        AddToolLayer or AddMergedListsLayer => Strings.LayersAdd,
        ExcludeFolderHelper => Strings.HealthActionExcludeHelper,
        RunRecipes => Strings.RecordsRunRecipes,
        RemoveRule => Strings.ProblemsRemoveRule,
    };
}
