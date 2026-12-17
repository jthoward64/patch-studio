// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Diagnostics;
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
/// It reads <c>press id</c>, <c>check id item</c>, which turns an item of a list of checks round, and <c>close id</c>, which first gives the window time to finish.
/// </remarks>
internal static class Program
{
    private const int Moment = 250;

    // xEdit puts its messages into its window, and so its log, every half a second
    private const int Settle = 2000;

    private static int _pressed;

    private static int Main(string[] args)
    {
        using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
        using var program = Process.Start(new ProcessStartInfo(args[0], string.Join(" ", args.Skip(1).Select(Quoted)))
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(args[0]),
        });
        new Thread(Listen) { IsBackground = true }.Start();
        var last = "";
        while (!program.WaitForExit(Moment))
        {
            var pressed = Interlocked.Exchange(ref _pressed, 0) == 1;
            var shown = Shown(program.Id);
            if (pressed || shown != last)
            {
                last = shown;
                output.Write(shown + "shown\n");
            }
        }
        output.Write("ended\t" + program.ExitCode.ToString(CultureInfo.InvariantCulture) + "\n");
        return 0;
    }

    private static string Shown(int process)
    {
        var text = new StringBuilder();
        foreach (var window in Native.Windows(process))
        {
            Append(text, "window", window);
            foreach (var control in Native.Controls(window))
            {
                Append(text, "control", control);
            }
        }
        return text.ToString();
    }

    private static void Append(StringBuilder to, string kind, IntPtr window) => to.Append(string.Join(
        "\t", kind, window.ToInt64().ToString(CultureInfo.InvariantCulture), Native.Class(window), Native.IsWindowEnabled(window) ? "1" : "0", Escaped(Native.Class(window).EndsWith("ListBox", StringComparison.Ordinal) ? Native.Items(window) : Native.Text(window)))).Append('\n');

    private static void Listen()
    {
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
