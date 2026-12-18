// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace PatchStudio.Tools.Windows;

/// <summary>Runs a program with windows, prints what its windows show whenever that changes or something was pressed, and presses what it is told to.</summary>
/// <remarks>
/// Fields are separated by tabs. It prints <c>window id class enabled text</c>, each followed by its <c>control id class enabled text</c> lines,
/// then <c>shown</c>; and <c>ended code</c> at the end. A list has its items as its text, one a line.
/// With <c>--run</c> first it only runs the program, with its own input and output, and ends as it did.
/// While it runs it prints <c>log text</c> for each line the program adds to the log in its main window.
/// It reads <c>press id</c>, <c>check id item</c>, which turns an item of a list of checks round, and <c>close id</c>, which first gives the window time to finish.
/// </remarks>
internal static class Program
{
    /// <summary>Names a desktop of its own, which nobody sees, for the program to run on; unset for the user's.</summary>
    public const string DesktopVariable = "PATCHSTUDIO_DESKTOP";

    private const int Moment = 250;

    // xEdit puts its messages into its window, and so its log, every half a second
    private const int Settle = 2000;

    private static int _pressed;

    private static IntPtr _desktop;

    private static int Main(string[] args)
    {
        var desktop = Environment.GetEnvironmentVariable(DesktopVariable);
        _desktop = desktop is null ? IntPtr.Zero : Native.Desktop(desktop);
        var run = args[0] == "--run";
        var program = args.Skip(run ? 1 : 0).ToList();
        var (process, id) = Native.Start(string.Join(" ", program.Select(Quoted)), Path.GetDirectoryName(program[0]) is { Length: > 0 } folder ? folder : null, desktop);
        try
        {
            return run ? Ran(process) : Pressed(process, id);
        }
        finally
        {
            Native.Release(process);
        }
    }

    private static int Ran(IntPtr process)
    {
        while (true)
        {
            if (Native.Ended(process, Moment) is { } code)
            {
                return code;
            }
        }
    }

    private static int Pressed(IntPtr process, int id)
    {
        using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
        new Thread(Listen) { IsBackground = true }.Start();
        var last = "";
        var log = new WindowLog();
        int? ended;
        while ((ended = Native.Ended(process, Moment)) is null)
        {
            var pressed = Interlocked.Exchange(ref _pressed, 0) == 1;
            foreach (var line in log.Written(Native.Windows(id)))
            {
                output.Write("log\t" + Escaped(line) + "\n");
            }
            var shown = Shown(id);
            if (pressed || shown != last)
            {
                last = shown;
                output.Write(shown + "shown\n");
            }
        }
        output.Write("ended\t" + ended.Value.ToString(CultureInfo.InvariantCulture) + "\n");
        return 0;
    }

    private static string Shown(int process)
    {
        var text = new StringBuilder();
        foreach (var window in Native.Windows(process))
        {
            Append(text, "window", window, window);
            foreach (var control in Native.Controls(window))
            {
                Append(text, "control", control, window);
            }
        }
        return text.ToString();
    }

    // a task dialog's drawn text is found from its own window only
    private static void Append(StringBuilder to, string kind, IntPtr window, IntPtr top)
    {
        var type = Native.Class(window);
        var text = type.EndsWith("ListBox", StringComparison.Ordinal) ? Native.Items(window) : type == "DirectUIHWND" ? Automation.Text(top) : Native.Text(window);
        to.Append(string.Join("\t", kind, window.ToInt64().ToString(CultureInfo.InvariantCulture), type, Native.IsWindowEnabled(window) ? "1" : "0", Escaped(text))).Append('\n');
    }

    private static void Listen()
    {
        if (_desktop != IntPtr.Zero)
        {
            Native.Use(_desktop);
        }
        using var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
        while (input.ReadLine() is { } line)
        {
            var said = line.Split('\t');
            var window = new IntPtr(long.Parse(said[1], CultureInfo.InvariantCulture));
            switch (said[0])
            {
                case "press":
                    Native.Press(window);
                    break;
                case "check":
                    Native.Check(window, int.Parse(said[2], CultureInfo.InvariantCulture));
                    break;
                case "close":
                    Thread.Sleep(Settle);
                    Native.Shut(window);
                    break;
                default:
                    break;
            }
            Interlocked.Exchange(ref _pressed, 1);
        }
    }

    private static string Escaped(string text) => text.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\r", "").Replace("\n", "\\n");

    // as programs take their command line apart
    private static string Quoted(string argument)
    {
        var quoted = new StringBuilder("\"");
        var slashes = 0;
        foreach (var letter in argument)
        {
            if (letter == '"')
            {
                quoted.Append('\\', slashes + 1);
            }
            slashes = letter == '\\' ? slashes + 1 : 0;
            quoted.Append(letter);
        }
        return quoted.Append('\\', slashes).Append('"').ToString();
    }
}
