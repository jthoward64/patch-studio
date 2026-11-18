// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>An installed rule with its filter compiled against the modlist, for a layer to try on every record.</summary>
/// <param name="Rule">The rule.</param>
/// <param name="Matches">Its filter, compiled.</param>
public sealed record CompiledRule(Rule Rule, RecordMatch Matches)
{
    public static CompiledRule Of(Rule rule, IModlistContext modlist) => new(rule, rule.Filter.Compile(modlist));
}
