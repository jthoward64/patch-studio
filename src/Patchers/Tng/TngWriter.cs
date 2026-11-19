// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Tng;

/// <summary>Writes armors' TNG statuses as <c>[Armor]</c> lines of an ini in TNG's folder.</summary>
/// <param name="plugin">TNG's plugin.</param>
/// <remarks>A line gives the status only to an armor TNG has not settled, without slot 52, and for a revealing status with the body slot
/// (Inis.cpp:477-489, Core.cpp:1036-1069); its addons' slots and its race are not asked here.</remarks>
internal sealed class TngWriter(ModKey plugin) : IWriter
{
    private readonly IReadOnlyList<FormKey> _settled = TngFramework.Settled(plugin);

    public WriterInfo Info { get; } = TngFramework.Identity.Writer(Strings.WriterDescription);

    public bool CanExpress(Edit edit, IRecordContext target) =>
        target.RecordType == "Armor" && edit.Change is AddKeyword add && TngStatus.Of(plugin, add.Keyword) is { } status
        && !_settled.Any(target.Keywords.Contains) && target.BipedSlots?.Contains(52) != true
        && (!status.NeedsBody || target.BipedSlots?.Contains(32) == true);

    public WriteResult Write(WriteRequest request)
    {
        var lines = request.Edits
            .Select(e => (Status: TngStatus.Of(plugin, ((AddKeyword)e.Change).Keyword)!, Armor: TngLoc.Of(e.Target).ToString()))
            .Distinct()
            .OrderBy(l => TngStatus.All.Index().First(s => s.Item == l.Status).Index).ThenBy(l => l.Armor, StringComparer.Ordinal)
            .Select(l => $"{l.Status.RecordKey} = {l.Armor}");
        var path = $"{TngFramework.Folder}/{request.Name}_{TngFramework.IniEnding}";
        var full = Path.Combine(request.OutputDirectory, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllLines(full, [$"; {WrittenConfigs.Header}", "[Armor]", .. lines]);
        return new WriteResult([path], []);
    }
}
