// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>What RobCo Patcher's installed item lines do to a record: keywords, name, fields and biped slots.</summary>
public sealed class RobCoRuntimeLayer : IRuntimeLayer
{
    private readonly RobCoConfig _config;

    internal RobCoRuntimeLayer(RobCoConfig config)
    {
        _config = config;
        Info = new("RobCo Patcher", RuleLayerChanges.Of(config.ChangesSlots), new RuntimeStage(ExtenderMessage.F4seGameDataReady, "RobCo_Patcher.dll"), "Changes RobCo Patcher makes from the item INI files installed");
    }

    public RuntimeLayerInfo Info { get; }

    public IReadOnlyList<string> Problems => _config.Problems;

    // each line applies at once, so a keyword one line adds counts for the lines after it
    public IEnumerable<RuntimeEdit> Expand(IRecordContext record)
    {
        if (RobCoFormat.Of(record.RecordType) is not { } type || !RobCoFormat.Evaluated(type))
        {
            return [];
        }
        var outcome = new RuleLineOutcome(record);
        foreach (var line in _config.Lines(type.Folder).Where(l => l.Matches(record.FormKey, outcome.Has)))
        {
            outcome.Apply(line.Source, line.Add, line.Remove, line.Name, line.Fields, line.SlotsAdd, line.SlotsRemove);
        }
        return [.. outcome.Edits()];
    }
}
