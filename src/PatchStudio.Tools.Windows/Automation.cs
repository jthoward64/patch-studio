// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Windows.Automation;

namespace PatchStudio.Tools.Windows;

/// <summary>Text a window draws itself rather than in child windows, as a task dialog does, read as accessibility tools read it.</summary>
internal static class Automation
{
    /// <summary>The text parts of a top-level window, one a line; empty when it went away while being read.</summary>
    public static string Text(IntPtr window)
    {
        var parts = new List<string>();
        try
        {
            Add(parts, AutomationElement.FromHandle(window));
        }
        catch (ElementNotAvailableException)
        {
            return "";
        }
        return string.Join("\n", parts);
    }

    // the control view leaves out a task dialog's heading; a part with a window of its own is read as a control
    private static void Add(List<string> parts, AutomationElement parent)
    {
        for (var part = TreeWalker.RawViewWalker.GetFirstChild(parent); part is not null; part = TreeWalker.RawViewWalker.GetNextSibling(part))
        {
            if (part.Current.NativeWindowHandle == 0 && part.Current.ControlType == ControlType.Text && !string.IsNullOrWhiteSpace(part.Current.Name))
            {
                parts.Add(part.Current.Name);
            }
            Add(parts, part);
        }
    }
}
