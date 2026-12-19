// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Projects;

/// <summary>A layer of the open project.</summary>
/// <param name="Id">Stable for the layer's life.</param>
/// <param name="Name">What the user calls it.</param>
/// <param name="Target">The ID of the writer that writes it.</param>
/// <param name="Enabled">Whether it counts: shown, exported and seen by the layers above.</param>
/// <param name="Made">What made it; null for a layer made by hand.</param>
/// <param name="Tool">The program that made it, when <paramref name="Made"/> is a tool.</param>
/// <param name="Lod">A DynDOLOD layer's settings as its run takes them, the preset installed filled in under the layer's own; null for other layers and
/// when DynDOLOD is not found.</param>
public sealed record ProjectLayer(string Id, string Name, string Target, bool Enabled, GeneratorKind? Made = null, ToolKind? Tool = null, LodSettings? Lod = null);
