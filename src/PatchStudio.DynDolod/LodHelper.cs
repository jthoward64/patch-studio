// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using PatchStudio.Lod.Helper;
using PatchStudio.Tools;
using PatchStudio.VirtualFolder;

namespace PatchStudio.DynDolod;

/// <summary>Runs PatchStudio's helper, which has the code of EasyLODF4.</summary>
internal static class LodHelper
{
    private static readonly string Program = Path.Combine(AppContext.BaseDirectory, "PatchStudio.Lod.Helper" + (OperatingSystem.IsWindows() ? ".exe" : ""));

    /// <param name="request">What it is asked for.</param>
    /// <param name="folder">An empty folder for the run.</param>
    /// <param name="world">Told each world as it begins, by editor ID.</param>
    /// <param name="said">Told each line it says of its own.</param>
    /// <param name="log">Given what it says as it goes; null for nowhere.</param>
    /// <param name="cancel">Stops it.</param>
    /// <exception cref="LodFailedException">It made nothing; what was at the output may be partly written over.</exception>
    public static LodReply Run(Fallout4LodRequest request, string folder, Action<string>? world = null, Action<string>? said = null, ToolLog? log = null, CancellationToken cancel = default)
    {
        var (asked, told) = (Path.Combine(folder, "request"), Path.Combine(folder, "reply"));
        using (var file = File.Create(asked))
        {
            JsonSerializer.Serialize(file, request, Fallout4LodRequestJson.Default.Fallout4LodRequest);
        }
        string? Heard(string line)
        {
            var parts = line.Split('\t', 2);
            switch (parts)
            {
                case ["world", var name]:
                    world?.Invoke(name);
                    break;
                case ["said", var text]:
                    said?.Invoke(text);
                    log?.Add(text);
                    break;
                default:
                    log?.Add(line);
                    break;
            }
            return null;
        }
        try
        {
            var (exit, printed) = ToolProcess.Run(
                new(Program, [asked, told], folder) { Environment = new Dictionary<string, string?> { [AppRuntime.Variable] = AppRuntime.Root } }, answer: Heard, log: log, cancel: cancel);
            if (exit != 0)
            {
                throw new LodFailedException(LodFailure.Crashed, printed);
            }
        }
        catch (ToolFailedException failed)
        {
            throw new LodFailedException(LodFailure.Stopped, failed);
        }
        using var answer = File.OpenRead(told);
        var reply = JsonSerializer.Deserialize(answer, LodReplyJson.Default.LodReply)!;
        return reply.Problem is null ? reply : throw new LodFailedException(LodFailure.Stopped, reply.Problem);
    }
}
