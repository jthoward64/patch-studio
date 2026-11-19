// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Projects;

/// <summary>The forms a filter is limited to, as <see cref="RuleScope.Forms"/> gives them, worked out once for each filter.</summary>
internal static class RuleForms
{
    private static readonly ConditionalWeakTable<RuleFilter, Limit> Limits = [];

    /// <returns>The only forms the filter can match, not to be changed; null when it names none it is limited to.</returns>
    public static IReadOnlySet<FormKey>? Of(RuleFilter filter) => Limits.GetValue(filter, f => new Limit(RuleScope.Forms(f))).Forms;

    private sealed record Limit(IReadOnlySet<FormKey>? Forms);
}
