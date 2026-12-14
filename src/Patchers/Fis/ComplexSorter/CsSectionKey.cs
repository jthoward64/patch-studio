// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>Which rules a plugin section holds, read from its name as <c>CSPluginSystem._convertSectionName</c> reads it.</summary>
/// <param name="Task">The task it serves, such as <see cref="CsNames.ItemSorterTags"/> or ECO's <c>EcoPatcher</c>.</param>
/// <param name="Priority">Where it runs.</param>
/// <param name="Prefilter">Whether it decides which records the task takes at all.</param>
/// <param name="RecordType">The record signature it applies to.</param>
/// <param name="Mod">For <see cref="CsPriority.Mod"/>, the base name of the mod whose records it sorts; empty otherwise.</param>
internal readonly record struct CsSectionKey(string Task, CsPriority Priority, bool Prefilter, string RecordType, string Mod = "")
{
    /// <summary>The key of a rules section; null for any other section.</summary>
    /// <param name="name">The section's name.</param>
    /// <param name="task">The plugin's task, for sections that name none.</param>
    /// <param name="defaultPriority">The plugin's priority for sections that name none.</param>
    public static CsSectionKey? Of(string name, string task, CsPriority defaultPriority)
    {
        if (name.StartsWith("Mod.", StringComparison.OrdinalIgnoreCase) && name.IndexOf(".Rules.", StringComparison.OrdinalIgnoreCase) is > 4 and var at)
        {
            return Short(name[(at + 7)..], task, CsPriority.Mod) with { Mod = CsNames.Base(name[4..at]) };
        }
        if (name.StartsWith("Rules.", StringComparison.OrdinalIgnoreCase))
        {
            return Short(name[6..], task, defaultPriority);
        }
        return Long(name, task);
    }

    // TYPE[.prefilter][.beforeAll|beforeMain|main|afterMatch]
    private static CsSectionKey Short(string rest, string task, CsPriority priority)
    {
        var chunks = rest.Split('.');
        var prefilter = chunks.Length > 1 && chunks[1] == "prefilter";
        var tail = chunks.Skip(prefilter ? 2 : 1).ToList();
        if (priority != CsPriority.Mod && tail is [var named])
        {
            priority = named switch
            {
                "beforeAll" => CsPriority.BeforeAll,
                "beforeMain" => CsPriority.BeforeMain,
                "afterMatch" => CsPriority.AfterMatch,
                _ => CsPriority.Main,
            };
        }
        return new CsSectionKey(task, priority, prefilter, chunks[0].ToUpperInvariant());
    }

    // PluginRulesMain:[Task=X:][prefilter:]TYPE and PluginModRules:<mod>:[Task=X:][prefilter:]TYPE
    private static CsSectionKey? Long(string name, string task)
    {
        var parts = name.Split(':').ToList();
        var priority = parts[0] switch
        {
            "PluginRulesBeforeAll" => CsPriority.BeforeAll,
            "PluginRulesBeforeMain" => CsPriority.BeforeMain,
            "PluginRulesMain" => CsPriority.Main,
            "PluginRulesAfterMatch" => CsPriority.AfterMatch,
            "PluginModRules" => CsPriority.Mod,
            _ => (CsPriority?)null,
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
        return CsNames.Typed(parts) is var (named, prefilter, type) ? new CsSectionKey(named ?? task, found, prefilter, type, mod) : null;
    }
}
