// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Tools;

/// <summary>A world or an option that is on or off.</summary>
/// <param name="name">What it is called.</param>
/// <param name="tip">What it does or needs; null when its name says it.</param>
/// <param name="on">Whether it starts on.</param>
/// <param name="hint">What was found to say it should be; null for nothing.</param>
/// <param name="key">The setting anchor key its control answers to; null for none.</param>
internal sealed class SwitchRow(string name, string? tip, bool on, SwitchHint? hint = null, string? key = null) : ReactiveObject
{
    public string Name => name;

    public string? Tip => tip;

    public SwitchHint? Hint => hint;

    public string? Key => key;

    public bool IsOn
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Note));
        }
    } = on;

    /// <summary>What was found, while the switch is not as it says; null otherwise.</summary>
    public string? Note => hint is { } found && found.Wanted != IsOn ? found.Note : null;
}
