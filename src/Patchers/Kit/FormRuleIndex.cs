// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>Rules in the order they apply, those limited to named forms found by form instead of tried on every record.</summary>
/// <remarks>A rule limited to forms never matches another record, nor leaves its match untold (<see cref="RuleScope.Forms"/>), so skipping it
/// changes nothing.</remarks>
public sealed class FormRuleIndex
{
    private readonly CompiledRule[] _rules;
    private readonly int[] _scanned;
    private readonly Dictionary<FormKey, int[]> _byForm;

    public FormRuleIndex(IReadOnlyList<CompiledRule> rules)
    {
        _rules = [.. rules];
        var limits = rules.Select(r => RuleScope.Forms(r.Rule.Filter)).ToArray();
        _scanned = [.. Enumerable.Range(0, limits.Length).Where(i => limits[i] is null)];
        _byForm = Enumerable.Range(0, limits.Length).Where(i => limits[i] is not null)
            .SelectMany(i => limits[i]!.Select(form => (Form: form, Position: i)))
            .GroupBy(e => e.Form)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Position).ToArray());
    }

    /// <summary>The rules that can match a record of the form, in the order they apply.</summary>
    public IEnumerable<CompiledRule> For(FormKey form)
    {
        if (!_byForm.TryGetValue(form, out var named))
        {
            foreach (var position in _scanned)
            {
                yield return _rules[position];
            }
            yield break;
        }
        // both lists ascend, so merging them keeps rule order
        var (s, n) = (0, 0);
        while (s < _scanned.Length || n < named.Length)
        {
            yield return _rules[n == named.Length || (s < _scanned.Length && _scanned[s] < named[n]) ? _scanned[s++] : named[n++]];
        }
    }
}
