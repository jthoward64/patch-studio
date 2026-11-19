// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Bos;

/// <summary>What a section's lines do, by its name (Manager.cpp:44-95).</summary>
internal enum BosKind
{
    /// <summary>Any other unconditional name, the lines before any header included: swaps keyed by reference.</summary>
    References,

    /// <summary><c>[Forms]</c>: swaps keyed by base.</summary>
    Forms,

    /// <summary><c>[Transforms]</c> or <c>[Properties]</c>: properties keyed by reference or base.</summary>
    Transforms,

    /// <summary><c>[Forms|...]</c>: swaps keyed by base, where the conditions hold.</summary>
    ConditionalForms,

    /// <summary>Any other <c>[X|...]</c>: properties keyed by base, where the conditions hold.</summary>
    ConditionalTransforms,
}

/// <summary>A condition of a conditional section: a form or a name, true when the reference is there; negated, false then.</summary>
internal sealed record BosCondition(string Text, bool Negated);

/// <summary>A config line with its section's kind and conditions.</summary>
/// <param name="Source">The line.</param>
/// <param name="Kind">Its section's kind.</param>
/// <param name="Group">For a conditional section, the id groups are ordered by: the file's name, <c>|</c> and the condition text.</param>
/// <param name="Conditions">For a conditional section, its conditions.</param>
/// <param name="Section">Its section's name as written.</param>
/// <param name="Text">The line as written.</param>
internal sealed record BosLine(RuleSource Source, BosKind Kind, string? Group, IReadOnlyList<BosCondition> Conditions, string Section, string Text)
{
    /// <summary>The line's fields, split on <c>|</c> without trimming.</summary>
    public string[] Fields => field ??= Text.Split('|');

    /// <summary>Whether it swaps a base, rather than only giving properties.</summary>
    public bool Swaps => Kind is BosKind.References or BosKind.Forms or BosKind.ConditionalForms;

    /// <summary>Its properties field; null when it has none.</summary>
    public string? Properties => Fields.ElementAtOrDefault(Swaps ? 2 : 1);

    /// <summary>Its chance field; null when it has none.</summary>
    public string? Chance => Fields.ElementAtOrDefault(Swaps ? 3 : 2);

    /// <summary>Its properties field as BOS applies it, read once.</summary>
    public BosProperties Parsed => field ??= BosProperties.Parse(Properties);

    /// <summary>Its chance in percent as <see cref="BosChance.Of"/> reads it, read once.</summary>
    public double? ChancePercent => ChanceRead.Value;

    // boxed, as no chance read is an answer too
    private System.Runtime.CompilerServices.StrongBox<double?> ChanceRead => field ??= new(BosChance.Of(Chance));

    // a line is itself: its source sets it apart from every other, and what it has read is no part of what it is
    public bool Equals(BosLine? other) => ReferenceEquals(this, other);

    public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
}
