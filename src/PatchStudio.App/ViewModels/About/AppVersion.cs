// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.About;

/// <summary>The version this build reports.</summary>
internal static class AppVersion
{
    public static string Current { get; } = Of(typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "");

    /// <summary>The version as About shows it.</summary>
    public static string Line { get; } = Formats.Format(Formats.AboutVersion, Current);

    /// <param name="informational">An informational version, its commit after a <c>+</c> when it has one.</param>
    /// <returns>The version, with its commit shortened to seven characters in brackets.</returns>
    public static string Of(string informational) => informational.Split('+', 2) switch
    {
        [var version, { Length: > 0 } commit] => $"{version} ({commit[..Math.Min(7, commit.Length)]})",
        [var version, ..] => version,
        [] => informational,
    };
}
