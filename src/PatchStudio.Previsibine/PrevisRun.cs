// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.InteropServices;

namespace PatchStudio.Previsibine;

/// <summary>previsibine's precombine and previs generation.</summary>
public static unsafe class PrevisRun
{
    /// <summary>Builds what the cells ask for, as files of a plugin: combined meshes, tomes and its index.</summary>
    /// <param name="plugin">The file name of the plugin that ships them.</param>
    /// <param name="cells">Every cell to build, and for an exterior cluster all cells in and around it, its centre included.</param>
    /// <param name="read">A game file by data-relative path, resolved as the game does; null for none. Called on many threads at once.</param>
    /// <exception cref="ArgumentException">Two cells share a form id without its plugin.</exception>
    /// <exception cref="InvalidOperationException">previsibine failed.</exception>
    /// <remarks>Its exceptions are rethrown after the run, whose output is then dropped.</remarks>
    public static PrevisOutput Run(string plugin, IReadOnlyList<PrevisCell> cells, Func<string, byte[]?> read)
    {
        ArgumentNullException.ThrowIfNull(plugin);
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(read);
        if (cells.GroupBy(c => c.FormId).FirstOrDefault(g => g.Count() > 1) is { } twice)
        {
            throw new ArgumentException($"cells of {string.Join(" and ", twice.Select(c => c.Plugin))} share the id {twice.Key:X6}, which previsibine cannot tell apart", nameof(cells));
        }
        using var arena = new NativeArena();
        var native = arena.Array([.. cells.Select(c => NativeInput.Cell(arena, c))]);
        var host = new FileHost(read);
        var self = GCHandle.Alloc(host);
        try
        {
            var assets = FileHost.Assets(self);
            nint result = 0, error = 0;
            if (!Native.Run(arena.Str(plugin), native, (nuint)cells.Count, &assets, &result, &error))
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
