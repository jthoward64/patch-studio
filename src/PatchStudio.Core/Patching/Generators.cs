// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Patching;

public static class Generators
{
    /// <summary>The generator that makes runs named so: a plugin import, an NPC Appearance build, a Merged Lists build, another import, a Synthesis patcher, another tool, else a Recipe run type, installed or not.</summary>
    /// <param name="generator">The run's <see cref="Projects.LayerRun.Generator"/>.</param>
    /// <param name="patchers">The installed patchers.</param>
    /// <param name="tools">What the host knows of a run's program; each run stays at the version it ran at, with nothing superseded, when null.</param>
    public static IGenerator Of(string generator, PatcherSessions patchers, Func<Projects.LayerRun, ILayerTool?>? tools = null) =>
        generator == PluginImportGenerator.Id ? PluginImportGenerator.Instance
        : generator == NpcAppearance.NpcAppearanceGenerator.Id ? NpcAppearance.NpcAppearanceGenerator.Instance
        : generator == Records.Merges.MergedListsGenerator.Id ? Records.Merges.MergedListsGenerator.Instance
        : ImportGenerator.Makes(generator) ? ImportGenerator.Instance
        : SynthesisGenerator.Makes(generator) ? new ToolGenerator(GeneratorKind.Synthesis, tools)
        : ToolGenerator.Makes(generator) ? new ToolGenerator(GeneratorKind.Tool, tools)
        : new RecipeGenerator(patchers);
}
