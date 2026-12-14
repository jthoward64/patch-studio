// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records;

/// <summary>The name the game shows, on records where it may be left out and on those that always carry one, such as Fallout 4's keys.</summary>
public static class RecordNames
{
    /// <summary>Whether records of a type carry a name.</summary>
    public static bool Carried(Type getter) => getter.IsAssignableTo(typeof(INamedGetter)) || getter.IsAssignableTo(typeof(INamedRequiredGetter));

    public static bool Carries(IMajorRecordGetter record) => record is INamedGetter or INamedRequiredGetter;

    /// <returns>The name; null for none, or an empty one the record must carry.</returns>
    public static string? Read(IMajorRecordGetter record) => record switch
    {
        INamedGetter named => named.Name,
        INamedRequiredGetter { Name.Length: > 0 } required => required.Name,
        _ => null,
    };

    /// <summary>Sets the name; null clears it, or empties one the record always carries.</summary>
    public static void Write(IMajorRecord record, string? name)
    {
        switch (record)
        {
            case INamed named:
                named.Name = name;
                break;
            case INamedRequired required:
                required.Name = name ?? "";
                break;
            default:
                throw new ArgumentException($"{record.GetType().Name} carries no name", nameof(record));
        }
    }
}
