// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.LipSync;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.LipSync;

/// <summary>A mod whose voice files to make lip data for, or not.</summary>
/// <param name="mod">The mod.</param>
/// <param name="game">What the game is called.</param>
/// <param name="on">Whether it starts ticked.</param>
internal sealed class LipModRow(LipMod mod, string game, bool on) : ReactiveObject
{
    public string Key => mod.Name;

    public string Name => mod.IsGame ? game : mod.Name;

    public int Files => mod.Files;

    /// <summary>Whether lip data can be made for any of its files.</summary>
    public bool CanBeOn => mod.Files > 0;

    /// <summary>How many files it has, and how many of those lip data cannot be made for.</summary>
    public string Detail => mod.LeftOut == 0 ? Formats.Format(Formats.LipsFiles, mod.Files) : Formats.Format(Formats.LipsFilesLeftOut, mod.Files, mod.LeftOut);

    public string? Tip => mod.LeftOut == 0 ? null : Strings.LipsLeftOutTip;

    public bool IsOn
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = on && mod.Files > 0;
}
