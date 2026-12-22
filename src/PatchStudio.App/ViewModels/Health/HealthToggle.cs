// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Health;

/// <summary>A button showing or hiding some of the findings, with how many there are.</summary>
/// <param name="level">The level it is about; null for the ones the user set aside, of any level.</param>
/// <param name="text">What it shows.</param>
/// <param name="tip">More about it; null when its text says enough.</param>
internal sealed class HealthToggle(HealthLevel? level, string text, string? tip = null) : ReactiveObject
{
    public HealthLevel? Level => level;

    public string Text => text;

    public string? Tip => tip;

    public string? Glyph => level is { } of ? HealthGlyph.Of(of) : null;

    public bool IsOn
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = level is not null;

    public int Count
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
