// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Abstractions;
using System.Reflection;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Assets.DI;
using Mutagen.Bethesda.Environments.DI;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Allocators;
using Mutagen.Bethesda.Plugins.Order;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Synthesis;
using Mutagen.Bethesda.Synthesis.CLI;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;

namespace PatchStudio.Synthesis;

/// <summary>What a patcher made, with the records as it found them; the load order stays open until disposed.</summary>
/// <param name="patch">Its patch: the overrides and new records it wrote.</param>
/// <param name="before">Resolves a record of a getter type as the load order gave it to the patcher.</param>
/// <param name="state">The state the patcher was handed, which holds the load order open.</param>
public sealed class SynthesisOutput(IModGetter patch, Func<FormKey, Type, IMajorRecordGetter?> before, IDisposable state) : IDisposable
{
    public IModGetter Patch => patch;

    /// <summary>The state the patcher is handed.</summary>
    public object State => state;

    /// <summary>The record as the load order gave it to the patcher; null when it gave none.</summary>
    public IMajorRecordGetter? Before(FormKey form, Type getter) => before(form, getter);

    public void Dispose() => state.Dispose();
}

/// <summary>Runs a Synthesis patcher in process on a modlist, over a data folder of links to the modlist's files.</summary>
public static class SynthesisRun
{
    /// <param name="patcher">The patcher.</param>
    /// <param name="data">The modlist's data.</param>
    /// <param name="folder">An empty folder for the run's data folder and files; the caller removes it.</param>
    /// <param name="kept">The FormKey each record the last run created had, by editor ID, so a rerun gives them the same.</param>
    /// <param name="taken">The project's IDs already in use.</param>
    /// <param name="cancel">Handed to the patcher.</param>
    public static SynthesisOutput Run(
        PatcherAssembly patcher, GameData data, string folder, IReadOnlyDictionary<string, FormKey> kept, IReadOnlySet<uint> taken, CancellationToken cancel = default)
    {
        var dataFolder = Path.Combine(folder, "Data");
        Link(data, dataFolder);
        var run = typeof(SynthesisRun).GetMethod(nameof(Typed), BindingFlags.Static | BindingFlags.NonPublic)!.MakeGenericMethod(patcher.ModSetter, patcher.ModGetter);
        try
        {
            return (SynthesisOutput)run.Invoke(null, [patcher, data, folder, dataFolder, new StableAllocator(kept, taken), cancel])!;
        }
        catch (TargetInvocationException thrown) when (thrown.InnerException is { } inner)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(inner);
            throw;
        }
    }

    // the modlist's files, each its winning copy, as one folder of links; archives are among them
    private static void Link(GameData data, string dataFolder)
    {
        Directory.CreateDirectory(dataFolder);
        foreach (var path in data.FilesUnder(""))
        {
            if (data.LoosePath(path) is not { } real)
            {
                continue;
            }
            var link = Path.Combine(dataFolder, path.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(link)!);
            File.CreateSymbolicLink(link, real);
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000", Justification = "the output owns the state and disposes it")]
    private static SynthesisOutput Typed<TModSetter, TModGetter>(
        PatcherAssembly patcher, GameData data, string folder, string dataFolder, IFormKeyAllocator allocator, CancellationToken cancel)
        where TModSetter : class, IContextMod<TModSetter, TModGetter>, TModGetter
        where TModGetter : class, IContextGetterMod<TModSetter, TModGetter>
    {
        var release = data.Source.Release;
        List<LoadOrderListing> listings = [.. data.LoadOrder.Active.Select(p => new LoadOrderListing(p.ModKey, enabled: true))];
        var plugins = Path.Combine(folder, "plugins.txt");
        File.WriteAllLines(plugins, listings.Select(l => "*" + l.ModKey.FileName));
        var loadOrder = LoadOrder.Import<TModGetter>(dataFolder, listings, release);
        var before = loadOrder.ToImmutableLinkCache<TModSetter, TModGetter>();
        var patch = (TModSetter)ModFactory.Activator(ProjectRecords.Plugin, release);
        patch.SetAllocator(allocator);
        var cache = loadOrder.ToMutableLinkCache(patch);
        loadOrder.Add(new ModListing<TModGetter>(patch, enabled: true));
        var extra = Path.Combine(folder, "Extra");
        Directory.CreateDirectory(extra);
        var arguments = new RunSynthesisMutagenPatcher
        {
            DataFolderPath = dataFolder,
            GameRelease = release,
            LoadOrderFilePath = plugins,
            OutputPath = Path.Combine(folder, ProjectRecords.Plugin.FileName),
            ExtraDataFolder = extra,
        };
        var fileSystem = new FileSystem();
#pragma warning disable CS0618 // the obsolete state is the one patchers are handed; its replacement takes Synthesis's own DI
        var output = new SynthesisOutput(
            patch, (form, type) => before.TryResolve(form, type, out var found) ? found : null,
            new SynthesisState<TModSetter, TModGetter>(
                arguments, listings, loadOrder, cache, new DataDirectoryAssetProvider(fileSystem, new DataDirectoryInjection(dataFolder)), patch, extra, null, null, cancel, allocator));
#pragma warning restore CS0618
        try
        {
            patcher.RunPatch.Invoke(null, [output.State]);
        }
        catch (TargetInvocationException thrown) when (thrown.InnerException is { } inner)
        {
            output.Dispose();
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(inner);
            throw;
        }
        catch
        {
            output.Dispose();
            throw;
        }
        return output;
    }
}
