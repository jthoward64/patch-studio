// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>A zap of the outfit shown.</summary>
/// <param name="zap">The zap.</param>
/// <param name="isOn">Whether it takes its part away.</param>
/// <param name="isSet">Whether the user set it.</param>
/// <param name="choose">Told when the user sets it.</param>
/// <param name="reset">Told when the user takes that back.</param>
internal sealed class ZapRow(Zap zap, Func<Zap, bool> isOn, Func<string, bool> isSet, Action<string, bool> choose, Action<string> reset) : ReactiveObject
{
    public string Name => zap.Name;

    public bool IsOn
    {
        get => isOn(zap);
        set
        {
            if (value != IsOn)
            {
                choose(zap.Name, value);
            }
        }
    }

    public bool IsSet => isSet(zap.Name);

    /// <summary>Puts it back as the preset or the outfit has it.</summary>
    public void Reset() => reset(zap.Name);

    /// <summary>Shows how it is now.</summary>
    public void Refresh()
    {
        this.RaisePropertyChanged(nameof(IsOn));
        this.RaisePropertyChanged(nameof(IsSet));
    }
}
