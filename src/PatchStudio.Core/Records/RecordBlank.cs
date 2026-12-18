// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records;

internal static class RecordBlank
{
    /// <summary>A record of the type as Mutagen makes a new one.</summary>
    /// <param name="release">The game.</param>
    /// <param name="type">The record's class.</param>
    /// <param name="form">Its FormKey.</param>
    public static IMajorRecord Of(GameRelease release, Type type, FormKey form)
    {
        var made = type.GetConstructors().First(c => c.GetParameters() is [{ ParameterType: var key }, { ParameterType.IsEnum: true }] && key == typeof(FormKey));
        var releaseType = made.GetParameters()[1].ParameterType;
        return (IMajorRecord)made.Invoke([form, Enum.Parse(releaseType, release.ToString())]);
    }
}
