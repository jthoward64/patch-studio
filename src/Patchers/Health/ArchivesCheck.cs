// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;

namespace PatchStudio.Patchers.Health;

/// <summary>Archives in the data folder the game does not load, and in Fallout 4 more of a kind than it loads or some of a version it does not read.</summary>
internal sealed class ArchivesCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("archives", Strings.CheckArchivesName, Strings.CheckArchivesDescription, Kinds: new Dictionary<string, string>
    {
        ["NoPlugin"] = Strings.KindArchiveNotLoaded,
        ["TooManyGeneral"] = Strings.KindTooManyGeneral,
        ["TooManyTextures"] = Strings.KindTooManyTextures,
        ["BackportMissing"] = Strings.KindBackportMissing,
        ["BackportUnneeded"] = Strings.KindBackportUnneeded,
    });

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var archives = ask.Modlist.Archives;
        List<Finding> findings = [.. archives.Unloaded.Select(a => new Finding(HealthLevel.Warning, "NoPlugin", new PatcherText(Strings.FormatArchiveNotLoaded(a)), [new FileSubject(a)]))];
        string? slots = null;
        if (ask.Modlist.Release.ToCategory() == GameCategory.Fallout4)
        {
            List<LoadedArchive> general = [.. archives.Loaded.Where(a => !a.Textures)], textures = [.. archives.Loaded.Where(a => a.Textures)];
            var installed = ask.Modlist.FilesUnder("F4SE/Plugins", nested: false).Select(Path.GetFileName).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
            findings.AddRange(ArchiveVersions.Of(archives.Loaded, ask.Modlist.GameVersion, installed));
            var raiser = ArchiveSlots.Raisers.FirstOrDefault(installed.Contains);
            if (raiser is not null)
            {
                slots = Strings.FormatArchivesLifted(general.Count, textures.Count, raiser);
            }
            else
            {
                var version = ask.Modlist.GameVersion;
                var (generalCap, texturesCap) = ArchiveSlots.For(version);
                findings.AddRange(Over(general, generalCap, "TooManyGeneral", Strings.FormatArchivesTooManyGeneral));
                findings.AddRange(Over(textures, texturesCap, "TooManyTextures", Strings.FormatArchivesTooManyTextures));
                slots = Strings.FormatArchivesSlots(general.Count, generalCap, textures.Count, texturesCap);
                slots = version is null ? Strings.FormatSentences(slots, Strings.ArchivesVersionUnknown) : slots;
            }
        }
        var main = archives.Unloaded.Count == 0 ? Strings.FormatCheckArchivesOk(archives.Loaded.Count) : Strings.FormatCheckArchivesFound(archives.Loaded.Count);
        return new HealthResult(slots is null ? main : Strings.FormatSentences(main, slots), findings);
    }

    private static IEnumerable<Finding> Over(List<LoadedArchive> archives, int cap, string code, Func<object?, object?, string> text) =>
        archives.Count <= cap ? [] : [new Finding(HealthLevel.Problem, code, new PatcherText(text(archives.Count, cap)), [.. archives.Skip(cap).Select(a => new FileSubject(a.Name))])];
}
