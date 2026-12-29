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
    /// <param name="find">Where the game file of a data-relative path is, resolved as the game does; null for none. Called on many threads at once.</param>
    /// <param name="output">The folder the files are written into as they are finished; of no use when the run fails.</param>
    /// <param name="log">Given the path of each file as it is finished; null for nowhere.</param>
    /// <param name="cancel">Stops it at the next file it finishes.</param>
    /// <returns>What each built cell's record gets, in the order given.</returns>
    /// <exception cref="InvalidOperationException">previsibine failed.</exception>
    /// <remarks>Exceptions of <paramref name="find"/> and of writing are rethrown once the run has ended.</remarks>
    public static IReadOnlyList<PrevisCellRecords> Run(string plugin, IReadOnlyList<PrevisCell> cells, Func<string, string?> find, string output, ToolLog? log = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(plugin);
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(find);
        ArgumentNullException.ThrowIfNull(output);
        using var arena = new NativeArena();
        var native = arena.Array([.. cells.Select(c => NativeInput.Cell(arena, c))]);
        var host = new FileHost(find, output, log, cancel);
        var self = GCHandle.Alloc(host);
        try
        {
            var assets = FileHost.Assets(self);
            var sink = FileHost.Sink(self);
            nint result = 0, error = 0;
            if (!Native.Run(arena.Str(plugin), native, (nuint)cells.Count, &assets, &sink, null, 0, null, &result, &error))
            {
                var message = Native.ErrorMessage(error).Text();
                Native.ErrorFree(error);
                host.ThrowIfFailed();
                throw new InvalidOperationException(message);
            }
            try
            {
                host.ThrowIfFailed();
                return NativeOutput.Copy(Native.ResultOutput(result));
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
