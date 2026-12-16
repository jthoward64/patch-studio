// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Patching;

/// <summary>One step of a project's ordered list, kept as the same object while its rule stays in the same order among the others.</summary>
/// <param name="rule">The rule, as the project holds it.</param>
/// <param name="compiled">What the rule's filter limits it to, and its compiled test.</param>
/// <param name="layer">As <see cref="Projects.AddRule.Layer"/>.</param>
internal sealed class ReplayStep(Rule rule, CompiledRule compiled, Projects.RuleLayer? layer = null)
{
    public Rule Rule => rule;

    public Projects.RuleLayer? Layer => layer;

    /// <summary>Its compiled filter; null when the filter only names forms, which every record it names matches.</summary>
    public RecordMatch? Match => compiled.Match;

    /// <summary>The only records it can apply to, in the order the filter names them; null when it names none.</summary>
    public IReadOnlyList<FormKey>? Forms => compiled.Forms;

    /// <summary>As <see cref="CompiledRule.PlaceOf"/>.</summary>
    public int PlaceOf(FormKey form) => compiled.PlaceOf(form);

    /// <summary>The record types it is limited to when it names no records; null when it names neither.</summary>
    public IReadOnlyList<string>? Types => compiled.Types;
}
