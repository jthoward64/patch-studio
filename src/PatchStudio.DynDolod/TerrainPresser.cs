// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Text.RegularExpressions;
using PatchStudio.Tools;

namespace PatchStudio.DynDolod;

/// <summary>Goes through xLODGen's windows from its start to its end.</summary>
/// <param name="worlds">The worlds it is to make terrain for.</param>
/// <param name="messages">Asks about messages it has no answer for.</param>
/// <param name="progress">Told the world it is at.</param>
internal sealed partial class TerrainPresser(IReadOnlyCollection<string> worlds, LodMessages messages, IProgress<LodProgress>? progress)
{
    private const string Main = "TfrmMain";

    private const string Application = "TApplication";

    private const string Options = "TfrmLODGen";

    // what it shows while it writes a report of a crash
    private const string Crash = "prgrAlertWndClass";

    // the one it has chosen at its start, which its list does not tell
    private const string Chosen = "Tamriel";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly HashSet<string> _worlds = worlds.ToHashSet(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _begun = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly Stopwatch _crashed = new();
    private Queue<int>? _turns;
    private int _all;
    private bool _pressed;
    private bool _works;
    private bool _closed;

    /// <summary>Whether it crashed and does not go on.</summary>
    public bool IsStuck => _crashed.Elapsed > Patience;

    /// <summary>Whether it offered none of the worlds.</summary>
    public bool NoWorlds => _all == 0 && _turns is not null;

    /// <summary>As <see cref="WindowedProgram.Run"/> asks.</summary>
    public ToolAction? Next(IReadOnlyList<ToolWindow> windows)
    {
        if (windows.Any(w => w.Itself.Class == Crash))
        {
            _crashed.Start();
        }
        else
        {
            _crashed.Reset();
        }
        var open = windows.Where(w => w.Itself.Enabled).ToList();
        foreach (var window in open.Where(w => w.Itself.Class is not (Main or Application or Options)))
        {
            if (messages.Ask(window) is { } answer)
            {
                return ToolAction.Press(answer);
            }
        }
        if (open.Find(w => w.Itself.Class == Options) is { } options && options.Controls.FirstOrDefault(c => c.Class == "TCheckListBox") is { } list)
        {
            _turns ??= Turns(list.Text.Split('\n'));
            if (_turns.TryDequeue(out var turn))
            {
                return ToolAction.Check(list, turn);
            }
            if (!_pressed && options.Button(_all == 0 ? "Cancel" : "Generate") is { } button)
            {
                _pressed = true;
                return ToolAction.Press(button);
            }
        }
        if (_pressed && !_closed && windows.FirstOrDefault(w => w.Itself.Class == Main) is { } main)
        {
            if (At().Match(main.Itself.Text) is { Success: true } at)
            {
                _works = true;
                Tell(at.Groups[1].Value);
            }
            else if ((_works || _all == 0) && main.Itself.Enabled && main.Itself.Text.Length > 0)
            {
                _closed = true;
                return ToolAction.Close(main);
            }
        }
        return null;
    }

    // each item is the world's editor ID, its name and its form
    private Queue<int> Turns(string[] items)
    {
        var offered = items.Select(i => i.Split(' ')[0]).ToList();
        _all = offered.Count(_worlds.Contains);
        return new(offered.Index().Where(w => _worlds.Contains(w.Item) != w.Item.Equals(Chosen, StringComparison.OrdinalIgnoreCase)).Select(w => w.Index));
    }

    private void Tell(string world)
    {
        if (_worlds.Contains(world) && _begun.Add(world))
        {
            progress?.Report(new(LodStage.Terrain, world, (_begun.Count - 1) / (double)_all));
        }
    }

    [GeneratedRegex(@"^\[Generating LOD\](?: \[([^\] ]+))?")]
    private static partial Regex At();
}
