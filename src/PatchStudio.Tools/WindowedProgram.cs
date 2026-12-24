// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>Runs a Windows program that is used through its windows, and presses what it is told to in them.</summary>
public static class WindowedProgram
{
    /// <summary>The program that runs and presses, beside the app.</summary>
    internal const string Helper = "PatchStudio.Tools.Windows.exe";

    /// <param name="host">Where it runs, made ready.</param>
    /// <param name="folder">A folder the host's programs see, for the helper that presses.</param>
    /// <param name="program">The program.</param>
    /// <param name="arguments">Its arguments.</param>
    /// <param name="press">Given the windows whenever what they show changes and after something was done in them, says what to do in them; null for nothing. The program goes on while it decides.</param>
    /// <param name="failure">As <see cref="ToolProcess.Run"/> takes it.</param>
    /// <param name="log">Given the lines of the program's log as it writes them; null for nowhere.</param>
    /// <param name="cancel">Stops it.</param>
    /// <exception cref="ToolFailedException">It does not start, or failed as told.</exception>
    /// <exception cref="OperationCanceledException">It was cancelled.</exception>
    public static void Run(
        IWindowsHost host, string folder, string program, IReadOnlyList<string> arguments, Func<IReadOnlyList<ToolWindow>, ToolAction?> press, Func<string, string?>? failure = null,
        ToolLog? log = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(press);
        var helper = Path.Combine(folder, Helper);
        File.Copy(Path.Combine(AppContext.BaseDirectory, Helper), helper, overwrite: true);
        List<(ToolControl Window, List<ToolControl> Controls)> shown = [];
        var ended = false;
        string? Answer(string line)
        {
            switch (line.TrimEnd('\r').Split('\t'))
            {
                case ["window", .. var window]:
                    shown.Add((Read(window), []));
                    return null;
                case ["control", .. var control] when shown.Count > 0:
                    shown[^1].Controls.Add(Read(control));
                    return null;
                case ["shown"]:
                    var windows = shown.Select(w => new ToolWindow(w.Window, w.Controls)).ToList();
                    shown = [];
                    return press(windows)?.Line;
                case ["log", var written]:
                    log?.Add(Unescaped(written));
                    return null;
                case ["ended", ..]:
                    ended = true;
                    return null;
                default:
                    return null;
            }
        }
        var (_, printed) = ToolProcess.Run(host.Command(helper, [host.PathOf(program), .. arguments]), failure, Answer, log, cancel);
        if (!ended)
        {
            throw new ToolFailedException(ToolFailure.DidNotStart, printed, Path.GetFileName(program));
        }
    }

    private static ToolControl Read(string[] fields) => new(fields[0], fields[1], fields[2] == "1", Unescaped(fields.ElementAtOrDefault(3) ?? ""));

    private static string Unescaped(string text)
    {
        if (!text.Contains('\\', StringComparison.Ordinal))
        {
            return text;
        }
        var plain = new System.Text.StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            plain.Append(text[i] != '\\' || ++i == text.Length ? text[Math.Min(i, text.Length - 1)] : text[i] switch { 'n' => '\n', 't' => '\t', var other => other });
        }
        return plain.ToString();
    }
}
