// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Core;

/// <summary>How many physical cores the process may run on, so work that gains nothing from a core's second thread leaves it to the rest of the app.</summary>
internal static class PhysicalCores
{
    private const string Cpus = "/sys/devices/system/cpu";

    private static readonly Lazy<int> Counted = new(() => Math.Clamp(Read() ?? Environment.ProcessorCount, 1, Environment.ProcessorCount));

    public static int Count => Counted.Value;

    /// <summary>The cores among the processors allowed, each core's threads sharing one sibling list; null when a processor's list is unknown.</summary>
    /// <param name="allowed">The processors the process may run on.</param>
    /// <param name="siblings">A processor's sibling list, as the kernel writes it; null when it is not known.</param>
    public static int? Of(IEnumerable<int> allowed, Func<int, string?> siblings)
    {
        var lists = new HashSet<string>(StringComparer.Ordinal);
        foreach (var cpu in allowed)
        {
            if (siblings(cpu) is not { } list)
            {
                return null;
            }
            lists.Add(list.Trim());
        }
        return lists.Count > 0 ? lists.Count : null;
    }

    /// <summary>The processors a kernel CPU list names, such as <c>0-3,8,10-11</c>; null when it does not read.</summary>
    public static IReadOnlySet<int>? List(string text)
    {
        var cpus = new HashSet<int>();
        foreach (var part in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var range = part.Split('-');
            if (!int.TryParse(range[0], NumberStyles.None, CultureInfo.InvariantCulture, out var first)
                || !int.TryParse(range[^1], NumberStyles.None, CultureInfo.InvariantCulture, out var last) || range.Length > 2 || last < first)
            {
                return null;
            }
            cpus.UnionWith(Enumerable.Range(first, last - first + 1));
        }
        return cpus;
    }

    /// <summary>The processors the process may run on, as its affinity and cpuset leave them; null where the platform does not say.</summary>
    public static IReadOnlySet<int>? Allowed()
    {
        const string status = "/proc/self/status";
        if (!File.Exists(status))
        {
            return null;
        }
        var line = File.ReadLines(status).FirstOrDefault(l => l.StartsWith("Cpus_allowed_list:", StringComparison.Ordinal));
        return line is null ? null : List(line["Cpus_allowed_list:".Length..]);
    }

    // where the platform lists no siblings, half the threads when it says they are paired
    private static int? Read()
    {
        try
        {
            if (!Directory.Exists(Cpus))
            {
                return null;
            }
            if (Allowed() is { Count: > 0 } allowed && Of(allowed, Siblings) is { } cores)
            {
                return cores;
            }
            var smt = Path.Combine(Cpus, "smt", "active");
            return File.Exists(smt) && File.ReadAllText(smt).Trim() == "1" ? Environment.ProcessorCount / 2 : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? Siblings(int cpu) =>
        Path.Combine(Cpus, $"cpu{cpu.ToString(CultureInfo.InvariantCulture)}", "topology", "core_cpus_list") is var path && File.Exists(path) ? File.ReadAllText(path) : null;
}
