// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Logging;

namespace PatchStudio.Core.Patchers;

public static class PatcherLoader
{
    /// <summary>Loads every <c>&lt;root&gt;/&lt;Name&gt;/&lt;Name&gt;.dll</c>, each in its own load context.</summary>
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
            if (Untrusted.Try(() => Load(dir), out var error) is { } patcher)
            {
                loaded.Add(new LoadedPatcher(patcher, dir));
            }
            else
            {
                Log.For("Patchers").PatcherLoadFailed(dir, error!);
                failed.Add(new PatcherLoadFailure(dir, error!));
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
