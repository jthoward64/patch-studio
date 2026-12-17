// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Tools;

namespace PatchStudio.DynDolod;

/// <summary>Asks the user about a program's messages, each once.</summary>
/// <param name="name">The program.</param>
/// <param name="ask">Asks the user, and waits: the text of the button to press.</param>
internal sealed partial class LodMessages(string name, Func<LodQuestion, string> ask)
{
    private readonly HashSet<(string, string)> _answered = [];

    /// <summary>The last message the user answered; null for none.</summary>
    public string? Answered { get; private set; }

    /// <summary>The button the user chose for a window; null when it was asked before or has none.</summary>
    public ToolControl? Ask(ToolWindow window)
    {
        var buttons = window.Controls.Where(c => c.IsButton && c.Enabled && c.Text.Length > 0).ToList();
        if (buttons.Count == 0 || _answered.Contains(Key(window)))
        {
            return null;
        }
        var question = new LodQuestion(name, Said(window), [.. buttons.Select(b => Plain(b.Text))]);
        var answer = ask(question);
        Answered = question.Text;
        return Once(window, buttons.Find(b => Plain(b.Text) == answer));
    }

    /// <summary>The button the first time for a window, then null.</summary>
    public ToolControl? Once(ToolWindow window, ToolControl? button) => _answered.Add(Key(window)) ? button : null;

    // a later message can be in a window of the same ID
    private static (string, string) Key(ToolWindow window) => (window.Itself.Id, Said(window));

    private static string Said(ToolWindow window) => string.Join('\n', window.Controls
        .Where(c => !c.IsButton && c.Text.Trim().Length > 0 && !c.Text.StartsWith("<a ", StringComparison.Ordinal)).Select(c => Markup().Replace(c.Text, "").Trim()).DefaultIfEmpty(window.Itself.Text));

    // the letter after an ampersand is the one that presses it
    private static string Plain(string text) => text.Replace("&", "", StringComparison.Ordinal);

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Markup();
}
