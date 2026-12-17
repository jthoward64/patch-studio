// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using PatchStudio.Tools;

namespace PatchStudio.DynDolod;

/// <summary>Goes through the windows of TexGen or DynDOLOD from its start to its end, and asks about messages it has no answer for.</summary>
/// <param name="steps">The buttons to press in its settings, each once, by the class of the window they are in.</param>
/// <param name="last">The button that ends it once it is done, keeping what it made.</param>
/// <param name="messages">Asks about the others.</param>
internal sealed class LodPresser(IReadOnlyList<(string Window, string Button)> steps, string last, LodMessages messages)
{
    private const string Main = "TfrmMain";

    private const string Application = "TApplication";

    // only the message at the end offers it; others can have the button that ends it too
    private const string Zip = "Zip and Exit";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly Queue<(string Window, string Button)> _steps = new(steps);
    private readonly HashSet<string> _settings = [with(StringComparer.Ordinal), .. steps.Select(s => s.Window)];
    private readonly Stopwatch _idle = new();

    /// <summary>Whether it was told to end and keep what it made.</summary>
    public bool Ended { get; private set; }

    /// <summary>Whether it waits in its settings with nothing left to press, such as after the user cancelled.</summary>
    public bool IsStuck => _idle.Elapsed > Patience;

    /// <summary>The button to press now; null for none.</summary>
    public ToolControl? Next(IReadOnlyList<ToolWindow> windows)
    {
        var open = windows.Where(w => w.Itself.Enabled && w.Itself.Class is not (Main or Application)).ToList();
        foreach (var window in open.Where(w => !_settings.Contains(w.Itself.Class)))
        {
            if (window.Button(last) is { } end && window.Controls.Any(c => c.IsButton && c.Text.EndsWith(Zip, StringComparison.Ordinal)))
            {
                Ended = true;
                return messages.Once(window, end);
            }
            if (messages.Ask(window) is { } answer)
            {
                return answer;
            }
        }
        if (_steps.TryPeek(out var step) && open.Find(w => w.Itself.Class == step.Window)?.Button(step.Button) is { } button)
        {
            _steps.Dequeue();
            return button;
        }
        if (_steps.Count == 0 && open.Exists(w => _settings.Contains(w.Itself.Class)))
        {
            _idle.Start();
        }
        else
        {
            _idle.Reset();
        }
        return null;
    }
}
