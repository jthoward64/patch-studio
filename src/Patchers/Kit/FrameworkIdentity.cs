// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>A runtime framework as its patcher, writer and runtime layer name it.</summary>
/// <param name="Id">Its patcher's and writer's ID, which its <see cref="Contract.Edits.FrameworkAction"/>s and <see cref="Contract.Rules.FrameworkFilter"/>s carry.</param>
/// <param name="Name">What the user sees.</param>
public sealed record FrameworkIdentity(string Id, string Name)
{
    /// <summary>Its writer's identity.</summary>
    public WriterInfo Writer(string description) => new(Id, Name, description);

    /// <summary>Its runtime layer's identity.</summary>
    public RuntimeLayerInfo Layer(
        IReadOnlySet<Type> changes, RuntimeStage stage, string description, IReadOnlySet<string>? reads = null, IReadOnlySet<string>? readsChange = null,
        IReadOnlySet<string>? types = null) =>
        new(Name, changes, stage, description, reads, readsChange, types);
}
