// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>SkyPatcher's checks of a value's text (utility.cpp:250-291).</summary>
internal static class SkyPatcherValues
{
    private static readonly string[] Off = ["none", "false", "no", "0", "off"];

    /// <summary>As <c>IsSwitchOn</c>: anything but empty, <c>none</c>, <c>false</c>, <c>no</c>, <c>0</c> or <c>off</c>, in any case; absent is off.</summary>
    public static bool IsSwitchOn(string? value) =>
        value is not null && TrimAllSpace(value) is { Length: > 0 } on && !Off.Any(off => on.Equals(off, StringComparison.OrdinalIgnoreCase));

    /// <summary>As <c>IsNullValue</c>: <c>null</c> in any case.</summary>
    public static bool IsNull(string value) => TrimAllSpace(value).Equals("null", StringComparison.OrdinalIgnoreCase);

    private static string TrimAllSpace(string value) => value.Trim(' ', '\t', '\r', '\n');
}
