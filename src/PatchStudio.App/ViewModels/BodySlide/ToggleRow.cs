// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>A toggle of the outfit shown.</summary>
/// <param name="toggle">The toggle.</param>
/// <param name="now">Where it is, at both ends.</param>
/// <param name="isSet">Whether the user set it.</param>
/// <param name="move">Told where the user sets it.</param>
/// <param name="reset">Told when the user takes that back.</param>
internal sealed class ToggleRow(Toggle toggle, Func<Slider, SliderValue> now, Func<string, bool> isSet, Action<string, SliderValue> move, Action<string> reset)
    : SliderRow(toggle, now, _ => null, isSet, move, reset)
{
    private readonly Func<Slider, SliderValue> _now = now;
    private readonly Action<string, SliderValue> _set = move;

    public bool IsOn
    {
        get => _now(toggle).Big > 0;
        set
        {
            if (value != IsOn)
            {
                _set(toggle.Name, value ? new(100, 100) : new(0, 0));
            }
        }
    }

    public override void Refresh()
    {
        base.Refresh();
        this.RaisePropertyChanged(nameof(IsOn));
    }
}
