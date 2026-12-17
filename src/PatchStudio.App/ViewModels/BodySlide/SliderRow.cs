// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>A slider of the outfit shown, in percent.</summary>
/// <param name="slider">The slider.</param>
/// <param name="now">Where it is, at both ends.</param>
/// <param name="isSet">Whether the user set it.</param>
/// <param name="move">Told where the user moves it.</param>
/// <param name="reset">Told when the user takes that back.</param>
internal sealed class SliderRow(Slider slider, Func<Slider, SliderValue> now, Func<string, bool> isSet, Action<string, SliderValue> move, Action<string> reset) : ReactiveObject
{
    private const float Most = 1000;

    public string Name => slider.Name;

    /// <summary>At the lowest weight; cleared, it keeps the last number.</summary>
    public decimal? Small
    {
        get => Shown(now(slider).Small);
        set => Move(value, now(slider).Small, v => new(v, null));
    }

    /// <summary>At the highest weight; cleared, it keeps the last number.</summary>
    public decimal? Big
    {
        get => Shown(now(slider).Big);
        set => Move(value, now(slider).Big, v => new(null, v));
    }

    /// <summary><see cref="Small"/> as far as the track goes.</summary>
    public double SmallTrack
    {
        get => Track(now(slider).Small);
        set => Drag(value, now(slider).Small, v => new(v, null));
    }

    /// <summary><see cref="Big"/> as far as the track goes.</summary>
    public double BigTrack
    {
        get => Track(now(slider).Big);
        set => Drag(value, now(slider).Big, v => new(null, v));
    }

    /// <summary>Whether the user set it, at either end.</summary>
    public bool IsSet => isSet(slider.Name);

    /// <summary>Puts it back where the preset or the outfit has it.</summary>
    public void Reset() => reset(slider.Name);

    /// <summary>Shows where it is now.</summary>
    public void Refresh()
    {
        foreach (var property in new[] { nameof(Small), nameof(Big), nameof(SmallTrack), nameof(BigTrack), nameof(IsSet) })
        {
            this.RaisePropertyChanged(property);
        }
    }

    private static decimal Shown(float? value) => (decimal)Math.Clamp(value ?? 0, -Most, Most);

    private static double Track(float? value) => Math.Clamp(value ?? 0, 0, 100);

    private void Move(decimal? value, float? before, Func<float, SliderValue> make)
    {
        if (value is { } set && set != Shown(before))
        {
            move(slider.Name, make((float)set));
        }
    }

    // a value past the track's ends stays until the thumb is moved
    private void Drag(double value, float? before, Func<float, SliderValue> make)
    {
        if (Math.Abs(value - Track(before)) >= 0.5)
        {
            move(slider.Name, make((float)Math.Round(value)));
        }
    }
}
