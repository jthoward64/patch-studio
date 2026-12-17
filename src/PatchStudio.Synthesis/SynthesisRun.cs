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
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Synthesis;

/// <summary>What a patcher made, with the records as it found them; the load order stays open, and the data folder mounted, until disposed.</summary>
/// <param name="patch">Its patch: the plugin it started from, with the overrides and new records it wrote.</param>
/// <param name="before">Resolves a record of a getter type as the load order gave it to the patcher.</param>
/// <param name="state">The state the patcher was handed, which holds the load order open.</param>
/// <param name="modlist">The data folder it was handed.</param>
/// <param name="below">The plugin it started from, as it was then, by FormKey.</param>
/// <param name="defined">The keywords that plugin defines that no plugin does, by FormKey, with their editor IDs.</param>
public sealed class SynthesisOutput(
    IModGetter patch, Func<FormKey, Type, IMajorRecordGetter?> before, IDisposable state, ModlistFolder modlist,
    IReadOnlyDictionary<FormKey, IMajorRecordGetter> below, IReadOnlyDictionary<FormKey, string> defined) : IDisposable
{
    public IModGetter Patch => patch;

    /// <summary>The state the patcher is handed.</summary>
    public object State => state;

    /// <summary>The keywords the plugin it started from defines that no plugin does, by FormKey, with their editor IDs.</summary>
    public IReadOnlyDictionary<FormKey, string> Defined => defined;

    /// <summary>The files besides records it wrote into the data folder, by their path there.</summary>
    public LayerFiles Written { get; private set; } = LayerFiles.None;

    /// <summary>The modlist's files it deleted from the data folder or moved away, by their path there; the modlist keeps them.</summary>
    public IReadOnlyList<string> Deleted { get; private set; } = [];

    /// <summary>The record as the plugin it started from or else the load order gave it to the patcher; null when neither did.</summary>
    public IMajorRecordGetter? Before(FormKey form, Type getter) => below.TryGetValue(form, out var held) ? held : before(form, getter);

    internal void TakeChanges(string own, LayerFolder files, CancellationToken cancel)
    {
        var changes = modlist.Changes();
        Written = LayerFiles.Take(changes.Written, own, files, cancel);
        Deleted = changes.Deleted;
    }

    public void Dispose()
    {
        state.Dispose();
        modlist.Dispose();
    }
}

/// <summary>Runs a Synthesis patcher in process on a modlist, over the modlist's files mounted as its data folder.</summary>
public static class SynthesisRun
{
    // beside the layer's files, so taking what was written only renames it
    private const string Copies = "written";

    /// <param name="patcher">The patcher.</param>
    /// <param name="data">The modlist's data.</param>
    /// <param name="folder">An empty folder for the run's own files; the caller removes it once the output is disposed.</param>
    /// <param name="files">The layer's folder, empty, which takes the files it writes into its data folder.</param>
    /// <param name="allocator">Gives the records it creates FormKeys of the project's, those the last run created the same again.</param>
    /// <param name="below">The plugin the patcher starts from, which it then holds; an empty one when null.</param>
    /// <param name="changed">Told the modlist's own files whose size or time changed while it ran, by their path on disk, whether it ran to the end
    /// or not.</param>
    /// <param name="cancel">Handed to the patcher.</param>
    /// <exception cref="VirtualFolder.MountException">The data folder cannot be mounted, or what serves it stopped.</exception>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000", Justification = "the output owns the modlist's folder, or it is disposed when there is none")]
    public static SynthesisOutput Run(
        PatcherAssembly patcher, GameData data, string folder, LayerFolder files, StableAllocator allocator, PluginBelow? below = null, Action<IReadOnlyList<string>>? changed = null,
        CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(patcher);
        ArgumentNullException.ThrowIfNull(files);
        var run = typeof(SynthesisRun).GetMethod(nameof(Typed), BindingFlags.Static | BindingFlags.NonPublic)!.MakeGenericMethod(patcher.ModSetter, patcher.ModGetter);
        var modlist = ModlistFolder.Mount(data, folder, files.Beside(Copies));
        try
        {
            var stamps = new FileStamps(modlist.Real);
            try
            {
                return (SynthesisOutput)run.Invoke(null, [patcher, data, folder, files, modlist, allocator, below, cancel])!;
            }
            finally
            {
                changed?.Invoke(stamps.Changed());
            }
        }
        catch (TargetInvocationException thrown) when (thrown.InnerException is { } inner)
        {
            modlist.Dispose();
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(inner);
            throw;
        }
        catch
        {
            modlist.Dispose();
            throw;
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000", Justification = "the output owns the state and disposes it")]
    private static SynthesisOutput Typed<TModSetter, TModGetter>(
        PatcherAssembly patcher, GameData data, string folder, LayerFolder files, ModlistFolder modlist, IFormKeyAllocator allocator, PluginBelow? below, CancellationToken cancel)
        where TModSetter : class, IContextMod<TModSetter, TModGetter>, TModGetter
        where TModGetter : class, IContextGetterMod<TModSetter, TModGetter>
    {
        var release = data.Source.Release;
        var dataFolder = modlist.Folder;
        List<LoadOrderListing> listings = [.. data.LoadOrder.Active.Select(p => new LoadOrderListing(p.ModKey, enabled: true))];
        var plugins = Path.Combine(folder, "plugins.txt");
        File.WriteAllLines(plugins, listings.Select(l => "*" + l.ModKey.FileName));
        var loadOrder = LoadOrder.Import<TModGetter>(dataFolder, listings, release);
        var before = loadOrder.ToImmutableLinkCache<TModSetter, TModGetter>();
        var patch = (TModSetter)(below?.Plugin ?? ModFactory.Activator(ProjectRecords.Plugin, release));
        var held = patch.EnumerateMajorRecords().ToDictionary(r => r.FormKey, r => (IMajorRecordGetter)r.DeepCopy());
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
                arguments, listings, loadOrder, cache, new DataDirectoryAssetProvider(fileSystem, new DataDirectoryInjection(dataFolder)), patch, extra, null, null, cancel, allocator),
            modlist, held, below?.Defined ?? new Dictionary<FormKey, string>());
#pragma warning restore CS0618
        try
        {
            patcher.RunPatch.Invoke(null, [output.State]);
            output.TakeChanges(files.Beside(Copies), files, cancel);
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
