// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Tools;

namespace PatchStudio.Tests.Fakes;

/// <summary>A tool that asks something of the session it runs on, then makes a file.</summary>
internal sealed class MadeFileTool(Func<ProjectSession, object> ask) : ITool
{
    public List<object> Answers { get; } = [];

    public string Name => "Made File";

    public string Generator => "test:made-file";

    public string Version => "1";

    public IReadOnlyDictionary<string, object> Settings { get; } = new Dictionary<string, object>();

    public ModlistShown Shown => ModlistShown.None;

    public ToolReads Reads => ToolReads.RecordsAlone;

    public ToolRecords Run(ToolRun run)
    {
        Answers.Add(ask(run.Session));
        File.WriteAllText(Path.Combine(run.Output, "made.txt"), "made");
        return ToolRecords.None;
    }
}
