// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reflection;
using Loqui;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records;

/// <summary>The record type in a plugin's headers that a Mutagen getter's records are written under.</summary>
internal static class RecordSignatures
{
    private static readonly ConcurrentDictionary<Type, RecordType> Signatures = new();

    // on each record's Loqui registration
    public static RecordType Of(Type getter) => Signatures.GetOrAdd(getter, g =>
        (RecordType)LoquiRegistration.GetRegister(g)!.GetType().GetField("TriggeringRecordType", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!);
}
