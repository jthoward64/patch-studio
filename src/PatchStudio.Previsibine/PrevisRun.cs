// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.InteropServices;
using PatchStudio.Tools;

namespace PatchStudio.Previsibine;

/// <summary>previsibine's precombine and previs generation.</summary>
public static unsafe class PrevisRun
{
    /// <summary>Builds what the cells ask for, as files of a plugin: combined meshes, tomes and its index.</summary>
    /// <param name="plugin">The file name of the plugin that ships them.</param>
    /// <param name="cells">Every cell to build, and for an exterior cluster all cells in it and the ring around it, its centre included.</param>
    /// <param name="open">Opens the game file of a data-relative path, resolved as the game does; null for none. Called on many threads at once.</param>
    /// <param name="output">Takes the files as they are finished. Those of earlier runs in it that would come out the same are not made again.</param>
    /// <param name="log">Given the path of each file as it is finished or kept; null for nowhere.</param>
    /// <param name="cancel">Stops it at the next file it finishes.</param>
    /// <exception cref="InvalidOperationException">previsibine failed.</exception>
    /// <remarks>Exceptions of <paramref name="open"/> and of writing are rethrown once the run has ended.</remarks>
    public static PrevisMade Run(string plugin, IReadOnlyList<PrevisCell> cells, Func<string, Stream?> open, PrevisOutput output, ToolLog? log = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(plugin);
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(output);
        using var arena = new NativeArena();
        var input = new NativeInput(arena);
        var native = arena.Array([.. cells.Select(input.Cell)]);
        var host = new FileHost(open, output, log, cancel);
        var self = GCHandle.Alloc(host);
        try
        {
            var assets = FileHost.Assets(self);
            var previous = new Native.PvbPrevious
            {
                State = arena.Array(output.State),
                StateLen = (nuint)output.State.Count,
                Notes = arena.Array(output.Notes),
                NotesLen = (nuint)output.Notes.Count,
                Output = FileHost.Before(self),
            };
            var patch = new Native.PvbPatch { Plugin = arena.Str(plugin), Cells = native, CellCount = (nuint)cells.Count, Files = FileHost.Sink(self), Previous = &previous };
            nint result = 0, error = 0;
            if (!Native.Run(&patch, 1, &assets, null, 0, &result, &error))
            {
                var message = Native.ErrorMessage(error).Text();
                Native.ErrorFree(error);
                host.ThrowIfFailed();
                throw new InvalidOperationException(message);
            }
            try
            {
                host.ThrowIfFailed();
                return NativeOutput.Copy(Native.ResultOutput(result, 0));
            }
            finally
            {
                Native.ResultFree(result);
            }
        }
        finally
        {
            self.Free();
        }
    }
}
