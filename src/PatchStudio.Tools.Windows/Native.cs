// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace PatchStudio.Tools.Windows;

internal static class Native
{
    private const uint GetText = 0x000D;

    private const uint Click = 0x00F5;

    private const uint AbortIfHung = 2;

    private const uint Patience = 500;

    // a log in a window can be long, and only grows at its end
    private const int Most = 4096;

    private delegate bool Each(IntPtr window, IntPtr state);

    public static List<IntPtr> Windows(int process)
    {
        var found = new List<IntPtr>();
        EnumWindows(
            (window, _) =>
            {
                if (GetWindowThreadProcessId(window, out var owner) != 0 && owner == process && IsWindowVisible(window))
                {
                    found.Add(window);
                }
                return true;
            },
            IntPtr.Zero);
        return found;
    }

    public static List<IntPtr> Controls(IntPtr window)
    {
        var found = new List<IntPtr>();
        EnumChildWindows(
            window,
            (control, _) =>
            {
                if (IsWindowVisible(control))
                {
                    found.Add(control);
                }
                return true;
            },
            IntPtr.Zero);
        return found;
    }

    public static string Class(IntPtr window)
    {
        var name = new char[256];
        return new string(name, 0, GetClassNameW(window, name, name.Length));
    }

    public static string Text(IntPtr window)
    {
        var text = new char[Most];
        _ = SendMessageTimeoutW(window, GetText, new IntPtr(Most), text, AbortIfHung, Patience, out _);
        return new string(text, 0, Array.IndexOf(text, '\0') is var end && end < 0 ? Most : end);
    }

    // posted, as a click that opens a dialog ends only with it
    public static void Press(IntPtr window) => PostMessageW(window, Click, IntPtr.Zero, IntPtr.Zero);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsWindowEnabled(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(Each each, IntPtr state);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumChildWindows(IntPtr window, Each each, IntPtr state);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out int process);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassNameW(IntPtr window, [Out] char[] name, int most);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeoutW(IntPtr window, uint message, IntPtr size, [Out] char[] text, uint flags, uint patience, out IntPtr result);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessageW(IntPtr window, uint message, IntPtr first, IntPtr second);
}
