// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.SkyUIEntry;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>One rule: every match must hold, then its data is assigned to the entry, as <c>Rule.cpp</c> does.</summary>
/// <param name="File">The rule file, named after its plugin.</param>
/// <param name="Index">The rule's position in the file, from 1.</param>
/// <param name="Matches">By entry member; a later match of the same member replaced an earlier one.</param>
/// <param name="Data">By entry member; values are a string, a double or a bool.</param>
internal sealed record InjectorRule(string File, int Index, IReadOnlyDictionary<string, IMatch> Matches, IReadOnlyDictionary<string, object> Data)
{
    /// <summary>The entry members the preview models; a rule that tests another cannot be reproduced.</summary>
    /// <remarks>Entries have no <c>parts</c> or <c>mainPart</c>, so an <c>anyOf</c> stored under those names never holds.</remarks>
    public static readonly IReadOnlySet<string> Modelled = new HashSet<string>(StringComparer.Ordinal)
    {
        "formType", "formId", "keywords", "partMask", "weightClass", "weightClassDisplay", "weaponType", "subType", "subTypeDisplay", "materialDisplay",
        "parts", "mainPart",
    };

    public string Name => Strings.FormatRuleName(File, Index);

    /// <summary>The form types the rule can match; null when it does not test the form type.</summary>
    public IReadOnlySet<double>? FormTypes { get; init; }

    public bool Match(InventoryEntry entry) => Matches.All(m => m.Value.Match(entry, m.Key));

    /// <summary>Whether what the rule assigns can change a column or icon the preview shows, or a member another rule tests.</summary>
    public bool Affects => Data.Keys.Any(k => Modelled.Contains(k) || k.StartsWith("icon", StringComparison.Ordinal));

    /// <summary>Whether every test the preview models holds, so that only the others decide.</summary>
    public bool MightMatch(InventoryEntry entry) =>
        Matches.Where(m => Modelled.Contains(m.Key) && m.Value is not RuntimeIdMatch).All(m => m.Value.Match(entry, m.Key));

    /// <summary>What the rule tests that the preview does not model.</summary>
    public IEnumerable<string> Unmodelled =>
        Matches.Where(m => !Modelled.Contains(m.Key) || m.Value is RuntimeIdMatch).Select(m => m.Value is RuntimeIdMatch ? Strings.NumericFormId : m.Key);
}
