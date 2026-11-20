// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;

namespace PatchStudio.Resources;

/// <summary>The text Dock's panel menus and drag preview show, from the app's strings in place of Dock's own English.</summary>
internal static class DockStrings
{
    /// <summary>Each of Dock's string resource keys, with the key of the string that fills it.</summary>
    public static IReadOnlyDictionary<string, string> Keys { get; } = new Dictionary<string, string>
    {
        ["DragPreviewControlDockString"] = nameof(Strings.DockPreviewDock),
        ["DragPreviewControlFloatString"] = nameof(Strings.DockPreviewFloat),
        ["DragPreviewControlNoneString"] = nameof(Strings.DockPreviewNone),
        ["DocumentTabStripItemFloatString"] = nameof(Strings.DockFloat),
        ["DocumentTabStripItemFloatAllString"] = nameof(Strings.DockFloatAll),
        ["DocumentTabStripItemCloseString"] = nameof(Strings.DockClose),
        ["DocumentTabStripItemCloseOtherTabsString"] = nameof(Strings.DockCloseOtherTabs),
        ["DocumentTabStripItemCloseAllTabsString"] = nameof(Strings.DockCloseAllTabs),
        ["DocumentTabStripItemCloseTabsLeftString"] = nameof(Strings.DockCloseTabsLeft),
        ["DocumentTabStripItemCloseTabsRightString"] = nameof(Strings.DockCloseTabsRight),
        ["DocumentTabStripItemCloseTabsAboveString"] = nameof(Strings.DockCloseTabsAbove),
        ["DocumentTabStripItemCloseTabsBelowString"] = nameof(Strings.DockCloseTabsBelow),
        ["DocumentTabStripItemNewHorizontalDockString"] = nameof(Strings.DockNewHorizontal),
        ["DocumentTabStripItemNewVerticalDockString"] = nameof(Strings.DockNewVertical),
        ["DocumentTabStripItemTabLayoutString"] = nameof(Strings.DockTabLayout),
        ["DocumentTabStripItemTabLayoutLeftString"] = nameof(Strings.DockTabsLeft),
        ["DocumentTabStripItemTabLayoutTopString"] = nameof(Strings.DockTabsTop),
        ["DocumentTabStripItemTabLayoutRightString"] = nameof(Strings.DockTabsRight),
        ["DocumentTabStripItemLayoutModeString"] = nameof(Strings.DockLayoutMode),
        ["DocumentTabStripItemLayoutModeTabbedString"] = nameof(Strings.DockLayoutTabbed),
        ["DocumentTabStripItemLayoutModeMdiString"] = nameof(Strings.DockLayoutWindows),
        ["ToolPinItemControlFloatString"] = nameof(Strings.DockFloat),
        ["ToolPinItemControlShowString"] = nameof(Strings.DockShow),
        ["ToolPinItemControlDockAsDocumentString"] = nameof(Strings.DockAsDocument),
        ["ToolPinItemControlCloseString"] = nameof(Strings.DockClose),
        ["ToolChromeControlFloatString"] = nameof(Strings.DockFloat),
        ["ToolChromeControlDockString"] = nameof(Strings.DockDock),
        ["ToolChromeControlAutoHideString"] = nameof(Strings.DockAutoHide),
        ["ToolChromeControlDockAsDocumentString"] = nameof(Strings.DockAsDocument),
        ["ToolChromeControlCloseString"] = nameof(Strings.DockClose),
        ["ToolTabStripItemFloatString"] = nameof(Strings.DockFloat),
        ["ToolTabStripItemFloatAllString"] = nameof(Strings.DockFloatAll),
        ["ToolTabStripItemDockString"] = nameof(Strings.DockDock),
        ["ToolTabStripItemAutoHideString"] = nameof(Strings.DockAutoHide),
        ["ToolTabStripItemDockAsDocumentString"] = nameof(Strings.DockAsDocument),
        ["ToolTabStripItemCloseString"] = nameof(Strings.DockClose),
    };

    public static void AddTo(IResourceDictionary resources)
    {
        foreach (var (dock, ours) in Keys)
        {
            resources[dock] = Strings.ResourceManager.GetString(ours, Strings.Culture);
        }
    }
}
