// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

public static class Generators
{
    /// <summary>The generator that makes runs named so: a plugin import, another import, a Synthesis patcher, else a Recipe run type, installed or not.</summary>
    /// <param name="generator">The run's <see cref="Projects.LayerRun.Generator"/>.</param>
    /// <param name="patchers">The installed patchers.</param>
    /// <param name="synthesis">The Synthesis patchers' generator; one leaving each at the version it ran at when null.</param>
    public static IGenerator Of(string generator, PatcherSessions patchers, SynthesisGenerator? synthesis = null) =>
        generator == PluginImportGenerator.Id ? PluginImportGenerator.Instance
        : ImportGenerator.Makes(generator) ? ImportGenerator.Instance
        : SynthesisGenerator.Makes(generator) ? synthesis ?? SynthesisGenerator.Instance
        : new RecipeGenerator(patchers);
}
