// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using PatchStudio.Lod.Helper;
using PatchStudio.Lod.Skyrim;
using PatchStudio.Tools;
using PatchStudio.VirtualFolder;

namespace PatchStudio.DynDolod;

/// <summary>Runs PatchStudio's helper, which has the code of EasyLODF4 and of lodlite.</summary>
internal static class LodHelper
{
    private static readonly string Program = Path.Combine(AppContext.BaseDirectory, "PatchStudio.Lod.Helper" + (OperatingSystem.IsWindows() ? ".exe" : ""));

    // DXVK, which stands in for Direct3D elsewhere: the one window system it is built for, and nothing written or said of its own
    private static readonly Dictionary<string, string?> Drawing = new(StringComparer.Ordinal) { ["DXVK_WSI_DRIVER"] = "XCB", ["DXVK_LOG_LEVEL"] = "none", ["DXVK_SHADER_CACHE"] = "0" };

    /// <param name="request">What it is asked for.</param>
    /// <param name="folder">An empty folder for the run.</param>
    /// <param name="world">Told each world as it begins, by editor ID.</param>
    /// <param name="said">Told each line it says of its own.</param>
    /// <param name="log">Given what it says as it goes; null for nowhere.</param>
    /// <param name="cancel">Stops it.</param>
    /// <exception cref="LodFailedException">It made nothing; what was at the output may be partly written over.</exception>
    public static LodReply Run(Fallout4LodRequest request, string folder, Action<string>? world = null, Action<string>? said = null, ToolLog? log = null, CancellationToken cancel = default)
    {
        var reply = Run("fallout4", request, Fallout4LodRequestJson.Default.Fallout4LodRequest, LodReplyJson.Default.LodReply, new Dictionary<string, string?>(), folder, world, said, log, cancel);
        return reply.Problem is null ? reply : throw new LodFailedException(LodFailure.Stopped, reply.Problem);
    }

    /// <inheritdoc cref="Run(Fallout4LodRequest, string, Action{string}?, Action{string}?, ToolLog?, CancellationToken)"/>
    public static SkyrimLodReply Run(SkyrimLodRequest request, string folder, Action<string>? world = null, Action<string>? said = null, ToolLog? log = null, CancellationToken cancel = default)
    {
        var reply = Run("skyrim", request, SkyrimLodRequestJson.Default.SkyrimLodRequest, SkyrimLodReplyJson.Default.SkyrimLodReply, Drawing, folder, world, said, log, cancel);
        return reply.Problem is null ? reply : throw new LodFailedException(reply.NoGraphics ? LodFailure.NoGraphics : LodFailure.Stopped, reply.Problem);
    }

    private static TReply Run<TRequest, TReply>(
        string game, TRequest request, JsonTypeInfo<TRequest> asks, JsonTypeInfo<TReply> answers, IReadOnlyDictionary<string, string?> environment,
        string folder, Action<string>? world, Action<string>? said, ToolLog? log, CancellationToken cancel)
    {
        var (asked, told) = (Path.Combine(folder, "request"), Path.Combine(folder, "reply"));
        using (var file = File.Create(asked))
        {
            JsonSerializer.Serialize(file, request, asks);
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
                new(Program, [game, asked, told], folder) { Environment = new Dictionary<string, string?>(environment) { [AppRuntime.Variable] = AppRuntime.Root } }, answer: Heard, log: log, cancel: cancel);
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
        return JsonSerializer.Deserialize(answer, answers)!;
    }
}
