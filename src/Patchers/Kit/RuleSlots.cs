// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>Biped slots as SkyPatcher and RobCo Patcher number them in rule lines: the flag's bit, so slot 30 is 0.</summary>
public static class RuleSlots
{
    public static string Write(int slot) => (slot - BipedSlotFlags.First).ToString(CultureInfo.InvariantCulture);
}
