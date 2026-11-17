// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patchers;

public sealed record LoadedPatcher(IPatcher Patcher, string Directory);

public sealed record PatcherLoadFailure(string Directory, Exception Error);

public sealed record PatcherLoadResult(IReadOnlyList<LoadedPatcher> Loaded, IReadOnlyList<PatcherLoadFailure> Failed);

public static class PatcherLoader
{
    /// <summary>Loads every <c>&lt;root&gt;/&lt;Name&gt;/&lt;Name&gt;.dll</c>, each in its own load context.</summary>
    [SuppressMessage("Design", "CA1031", Justification = "Patcher code can throw anything; a failure is reported per patcher")]
    public static PatcherLoadResult LoadAll(string root)
    {
        var loaded = new List<LoadedPatcher>();
        var failed = new List<PatcherLoadFailure>();
        if (!Directory.Exists(root))
        {
            return new PatcherLoadResult(loaded, failed);
        }

        foreach (var dir in Directory.EnumerateDirectories(root).Order(StringComparer.Ordinal))
        {
            try
            {
                loaded.Add(new LoadedPatcher(Load(dir), dir));
            }
            catch (Exception e)
            {
                failed.Add(new PatcherLoadFailure(dir, e));
            }
        }
        return new PatcherLoadResult(loaded, failed);
    }

    private static IPatcher Load(string dir)
    {
        var name = Path.GetFileName(dir);
        var path = Path.Combine(dir, name + ".dll");
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Patcher assembly not found", path);
        }

        var assembly = new PatcherLoadContext(path, name).LoadFromAssemblyPath(path);
        var type = assembly.GetExportedTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IPatcher).IsAssignableFrom(t))
            .ToList() switch
        {
            [var single] => single,
            [] => throw new InvalidOperationException($"{name} exports no {nameof(IPatcher)}"),
            _ => throw new InvalidOperationException($"{name} exports more than one {nameof(IPatcher)}"),
        };

        var patcher = (IPatcher)Activator.CreateInstance(type)!;
        if (patcher.Manifest.ContractVersion != HostContract.Version)
        {
            throw new InvalidOperationException(
                $"{name} targets contract {patcher.Manifest.ContractVersion}, host provides {HostContract.Version}");
        }
        return patcher;
    }
}
