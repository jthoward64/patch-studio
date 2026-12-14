// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>The host's own patcher, offering the Copy From Mesh Siblings Recipe beside the installed patchers' Recipes.</summary>
/// <param name="name">What it is called.</param>
/// <param name="recipe">The Recipe.</param>
internal sealed class MeshSiblingsPatcher(string name, IRecipe recipe) : IPatcher, IPatcherSession
{
    /// <summary>Its ID, which no installed patcher takes.</summary>
    public const string Id = "host";

    public PatcherManifest Manifest { get; } = new(Id, name, new Version(1, 0), HostContract.Version);

    public IReadOnlyList<IRecipe> Recipes { get; } = [recipe];

    public PatcherOpening Open(IModlistContext modlist, ILogger log) => PatcherOpening.Opened(this);
}
