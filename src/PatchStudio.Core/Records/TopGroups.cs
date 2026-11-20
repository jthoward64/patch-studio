// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reflection;
using Loqui;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records;

/// <summary>The label of the top-level group holding every record of a type, as Mutagen reads it.</summary>
public static class TopGroups
{
    private static readonly ConcurrentDictionary<(GameRelease, Type), RecordType?> Known = new();

    /// <returns>Null for a type whose records sit inside other records' groups, such as cells or dialogue responses.</returns>
    public static RecordType? Of(GameRelease release, RecordKind kind) => Known.GetOrAdd((release, kind.Getter), key => Label(key.Item1, key.Item2));

    private static RecordType? Label(GameRelease release, Type getter) =>
        ModFactory.Activator(ModKey.FromFileName("Empty.esp"), release).TryGetTopLevelGroup(getter) is { } group
        && LoquiRegistration.GetRegister(group.ContainedRecordType)?.ClassType.GetField("GrupRecordType", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) is RecordType label
            ? (RecordType?)label
            : null;
}
