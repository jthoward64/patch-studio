// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

public static class StackOrder
{
    /// <summary>Every layer of the stack in game order, lowest first, folders opened.</summary>
    public static IEnumerable<LayerItem> Layers(IEnumerable<StackItem> stack) => stack.SelectMany(item => item switch
    {
        LayerItem layer => [layer],
        FolderItem folder => Layers(folder.Items),
        _ => [],
    });
}
