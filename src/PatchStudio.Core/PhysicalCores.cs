// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core;

/// <summary>How many physical cores the process may run on, so work that gains nothing from a core's second thread leaves it to the rest of the app.</summary>
internal static class PhysicalCores
{
    private static readonly Lazy<int> Counted = new(() => Math.Clamp(Read() ?? Environment.ProcessorCount, 1, Environment.ProcessorCount));

    public static int Count => Counted.Value;

    // each core's threads share one sibling list; where the platform lists none, half the threads when it says they are paired
    private static int? Read()
    {
        const string cpus = "/sys/devices/system/cpu";
        try
        {
            if (!Directory.Exists(cpus))
            {
                return null;
            }
            var cores = Directory.EnumerateDirectories(cpus, "cpu*")
                .Select(cpu => Path.Combine(cpu, "topology", "core_cpus_list"))
                .Where(File.Exists)
                .Select(list => File.ReadAllText(list).Trim())
                .Distinct(StringComparer.Ordinal)
                .Count();
            if (cores > 0)
            {
                return cores;
            }
            return File.Exists(Path.Combine(cpus, "smt", "active")) && File.ReadAllText(Path.Combine(cpus, "smt", "active")).Trim() == "1" ? Environment.ProcessorCount / 2 : null;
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
}
