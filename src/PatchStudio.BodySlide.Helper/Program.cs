// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using System.Text.Json;
using PatchStudio.BodySlide.Helper;

// <file with a BuildRequest> <file for how it goes>, or neither for requests a line each on the standard input until it ends, told about on the
// standard output; or "sliders" for one such request, answered with a line that is a SlidersReply; each outfit is told about with a line "start <index>" and then "built <index>" or "failed <index> <why>"; with the files, how each ended is also on the standard output, by its name
switch (args)
{
    case [var asked, var told]:
        using (var log = new StreamWriter(told) { AutoFlush = true })
        {
            Build(File.ReadAllText(asked), log, Console.Out);
        }
        return 0;
    case ["sliders"]:
        using (var requests = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8))
        using (var reply = new StreamWriter(Console.OpenStandardOutput()))
        {
            reply.WriteLine(JsonSerializer.Serialize(Native.Sliders(JsonSerializer.Deserialize(requests.ReadLine()!, BuildRequestJson.Default.BuildRequest)!), SlidersReplyJson.Default.SlidersReply));
        }
        return 0;
    case []:
        using (var requests = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8))
        using (var replies = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true })
        {
            while (requests.ReadLine() is { } line)
            {
                Build(line, replies, TextWriter.Null);
            }
        }
        return 0;
    default:
        return 2;
}

static void Build(string asked, TextWriter told, TextWriter said)
{
    var request = JsonSerializer.Deserialize(asked, BuildRequestJson.Default.BuildRequest)!;
    var writing = new Lock();
    void Tell(string line, string? words = null)
    {
        lock (writing)
        {
            told.WriteLine(line);
            if (words is not null)
            {
                said.WriteLine(words);
            }
        }
    }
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
        problem = problem?.ReplaceLineEndings(" ");
        Tell(problem is null ? $"built {outfit.Index}" : $"failed {outfit.Index} {problem}", problem is null ? $"Built {outfit.Item.Name}" : $"Failed {outfit.Item.Name}: {problem}");
    });
}
