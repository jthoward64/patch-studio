// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>Which rules a plugin section holds, read from its name as <c>CSPluginSystem._parsePluginSectionNameRules</c> reads it.</summary>
/// <param name="Task">The task it serves, such as <see cref="CsNames.ItemSorterTags"/> or ECO's <c>EcoPatcher</c>.</param>
/// <param name="Priority">Where it runs.</param>
/// <param name="Order">Its <c>priority(N)</c>: of sections of one priority, a higher one runs first.</param>
/// <param name="Prefilter">Whether it decides which records the task takes at all.</param>
/// <param name="RecordType">The record signature it applies to.</param>
/// <param name="Mod">The base name of the mod whose records it alone applies to; empty for every record.</param>
internal readonly record struct CsSectionKey(string Task, CsPriority Priority, int Order, bool Prefilter, string RecordType, string Mod = "")
{
    // CSPluginSystem._parsePluginSectionNameLegacy reads beforeMain as main at this priority
    private const int BeforeMain = 10;

    /// <summary>The key of a rules section; null for any other section.</summary>
    /// <param name="name">The section's name.</param>
    /// <param name="task">The plugin's task, for sections that name none.</param>
    /// <param name="priority">The plugin's <c>defaultRulesPriority</c>, for sections that name none.</param>
    /// <param name="order">The plugin's <c>defaultRulesPriorityMod</c>, for sections that name none.</param>
    public static CsSectionKey? Of(string name, string task, CsPriority priority, int order)
    {
        if (name.StartsWith("Task.", StringComparison.OrdinalIgnoreCase) && name.IndexOf('.', 5, StringComparison.Ordinal) is > 5 and var dot)
        {
            (task, name) = (name[5..dot], name[(dot + 1)..]);
        }
        if (name.StartsWith("Mod.", StringComparison.OrdinalIgnoreCase) && name.IndexOf(".Rules.", StringComparison.OrdinalIgnoreCase) is > 4 and var at)
        {
            return Short(name[(at + 7)..], task, CsPriority.Mod, order) is { } key ? key with { Mod = CsNames.Base(name[4..at]) } : null;
        }
        return name.StartsWith("Rules.", StringComparison.OrdinalIgnoreCase) ? Short(name[6..], task, priority, order) : Long(name, task, order);
    }

    // TYPE[.prefilter][.beforeAll|beforeMain|main|afterMatch][.priority(N)]
    private static CsSectionKey? Short(string rest, string task, CsPriority priority, int order)
    {
        var chunks = rest.Split('.').ToList();
        var type = chunks[0].ToUpperInvariant();
        chunks.RemoveAt(0);
        var prefilter = chunks is ["prefilter", ..];
        if (prefilter)
        {
            chunks.RemoveAt(0);
        }
        if (chunks is [var named, ..] && Named(named) is { } given)
        {
            (priority, order) = named == "beforeMain" ? (given, BeforeMain) : (given, order);
            chunks.RemoveAt(0);
        }
        if (chunks is [var mod, ..] && mod.StartsWith("priority(", StringComparison.Ordinal) && mod.EndsWith(')', StringComparison.Ordinal)
            && int.TryParse(mod[9..^1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
        {
            order = number;
            chunks.RemoveAt(0);
        }
        return chunks.Count == 0 ? new CsSectionKey(task, priority, order, prefilter, type) : null;
    }

    /// <summary>The priority a word names, as a section or a plugin's <c>defaultRulesPriority</c> gives it; null for another word.</summary>
    public static CsPriority? Named(string word) => word switch
    {
        "beforeAll" => CsPriority.BeforeAll,
        "beforeMain" or "main" => CsPriority.Main,
        "afterMatch" => CsPriority.AfterMatch,
        _ => null,
    };

    // PluginRulesBeforeAll|BeforeMain|AfterMatch:[prefilter:]TYPE as _parsePluginSectionNameLegacy converts them; PluginRulesMain and
    // PluginModRules:<mod>:[prefilter:]TYPE as older versions read them
    private static CsSectionKey? Long(string name, string task, int order)
    {
        var parts = name.Split(':').ToList();
        var (priority, at) = parts[0] switch
        {
            "PluginRulesBeforeAll" => (CsPriority.BeforeAll, order),
            "PluginRulesBeforeMain" => (CsPriority.Main, BeforeMain),
            "PluginRulesMain" => (CsPriority.Main, order),
            "PluginRulesAfterMatch" => (CsPriority.AfterMatch, order),
            "PluginModRules" => (CsPriority.Mod, order),
            _ => ((CsPriority?)null, order),
        };
        if (priority is not { } found || parts.Count < 2)
        {
            return null;
        }
        parts.RemoveAt(0);
        var mod = "";
        if (found == CsPriority.Mod)
        {
            mod = CsNames.Base(parts[0]);
            parts.RemoveAt(0);
        }
        return CsNames.Typed(parts) is var (named, prefilter, type) ? new CsSectionKey(named ?? task, found, at, prefilter, type, mod) : null;
    }
}
