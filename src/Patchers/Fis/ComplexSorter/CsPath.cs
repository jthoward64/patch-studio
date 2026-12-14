// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>An xEdit element path such as <c>DNAM - Data\Animation Type</c>, resolved on a record as xEdit's <c>ElementByPath</c> resolves it.</summary>
internal sealed class CsPath
{
    /// <summary>The record type a mod's rule file names for rules on every type.</summary>
    public const string AnyType = "ALL";

    private readonly string[] _segments;
    private readonly ConcurrentDictionary<string, Step[]?> _steps = new(StringComparer.Ordinal);

    private CsPath(string[] segments) => _segments = segments;

    public static CsPath Of(string text) => new(text.Split('\\'));

    /// <summary>The element it names on records of a signature; null when PatchStudio does not read it there.</summary>
    public CsField? Field(string signature) => Steps(signature) is [.., var last] ? last.Member : null;

    /// <summary>Whether a section for a record type may read it; one for every type reads it when any type has it.</summary>
    public bool ReadOn(string recordType) =>
        recordType == AnyType ? CsRecordTypes.All.Any(s => Field(s) is not null) : Field(recordType) is not null;

    /// <returns>Null when the record lacks it, or PatchStudio does not read it on the record's type.</returns>
    public CsElement? Resolve(CsRecord record)
    {
        if (Steps(record.Signature) is not [_, ..] steps)
        {
            return null;
        }
        object value = record;
        foreach (var (container, member, position) in steps)
        {
            if (container.Value(value, member, position) is not { } next)
            {
                return null;
            }
            value = next;
        }
        return new CsElement(steps[^1].Member, value, record);
    }

    private Step[]? Steps(string signature) => _steps.GetOrAdd(signature, s => Compile(CsSchema.Root(s)));

    private Step[]? Compile(CsField root)
    {
        var steps = new List<Step>();
        var field = root;
        foreach (var segment in _segments)
        {
            if (field.Member(segment) is not var (member, position))
            {
                return null;
            }
            steps.Add(new Step(field, member, position));
            field = member;
        }
        return [.. steps];
    }

    private readonly record struct Step(CsField Container, CsField Member, int Position);
}
