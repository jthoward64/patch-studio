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

    private const uint Close = 0x0010;

    private const uint KeyPressed = 0x0102;

    private const uint SelectItem = 0x0186;

    private const uint ItemText = 0x0189;

    private const uint ItemTextLength = 0x018A;

    private const uint ItemCount = 0x018B;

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

    /// <summary>The items of a list, one a line.</summary>
    public static string Items(IntPtr list)
    {
        var items = new List<string>();
        var count = Sent(list, ItemCount, 0);
        for (var i = 0; i < count; i++)
        {
            var text = new char[Math.Max(Sent(list, ItemTextLength, i), 0) + 1];
            _ = SendMessageTimeoutW(list, ItemText, new IntPtr(i), text, AbortIfHung, Patience, out _);
            items.Add(new string(text).TrimEnd('\0'));
        }
        return string.Join("\n", items);
    }

    // a list of checks turns the selected one round on a space
    public static void Check(IntPtr list, int item)
    {
        _ = Sent(list, SelectItem, item);
        _ = Sent(list, KeyPressed, ' ');
    }

    public static void Shut(IntPtr window) => PostMessageW(window, Close, IntPtr.Zero, IntPtr.Zero);

    private static int Sent(IntPtr window, uint message, int value) =>
        SendMessageTimeoutW(window, message, new IntPtr(value), null, AbortIfHung, Patience, out var result) == IntPtr.Zero ? 0 : result.ToInt32();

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
    private static extern IntPtr SendMessageTimeoutW(IntPtr window, uint message, IntPtr size, [Out] char[]? text, uint flags, uint patience, out IntPtr result);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessageW(IntPtr window, uint message, IntPtr first, IntPtr second);
}
