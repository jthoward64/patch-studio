// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Globalization;
using System.Text;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Records.Previs;

namespace PatchStudio.Core.Tests.Records.Previs;

public sealed class PrevisScanModlistTests
{
    [Fact]
    public void AModlistsCellsAreScannedWithTheTimeAndMemoryReported()
    {
        var name = Environment.GetEnvironmentVariable("PATCHSTUDIO_PREVIS_MODLIST");
        var folder = Environment.GetEnvironmentVariable("PATCHSTUDIO_PREVIS");
        Assert.SkipWhen(string.IsNullOrEmpty(name) || string.IsNullOrEmpty(folder), "PATCHSTUDIO_PREVIS_MODLIST and PATCHSTUDIO_PREVIS name no modlist and report folder");
        var modlist = ModlistDiscovery.Find().Single(m => (m.Name ?? (m.Source as AmethystProfile)?.Profile) == name);

        var clock = Stopwatch.StartNew();
        var data = GameData.Load(modlist.Source.Open());
        var loaded = clock.Elapsed;
        clock.Restart();
        var faults = PrevisScan.Of(data);
        var scanned = clock.Elapsed;
        using var self = Process.GetCurrentProcess();
        self.Refresh();

        var report = new StringBuilder()
            .AppendLine(CultureInfo.InvariantCulture, $"modlist {name}, {data.LoadOrder.Active.Count()} plugins")
            .AppendLine(CultureInfo.InvariantCulture, $"load {loaded.TotalMilliseconds:F0} ms, scan {scanned.TotalMilliseconds:F0} ms, peak working set {self.PeakWorkingSet64 >> 20} MB")
            .AppendLine(CultureInfo.InvariantCulture, $"{faults.Count} faults in {faults.Select(f => f.Cell).Distinct().Count()} cells");
        foreach (var kind in faults.GroupBy(f => f.Kind).OrderByDescending(g => g.Count()))
        {
            report.AppendLine(CultureInfo.InvariantCulture, $"  {kind.Key}: {kind.Count()} in {kind.Select(f => f.Cell).Distinct().Count()} cells");
        }
        foreach (var plugin in faults.GroupBy(f => f.Blamed).OrderByDescending(g => g.Count()))
        {
            report.AppendLine(CultureInfo.InvariantCulture, $"  {plugin.Key}: {string.Join(", ", plugin.GroupBy(f => f.Kind).Select(g => $"{g.Key} {g.Count()}"))}");
        }
        foreach (var fault in faults)
        {
            report.AppendLine(CultureInfo.InvariantCulture, $"{fault.Kind}\t{fault.Blamed}\t{fault.Cell}\t{fault.Subject}\t{fault.Mesh}\t{fault.Count}");
        }
        Directory.CreateDirectory(folder!);
        File.WriteAllText(Path.Combine(folder!, "previs-scan.txt"), report.ToString());
    }
}
