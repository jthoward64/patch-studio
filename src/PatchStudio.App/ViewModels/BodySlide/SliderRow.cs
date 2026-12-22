// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>A slider of the outfit shown, in percent.</summary>
/// <param name="slider">The slider.</param>
/// <param name="now">Where it is, at both ends.</param>
/// <param name="held">What holds it by name, null for nothing.</param>
/// <param name="isSet">Whether the user set it.</param>
/// <param name="move">Told where the user moves it.</param>
/// <param name="reset">Told when the user takes that back.</param>
internal class SliderRow(
    Slider slider, Func<Slider, SliderValue> now, Func<string, HeldSlider?> held, Func<string, bool> isSet, Action<string, SliderValue> move, Action<string> reset) : ReactiveObject
{
    private const float Most = 1000;

    public string Name => slider.Name;

    /// <summary>The toggle that holds it; null for none.</summary>
    public string? HeldBy => held(slider.Name) is { } by ? Formats.Format(Formats.OutfitSliderHeld, by.By) : null;

    public bool IsFree => held(slider.Name) is null;

    /// <summary>At the lowest weight; cleared, it keeps the last number.</summary>
    public decimal? Small
    {
        get => Shown(Value.Small);
        set => Move(value, Value.Small, v => new(v, null));
    }

    /// <summary>At the highest weight; cleared, it keeps the last number.</summary>
    public decimal? Big
    {
        get => Shown(Value.Big);
        set => Move(value, Value.Big, v => new(null, v));
    }

    /// <summary><see cref="Small"/> as far as the track goes.</summary>
    public double SmallTrack
    {
        get => Track(Value.Small);
        set => Drag(value, Value.Small, v => new(v, null));
    }

    /// <summary><see cref="Big"/> as far as the track goes.</summary>
    public double BigTrack
    {
        get => Track(Value.Big);
        set => Drag(value, Value.Big, v => new(null, v));
    }

    /// <summary>Whether the user set it, at either end.</summary>
    public bool IsSet => isSet(slider.Name);

    /// <summary>Puts it back where the preset or the outfit has it.</summary>
    public void Reset() => reset(slider.Name);

    /// <summary>Shows where it is now.</summary>
    public virtual void Refresh()
    {
        foreach (var property in new[] { nameof(Small), nameof(Big), nameof(SmallTrack), nameof(BigTrack), nameof(IsSet), nameof(HeldBy), nameof(IsFree) })
        {
            this.RaisePropertyChanged(property);
        }
    }

    private SliderValue Value => held(slider.Name)?.Value.Over(now(slider)) ?? now(slider);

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
