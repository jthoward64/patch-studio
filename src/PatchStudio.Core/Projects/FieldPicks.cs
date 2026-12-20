// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>Which fields a Restored Fields layer gives back, as the user's changes from the default: a field whose setter carries Wrye Bash's tag for it,
/// or that no tag covers, is given back unless turned off, and any other only when turned on.</summary>
/// <param name="On">Fields given back against the default.</param>
/// <param name="Off">Fields left out against the default.</param>
public sealed record FieldPicks(IReadOnlySet<FieldPick> On, IReadOnlySet<FieldPick> Off)
{
    /// <summary>No changes: every field as the default has it.</summary>
    public static FieldPicks Default { get; } = new(new HashSet<FieldPick>(), new HashSet<FieldPick>());

    /// <summary>Whether the field is given back.</summary>
    /// <param name="pick">The field.</param>
    /// <param name="tagged">Whether its setter carries the tag for it, or no tag covers it.</param>
    public bool Picked(FieldPick pick, bool tagged) => tagged ? !Off.Contains(pick) : On.Contains(pick);

    /// <summary>These picks with one field given back or left out, kept only where that differs from the default.</summary>
    /// <param name="pick">The field.</param>
    /// <param name="tagged">Whether its setter carries the tag for it, or no tag covers it.</param>
    /// <param name="picked">Whether it is given back.</param>
    public FieldPicks With(FieldPick pick, bool tagged, bool picked)
    {
        HashSet<FieldPick> on = [.. On];
        HashSet<FieldPick> off = [.. Off];
        on.Remove(pick);
        off.Remove(pick);
        if (picked != tagged)
        {
            (picked ? on : off).Add(pick);
        }
        return new(on, off);
    }

    /// <inheritdoc/>
    public bool Equals(FieldPicks? other) => other is not null && On.SetEquals(other.On) && Off.SetEquals(other.Off);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(On.Count, Off.Count);
}
