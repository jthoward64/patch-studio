// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;

namespace PatchStudio.Tests.Patchers;

/// <summary>A patcher whose one described runtime layer is read only once the test lets it be, or whose reading throws.</summary>
internal sealed class SlowLayersPatcher(string id, bool throws) : IPatcher, IPatcherSession, IRuntimeLayer, IDisposable
{
    public const string Description = "Rules from the slow files";

    public const string Failure = "the slow files are unreadable";

    // a read never let through fails rather than holding the test for good
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    private readonly ManualResetEventSlim _gate = new();

    public PatcherManifest Manifest { get; } = new(id, id, new Version(1, 0), HostContract.Version);

    public RuntimeLayerInfo Info { get; } = new("Slow", new HashSet<Type>(), new RuntimeStage(ExtenderMessage.SkseDataLoaded, "Slow.dll"), Description);

    public IReadOnlyList<ITrait> Traits => [];

    public IReadOnlyList<IRuntimeLayer> RuntimeLayers =>
        throws ? throw new InvalidOperationException(Failure) : _gate.Wait(Limit) ? [this] : throw new TimeoutException("the layer was never let be read");

    public IReadOnlyList<UnreadLines> Problems => [];

    public PatcherOpening Open(IModlistContext modlist, ILogger log) => PatcherOpening.Opened(this);

    public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => [];

    /// <summary>Lets the layer be read.</summary>
    public void Release() => _gate.Set();

    public void Dispose() => _gate.Dispose();
}
