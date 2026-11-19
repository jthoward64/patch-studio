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
            if (Untrusted.Run(() => Load(dir)).Then(r => r).TryGet(out var patcher, out var error))
            {
                loaded.Add(new LoadedPatcher(patcher, dir));
            }
            else
            {
                Log.For("Patchers").PatcherLoadFailed(dir);
                failed.Add(new PatcherLoadFailure(dir, error));
            }
        }
        return new PatcherLoadResult(loaded, failed);
    }

    private static Result<IPatcher> Load(string dir)
    {
        var name = Path.GetFileName(dir);
        var path = Path.Combine(dir, name + ".dll");
        if (!File.Exists(path))
        {
            return new PatcherAssemblyMissing(path);
        }

        var assembly = new PatcherLoadContext(path, name).LoadFromAssemblyPath(path);
        var types = assembly.GetExportedTypes().Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IPatcher).IsAssignableFrom(t)).ToList();
        if (types is not [var type])
        {
            return types.Count == 0 ? new NoPatcherExported(name) : new SeveralPatchersExported(name);
        }

        var patcher = (IPatcher)Activator.CreateInstance(type)!;
        return patcher.Manifest.ContractVersion == HostContract.Version
            ? Result.Ok(patcher)
            : new ContractMismatch(name, patcher.Manifest.ContractVersion, HostContract.Version);
    }
}
