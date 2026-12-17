// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Text.RegularExpressions;
using PatchStudio.Tools;

namespace PatchStudio.DynDolod;

/// <summary>Goes through the windows of TexGen or DynDOLOD from its start to its end, and asks about messages it has no answer for.</summary>
/// <param name="name">The program.</param>
/// <param name="steps">The buttons to press in its settings, each once, by the class of the window they are in.</param>
/// <param name="last">The button that ends it once it is done, keeping what it made.</param>
/// <param name="ask">Asks the user, and waits: the text of the button to press.</param>
internal sealed partial class LodPresser(string name, IReadOnlyList<(string Window, string Button)> steps, string last, Func<LodQuestion, string> ask)
{
    private const string Main = "TfrmMain";

    private const string Application = "TApplication";

    // only the message at the end offers it; others can have the button that ends it too
    private const string Zip = "Zip and Exit";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly Queue<(string Window, string Button)> _steps = new(steps);
    private readonly HashSet<string> _settings = [with(StringComparer.Ordinal), .. steps.Select(s => s.Window)];
    private readonly HashSet<(string, string)> _answered = [];
    private readonly Stopwatch _idle = new();

    /// <summary>Whether it was told to end and keep what it made.</summary>
    public bool Ended { get; private set; }

    /// <summary>The last message the user answered; null for none.</summary>
    public string? Answered { get; private set; }

    /// <summary>Whether it waits in its settings with nothing left to press, such as after the user cancelled.</summary>
    public bool IsStuck => _idle.Elapsed > Patience;

    /// <summary>As <see cref="WindowedProgram.Run"/> asks.</summary>
    public ToolControl? Next(IReadOnlyList<ToolWindow> windows)
    {
        var open = windows.Where(w => w.Itself.Enabled && w.Itself.Class is not (Main or Application)).ToList();
        foreach (var window in open.Where(w => !_settings.Contains(w.Itself.Class)))
        {
            if (window.Button(last) is { } end && window.Controls.Any(c => c.IsButton && c.Text.EndsWith(Zip, StringComparison.Ordinal)))
            {
                Ended = true;
                return Once(window, end);
            }
            var buttons = window.Controls.Where(c => c.IsButton && c.Enabled && c.Text.Length > 0).ToList();
            if (buttons.Count > 0 && !_answered.Contains(Key(window)))
            {
                var question = new LodQuestion(name, Said(window), [.. buttons.Select(b => Plain(b.Text))]);
                var answer = ask(question);
                Answered = question.Text;
                return Once(window, buttons.Find(b => Plain(b.Text) == answer));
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

    private ToolControl? Once(ToolWindow window, ToolControl? button) => _answered.Add(Key(window)) ? button : null;

    // a later message can be in a window of the same ID
    private static (string, string) Key(ToolWindow window) => (window.Itself.Id, Said(window));

    private static string Said(ToolWindow window) => string.Join('\n', window.Controls
        .Where(c => !c.IsButton && c.Text.Trim().Length > 0 && !c.Text.StartsWith("<a ", StringComparison.Ordinal)).Select(c => Markup().Replace(c.Text, "").Trim()).DefaultIfEmpty(window.Itself.Text));

    // the letter after an ampersand is the one that presses it
    private static string Plain(string text) => text.Replace("&", "", StringComparison.Ordinal);

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Markup();
}
