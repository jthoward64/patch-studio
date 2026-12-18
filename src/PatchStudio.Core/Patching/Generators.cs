// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Patching;

public static class Generators
{
    /// <summary>The generator that makes runs named so: a plugin import, an NPC Appearance build, another import, a Synthesis patcher, another tool, else a Recipe run type, installed or not.</summary>
    /// <param name="generator">The run's <see cref="Projects.LayerRun.Generator"/>.</param>
    /// <param name="patchers">The installed patchers.</param>
    /// <param name="current">The version a run's tool would run at now; each stays at the version it ran at when null.</param>
    public static IGenerator Of(string generator, PatcherSessions patchers, Func<Projects.LayerRun, string?>? current = null) =>
        generator == PluginImportGenerator.Id ? PluginImportGenerator.Instance
        : generator == NpcAppearance.NpcAppearanceGenerator.Id ? NpcAppearance.NpcAppearanceGenerator.Instance
        : ImportGenerator.Makes(generator) ? ImportGenerator.Instance
        : SynthesisGenerator.Makes(generator) ? new ToolGenerator(GeneratorKind.Synthesis, current)
        : ToolGenerator.Makes(generator) ? new ToolGenerator(GeneratorKind.Tool, current)
        : new RecipeGenerator(patchers);
}
