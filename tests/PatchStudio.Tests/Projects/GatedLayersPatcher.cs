// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;

namespace PatchStudio.Tests.Projects;

/// <summary>A patcher whose one runtime layer has a rule line it cannot reproduce, and whose files are read only once the test lets them be.</summary>
internal sealed class GatedLayersPatcher : IPatcher, IPatcherSession, IRuntimeLayer, IDisposable
{
    public const string Problem = "a line the layer cannot reproduce";

    // a read never let through fails rather than holding the test for good
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    private readonly ManualResetEventSlim _gate = new();

    public PatcherManifest Manifest { get; } = new("gated", "Gated", new Version(1, 0), HostContract.Version);

    public RuntimeLayerInfo Info { get; } = new("Gated", new HashSet<Type>(), new RuntimeStage(ExtenderMessage.SkseDataLoaded, "Gated.dll"));

    public IReadOnlyList<ITrait> Traits => [];

    public bool HasRuntimeLayers => true;

    public IReadOnlyList<IRuntimeLayer> RuntimeLayers => _gate.Wait(Limit) ? [this] : throw new TimeoutException("the layer's files were never let be read");

    public IReadOnlyList<string> Problems => [Problem];

    public PatcherOpening Open(IModlistContext modlist, ILogger log) => PatcherOpening.Opened(this);

    public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => [];

    /// <summary>Lets the layer's files be read.</summary>
    public void Release() => _gate.Set();

    public void Dispose() => _gate.Dispose();
}
