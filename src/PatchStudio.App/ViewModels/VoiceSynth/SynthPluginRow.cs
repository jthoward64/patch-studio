// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using PatchStudio.VoiceSynth;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.VoiceSynth;

/// <summary>A plugin whose silent lines to make voice files for, or not.</summary>
/// <param name="plugin">The plugin.</param>
/// <param name="on">Whether it starts ticked.</param>
internal sealed class SynthPluginRow(SilentPlugin plugin, bool on) : ReactiveObject
{
    public string Name { get; } = plugin.Plugin.FileName;

    /// <summary>How many silent lines it has, and how many of those only the player says.</summary>
    public string Detail => plugin.Player == 0 ? Formats.Format(Formats.SynthLines, plugin.Lines) : Formats.Format(Formats.SynthLinesPlayer, plugin.Lines, plugin.Player);

    public bool IsOn
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = on;
}
