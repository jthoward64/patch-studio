// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.ComponentModel;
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

    private const uint LineCount = 0x00BA;

    private const uint LineText = 0x00C4;

    private const uint AbortIfHung = 2;

    private const uint Patience = 500;

    // a log in a window can be long, and only grows at its end
    private const int Most = 4096;

    private const uint AllAccess = 0x10000000;

    private const uint UsesHandles = 0x00000100;

    private const uint Unicode = 0x00000400;

    private const uint Still = 259;

    private delegate bool Each(IntPtr window, IntPtr state);

    /// <summary>Makes a desktop nobody sees, or opens it, and has the calling thread use it.</summary>
    public static IntPtr Desktop(string name)
    {
        var desktop = CreateDesktopW(name, IntPtr.Zero, IntPtr.Zero, 0, AllAccess, IntPtr.Zero);
        if (desktop == IntPtr.Zero || !SetThreadDesktop(desktop))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        return desktop;
    }

    /// <summary>Has the calling thread use a desktop.</summary>
    public static void Use(IntPtr desktop)
    {
        if (!SetThreadDesktop(desktop))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    /// <summary>Starts a program with this one's standard input and output, on the named desktop or this one's.</summary>
    /// <returns>The process, which the caller closes, and its id.</returns>
    public static (IntPtr Process, int Id) Start(string commandLine, string? folder, string? desktop)
    {
        var start = new StartInfo
        {
            Size = Marshal.SizeOf<StartInfo>(),
            Desktop = desktop,
            Flags = UsesHandles,
            Input = GetStdHandle(-10),
            Output = GetStdHandle(-11),
            Error = GetStdHandle(-12),
        };
        if (!CreateProcessW(null, (commandLine + "\0").ToCharArray(), IntPtr.Zero, IntPtr.Zero, true, Unicode, IntPtr.Zero, folder, ref start, out var started))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        _ = CloseHandle(started.Thread);
        return (started.Process, started.Id);
    }

    /// <summary>Its exit code once it ended within the time; null while it runs.</summary>
    public static int? Ended(IntPtr process, int patience)
    {
        _ = WaitForSingleObject(process, (uint)patience);
        return GetExitCodeProcess(process, out var code) && code != Still ? (int)code : null;
    }

    public static void Release(IntPtr handle) => CloseHandle(handle);

    public static List<IntPtr> Windows(int process)
    {
        var found = new List<IntPtr>();
        EnumDesktopWindows(
            GetThreadDesktop(GetCurrentThreadId()),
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

    /// <summary>How many lines an edit has; null when it did not answer in time.</summary>
    public static int? Lines(IntPtr edit) =>
        SendMessageTimeoutW(edit, LineCount, IntPtr.Zero, null, AbortIfHung, Patience, out var count) == IntPtr.Zero ? null : count.ToInt32();

    /// <summary>One line of an edit, cut at <see cref="Most"/> characters; null when it did not answer in time.</summary>
    public static string? Line(IntPtr edit, int line)
    {
        // the edit reads the room it has from the start of the buffer
        var text = new char[Most];
        text[0] = (char)Most;
        return SendMessageTimeoutW(edit, LineText, new IntPtr(line), text, AbortIfHung, Patience, out var copied) == IntPtr.Zero
            ? null
            : new string(text, 0, Math.Max(0, Math.Min(copied.ToInt32(), Most)));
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
    private static extern bool EnumDesktopWindows(IntPtr desktop, Each each, IntPtr state);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateDesktopW(string name, IntPtr device, IntPtr mode, uint flags, uint access, IntPtr attributes);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetThreadDesktop(IntPtr desktop);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcessW(
        string? application, char[] commandLine, IntPtr processAttributes, IntPtr threadAttributes, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint flags,
        IntPtr environment, string? folder, ref StartInfo start, out Started started);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetStdHandle(int which);

    [DllImport("user32.dll")]
    private static extern IntPtr GetThreadDesktop(uint thread);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("kernel32.dll")]
    private static extern uint WaitForSingleObject(IntPtr handle, uint patience);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetExitCodeProcess(IntPtr process, out uint code);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StartInfo
    {
        public int Size;
        public string? Reserved;
        public string? Desktop;
        public string? Title;
        public int X, Y, Width, Height, Columns, Rows, Fill;
        public uint Flags;
        public short Show, Reserved2;
        public IntPtr Reserved3, Input, Output, Error;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Started
    {
        public IntPtr Process, Thread;
        public int Id, ThreadId;
    }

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
