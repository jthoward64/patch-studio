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

/// <summary>A config line with its section's kind and conditions.</summary>
internal sealed class BosLine
{
    // not the version, which holds the modlist while cached lines outlive it
    private readonly BosPropertyRules _rules;

    /// <param name="version">The version that reads it.</param>
    /// <param name="source">The line.</param>
    /// <param name="kind">Its section's kind.</param>
    /// <param name="section">Its section's name as written.</param>
    /// <param name="conditions">For a conditional section, its conditions as written.</param>
    /// <param name="text">The line as written.</param>
    public BosLine(BosVersion version, RuleSource source, BosKind kind, string section, string? conditions, string text)
    {
        (_rules, Source, Kind, Section, Conditions, Text) = (version.PropertyRules, source, kind, section, conditions, text);
        Fields = text.Split('|');
        Chance = version.Chance(Fields.ElementAtOrDefault(Swaps ? 3 : 2));
    }

    public RuleSource Source { get; }

    public BosKind Kind { get; }

    public string Section { get; }

    public string? Conditions { get; }

    public string Text { get; }

    /// <summary>The line's fields, split on <c>|</c> without trimming.</summary>
    public string[] Fields { get; }

    /// <summary>Whether it swaps a base, rather than only giving properties.</summary>
    public bool Swaps => Kind is BosKind.References or BosKind.Forms or BosKind.ConditionalForms;

    /// <summary>Its properties field as written; empty without one.</summary>
    public string PropertiesText => Fields.ElementAtOrDefault(Swaps ? 2 : 1) ?? "";

    /// <summary>Its properties field as BOS applies it.</summary>
    public BosProperties Properties => field ??= BosProperties.Parse(PropertiesText, _rules);

    /// <summary>Its chance; null for one BOS cannot read, which throws.</summary>
    public BosChance? Chance { get; }
}
