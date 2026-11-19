// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>Adds an effect, without conditions, after a magic item's others or before them.</summary>
/// <param name="Effect">Its magic effect.</param>
/// <param name="Magnitude">Its magnitude.</param>
/// <param name="Area">Its area.</param>
/// <param name="Duration">Its duration, in seconds.</param>
/// <param name="First">Whether it goes before the others.</param>
public sealed record AddEffect(FormKey Effect, float Magnitude, int Area, int Duration, bool First = false) : Change;

/// <summary>Takes every effect of a magic effect off a magic item.</summary>
public sealed record RemoveEffect(FormKey Effect) : Change;

/// <summary>Takes every effect off a magic item.</summary>
public sealed record ClearEffects : Change;

/// <summary>Sets the values given on a magic item's effects of a magic effect, or on its first effect, then multiplies their magnitude.</summary>
/// <param name="Effect">The magic effect whose effects change; null for the first effect, whichever it is.</param>
/// <param name="Magnitude">The magnitude; null to keep it.</param>
/// <param name="Area">The area; null to keep it.</param>
/// <param name="Duration">The duration; null to keep it.</param>
/// <param name="MagnitudeFactor">What the magnitude is then multiplied by; null for nothing.</param>
public sealed record SetEffectValues(FormKey? Effect, float? Magnitude, int? Area, int? Duration, float? MagnitudeFactor = null) : Change
{
    /// <summary>The effect as the change leaves it, in the game's float and wrapping 32-bit arithmetic.</summary>
    public RecordEffect Apply(RecordEffect effect)
    {
        var magnitude = Magnitude ?? effect.Magnitude;
        return effect with
        {
            Magnitude = MagnitudeFactor is { } factor ? magnitude * factor : magnitude,
            Area = Area ?? effect.Area,
            Duration = Duration ?? effect.Duration,
        };
    }
}

/// <summary>Adds to the values given on a magic item's effects of a magic effect.</summary>
/// <param name="Effect">The magic effect whose effects change.</param>
/// <param name="Magnitude">Added to the magnitude; null for nothing.</param>
/// <param name="Area">Added to the area; null for nothing.</param>
/// <param name="Duration">Added to the duration; null for nothing.</param>
public sealed record AddToEffectValues(FormKey Effect, float? Magnitude, int? Area, int? Duration) : Change
{
    /// <summary>The effect as the change leaves it, in the game's float and wrapping 32-bit arithmetic.</summary>
    public RecordEffect Apply(RecordEffect effect) => effect with
    {
        Magnitude = effect.Magnitude + (Magnitude ?? 0),
        Area = unchecked(effect.Area + (Area ?? 0)),
        Duration = unchecked(effect.Duration + (Duration ?? 0)),
    };
}
