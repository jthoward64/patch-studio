// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;

namespace PatchStudio.Patchers.Health;

/// <summary>A check whose fix is a generated layer the host builds from the load order: quiet over an enabled one, else one warning per winning plugin.</summary>
/// <param name="Kind">The kind of layer that fixes it.</param>
/// <param name="Code">The findings' code.</param>
/// <param name="Layered">The text when the project has such a layer.</param>
/// <param name="Ok">The text when nothing is found.</param>
/// <param name="Found">The text when something is.</param>
internal sealed record WinnerFindings(GeneratorKind Kind, string Code, string Layered, string Ok, string Found)
{
    /// <param name="ask">What the check is run with.</param>
    /// <param name="read">What the modlist has to fix; read only when the project has no such layer.</param>
    /// <param name="winner">The plugin winning one.</param>
    /// <param name="subject">The record it is.</param>
    /// <param name="text">A winner's finding, given its records.</param>
    public HealthResult Run<T>(HealthAsk ask, Func<IReadOnlyList<T>> read, Func<T, ModKey> winner, Func<T, RecordSubject> subject, Func<ModKey, IReadOnlyList<T>, string> text)
    {
        ArgumentNullException.ThrowIfNull(ask);
        if (ask.Project?.Layers.Any(l => l.Enabled && l.Made == Kind) is true)
        {
            return HealthResult.Ok(Layered);
        }
        List<Finding> findings =
        [
            .. read().GroupBy(winner).Select(g => new Finding(
                HealthLevel.Warning, Code, new PatcherText(text(g.Key, [.. g])), [new PluginSubject(g.Key), .. g.Select(subject)], new AddGeneratedLayer(Kind))),
        ];
        return findings.Count == 0 ? HealthResult.Ok(Ok) : new HealthResult(Found, findings);
    }
}
