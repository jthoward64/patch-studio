// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Tools;

namespace PatchStudio.Core.Tests.Tools;

/// <summary>A tool that is a shell script, run in its data folder, with its output, state and own folders in <c>$OUT</c>, <c>$STATE</c> and <c>$OWN</c>.</summary>
/// <param name="script">The script.</param>
/// <param name="shown">What it is shown.</param>
/// <param name="records">Reads what records it made.</param>
/// <param name="reads">What it depends on; the records when null.</param>
internal sealed class ShellTool(string script, ModlistShown shown = ModlistShown.Below, Func<ToolRun, ToolRecords>? records = null, ToolReads? reads = null) : ProgramTool
{
    public override string Name => "Shell";

    public override string Generator => ToolGenerator.Of("shell");

    public override string Version => "1";

    public override IReadOnlyDictionary<string, object> Settings { get; } = new Dictionary<string, object> { ["script"] = script };

    public override ModlistShown Shown => shown;

    public override ToolReads Reads => reads ?? ToolReads.RecordsAlone;

    protected override ToolCommand Command(ToolRun run) => new("/bin/sh", ["-c", script], run.Data ?? run.Folder)
    {
        Environment = new Dictionary<string, string?> { ["OUT"] = run.Output, ["STATE"] = run.State, ["OWN"] = run.Folder },
    };

    protected override ToolRecords Records(ToolRun run) => records?.Invoke(run) ?? base.Records(run);
}
