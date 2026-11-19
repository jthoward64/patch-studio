// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>A modlist whose records of some types are as a runtime layer reads them, for filters that look through a link at one.</summary>
/// <param name="modlist">The modlist asked for everything else.</param>
/// <param name="records">The records of the types read, by form.</param>
internal sealed class RuntimeLinks(IModlistContext modlist, IReadOnlyDictionary<string, Dictionary<FormKey, IRecordContext>> records) : ForwardedModlist(modlist)
{
    public override IRecordContext? Record(FormKey form, string recordType) =>
        records.TryGetValue(recordType, out var byForm) ? byForm.GetValueOrDefault(form) : Inner.Record(form, recordType);
}
