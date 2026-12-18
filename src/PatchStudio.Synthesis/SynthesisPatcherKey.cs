// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Synthesis;

/// <summary>Which patcher something is, as both a layer's run and Synthesis's own settings can tell: its source and project, written alike.</summary>
/// <param name="Source">A repository's address in upper case, without a trailing <c>.git</c>; or a folder's path.</param>
/// <param name="Project">The project file relative to the source, with forward slashes, in upper case.</param>
public sealed record SynthesisPatcherKey(string Source, string Project)
{
    /// <summary>The patcher of a repository.</summary>
    public static SynthesisPatcherKey OfRepository(string repository, string project)
    {
        var address = repository.Trim().TrimEnd('/');
        address = address.EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? address[..^4] : address;
        return new(address.ToUpperInvariant(), Normal(project));
    }

    /// <summary>The patcher of a folder on disk.</summary>
    public static SynthesisPatcherKey OfFolder(string folder, string project) => new(Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)), Normal(project));

    /// <summary>The patcher that made a layer's run; null for a run no Synthesis patcher made.</summary>
    public static SynthesisPatcherKey? Of(LayerRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        if (!SynthesisGenerator.Makes(run.Generator) || run.Settings.GetValueOrDefault("project") is not string project)
        {
            return null;
        }
        return run.Settings.GetValueOrDefault("repository") is string repository ? OfRepository(repository, project)
            : run.Settings.GetValueOrDefault("folder") is string folder ? OfFolder(folder, project)
            : null;
    }

    private static string Normal(string project) => project.Replace('\\', '/').TrimStart('.', '/').ToUpperInvariant();
}
