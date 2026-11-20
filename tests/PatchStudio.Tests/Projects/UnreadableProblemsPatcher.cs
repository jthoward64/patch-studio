// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;

namespace PatchStudio.Tests.Projects;

/// <summary>A patcher whose one runtime layer throws when asked what it could not reproduce.</summary>
internal sealed class UnreadableProblemsPatcher : IPatcher, IPatcherSession, IRuntimeLayer
{
    public const string Failure = "the layer's problems cannot be read";

    public PatcherManifest Manifest { get; } = new("unreadable", "Unreadable", new Version(1, 0), HostContract.Version);

    public RuntimeLayerInfo Info { get; } = new("Unreadable", new HashSet<Type>(), new RuntimeStage(ExtenderMessage.SkseDataLoaded, "Unreadable.dll"));

    public IReadOnlyList<ITrait> Traits => [];

    public bool HasRuntimeLayers => true;

    public IReadOnlyList<IRuntimeLayer> RuntimeLayers => [this];

    public IReadOnlyList<string> Problems => throw new InvalidOperationException(Failure);

    public PatcherOpening Open(IModlistContext modlist, ILogger log) => PatcherOpening.Opened(this);

    public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => [];
}
