// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Patching;

/// <summary>One step of a project's ordered list: the same step in two derivations of the list is the same rule instance at the same place.</summary>
/// <param name="rule">The rule, as the action adding it holds it.</param>
/// <param name="place">Orders it among the steps, as <see cref="ReplaySteps"/> gives it.</param>
/// <param name="compiled">What the rule's filter limits it to, and its compiled test.</param>
internal sealed class ReplayStep(Rule rule, IReadOnlyList<int> place, CompiledRule compiled) : IEquatable<ReplayStep>
{
    public Rule Rule => rule;

    public IReadOnlyList<int> Place => place;

    /// <summary>Its compiled filter; null when the filter only names forms, which every record it names matches.</summary>
    public RecordMatch? Match => compiled.Match;

    /// <summary>The only records it can apply to, in the order the filter names them; null when it names none.</summary>
    public IReadOnlyList<FormKey>? Forms => compiled.Forms;

    /// <summary>The record types it is limited to when it names no records; null when it names neither.</summary>
    public IReadOnlyList<string>? Types => compiled.Types;

    public bool Equals(ReplayStep? other) => other is not null && ReferenceEquals(rule, other.Rule) && place.SequenceEqual(other.Place);

    public override bool Equals(object? obj) => Equals(obj as ReplayStep);

    public override int GetHashCode()
    {
        var hash = RuntimeHelpers.GetHashCode(rule);
        foreach (var part in place)
        {
            hash = HashCode.Combine(hash, part);
        }
        return hash;
    }
}
