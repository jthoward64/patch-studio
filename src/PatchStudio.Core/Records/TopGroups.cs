// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reflection;
using Loqui;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records;

/// <summary>The labels of the top-level groups holding every record of a type, as Mutagen reads it.</summary>
public static class TopGroups
{
    private static readonly ConcurrentDictionary<(GameRelease, Type), IReadOnlySet<RecordType>?> Known = new();

    /// <returns>Null when any group may hold them.</returns>
    public static IReadOnlySet<RecordType>? Of(GameRelease release, RecordKind kind) =>
        Known.GetOrAdd((release, kind.Getter), _ => Label(release, kind.Getter) is { } own ? new HashSet<RecordType> { own } : NestedGroups.Of(release, kind));

    private static RecordType? Label(GameRelease release, Type getter) =>
        ModFactory.Activator(ModKey.FromFileName("Empty.esp"), release).TryGetTopLevelGroup(getter) is { } group
        && LoquiRegistration.GetRegister(group.ContainedRecordType)?.ClassType.GetField("GrupRecordType", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) is RecordType label
            ? (RecordType?)label
            : null;
}
