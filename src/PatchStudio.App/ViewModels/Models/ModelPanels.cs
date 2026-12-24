// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Globalization;
using PatchStudio.ViewModels.Workspaces;

namespace PatchStudio.ViewModels.Models;

/// <summary>
/// The panels showing a subject's models, textures and meshes, by panel ID: the first of a kind by the kind's name, another as
/// <c>kind:number</c>. Each shows the focused subject unless pinned, and catches up with the focus once unpinned.
/// </summary>
/// <param name="make">Makes a panel of a kind, by the kind's name.</param>
internal sealed class ModelPanels(IReadOnlyDictionary<string, Func<ISubjectPanel>> make) : IDisposable
{
    private readonly Dictionary<string, ISubjectPanel> _panels = [with(StringComparer.Ordinal)];
    // what each panel was last asked to show
    private readonly Dictionary<ISubjectPanel, ISubject> _showing = [];
    private ISubject? _focus;

    /// <returns>The kind a panel ID names.</returns>
    public static string KindOf(string id) => id.Split(':')[0];

    /// <returns>Whether a panel ID names another of its kind rather than the first.</returns>
    public static bool IsCopy(string id) => id.Contains(':', StringComparison.Ordinal);

    /// <returns>The number of another of its kind, as its title shows it.</returns>
    public static string NumberOf(string id) => id[(id.IndexOf(':', StringComparison.Ordinal) + 1)..];

    /// <returns>The panel with that ID, made at its first asking; null for an ID of no kind.</returns>
    public ISubjectPanel? For(string id)
    {
        if (_panels.TryGetValue(id, out var panel))
        {
            return panel;
        }
        if (!make.TryGetValue(KindOf(id), out var made))
        {
            return null;
        }
        _panels[id] = panel = made();
        panel.PropertyChanged += Unpinned;
        if (_focus is { } focus)
        {
            Show(panel, focus);
        }
        return panel;
    }

    /// <returns>An ID no panel of the kind has yet.</returns>
    public string NextId(string kind) =>
        Enumerable.Range(2, _panels.Count + 1).Select(n => $"{kind}:{n.ToString(CultureInfo.InvariantCulture)}").First(id => !_panels.ContainsKey(id));

    /// <summary>Shows the focused subject in each panel not pinned, or nothing when null.</summary>
    public void Focus(ISubject? subject)
    {
        _focus = subject;
        foreach (var panel in _panels.Values.Where(p => !p.IsPinned))
        {
            Show(panel, subject);
        }
    }

    /// <summary>What the panels show and what is focused, each once.</summary>
    public IReadOnlyList<ISubject> Showing => [.. (_focus is { } focus ? _showing.Values.Prepend(focus) : _showing.Values).DistinctBy(s => s.Key)];

    /// <summary>Shows in every panel, pinned or out of view too, its subject as the modlist read again has it, and nothing once it is gone.</summary>
    /// <param name="found">Each of <see cref="Showing"/> the modlist still has, by its key.</param>
    public void Move(IReadOnlyDictionary<object, ISubject> found)
    {
        _focus = Moved(_focus);
        foreach (var panel in _panels.Values)
        {
            var shown = Moved(_showing.GetValueOrDefault(panel));
            if (shown is { } now)
            {
                _showing[panel] = now;
            }
            else if (!_showing.Remove(panel))
            {
                continue;
            }
            panel.Move(shown);
        }

        ISubject? Moved(ISubject? shown) => shown is null ? null : found.GetValueOrDefault(shown.Key);
    }

    /// <summary>Lets go of a panel closed for good.</summary>
    public void Release(string id)
    {
        if (_panels.Remove(id, out var panel))
        {
            panel.PropertyChanged -= Unpinned;
            _showing.Remove(panel);
            panel.Dispose();
        }
    }

    /// <summary>Lets go of every panel that is another of its kind and that the layout does not have.</summary>
    /// <param name="laid">The IDs of the panels the layout has.</param>
    public void ReleaseCopiesBut(IReadOnlySet<string> laid)
    {
        foreach (var id in _panels.Keys.Where(id => IsCopy(id) && !laid.Contains(id)).ToList())
        {
            Release(id);
        }
    }

    public void Dispose()
    {
        foreach (var id in _panels.Keys.ToList())
        {
            Release(id);
        }
    }

    private void Unpinned(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ISubjectPanel.IsPinned) && sender is ISubjectPanel { IsPinned: false } panel && _focus is { } focus)
        {
            Show(panel, focus);
        }
    }

    private void Show(ISubjectPanel panel, ISubject? subject)
    {
        if (subject is null)
        {
            _showing.Remove(panel);
        }
        else
        {
            _showing[panel] = subject;
        }
        panel.Show(subject);
    }
}
