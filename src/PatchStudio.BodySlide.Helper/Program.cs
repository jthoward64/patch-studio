// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using PatchStudio.BodySlide.Helper;

// <file with a BuildRequest> <file for how it goes>; the latter gets a line "start <index>" and then "built <index>" or "failed <index> <why>" for each outfit
if (args is not [var asked, var told])
{
    return 2;
}
var request = JsonSerializer.Deserialize(File.ReadAllBytes(asked), BuildRequestJson.Default.BuildRequest)!;
var log = new StreamWriter(told) { AutoFlush = true };
var writing = new Lock();
// each takes up to several hundred MB, and more at once are hardly faster
Parallel.ForEach(request.Outfits.Index(), new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 8) }, outfit =>
{
    Tell($"start {outfit.Index}");
    string? problem;
    try
    {
        problem = Native.Build(request, outfit.Item);
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
    {
        problem = e.Message;
    }
    Tell(problem is null ? $"built {outfit.Index}" : $"failed {outfit.Index} {problem.ReplaceLineEndings(" ")}");
});
log.Dispose();
return 0;

void Tell(string line)
{
    lock (writing)
    {
        log.WriteLine(line);
    }
}
