// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>A world or an option that is on or off.</summary>
/// <param name="name">What it is called.</param>
/// <param name="tip">What it does or needs; null when its name says it.</param>
/// <param name="on">Whether it starts on.</param>
internal sealed class LodSwitchRow(string name, string? tip, bool on) : ReactiveObject
{
    public string Name => name;

    public string? Tip => tip;

    public bool IsOn
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = on;
}
