// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>A day as Fallout 4's version control stamps it, which PCMB and VISI take.</summary>
internal static class PrevisStamp
{
    /// <summary>Year since 2000 above bit 9, month above bit 5, day below.</summary>
    public static ushort Of(DateOnly day) => (ushort)(((day.Year - 2000) << 9) | (day.Month << 5) | day.Day);
}
