// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.Core.Tests.Tools;

/// <summary>A tool that is a shell script, run in its data folder, with its output, state and own folders in <c>$OUT</c>, <c>$STATE</c> and <c>$OWN</c>.</summary>
/// <param name="script">The script.</param>
/// <param name="seesModlist">Whether it is shown the modlist.</param>
/// <param name="records">Reads what records it made.</param>
internal sealed class ShellTool(string script, bool seesModlist = true, Func<ToolRun, ToolRecords>? records = null) : ProgramTool
{
    public override string Name => "Shell";

    public override string Generator => "test:shell";

    public override string Version => "1";

    public override IReadOnlyDictionary<string, object> Settings { get; } = new Dictionary<string, object> { ["script"] = script };

    public override bool SeesModlist => seesModlist;

    protected override ToolCommand Command(ToolRun run) => new("/bin/sh", ["-c", script], run.Data ?? run.Folder)
    {
        Environment = new Dictionary<string, string?> { ["OUT"] = run.Output, ["STATE"] = run.State, ["OWN"] = run.Folder },
    };

    protected override ToolRecords Records(ToolRun run) => records?.Invoke(run) ?? base.Records(run);
}
