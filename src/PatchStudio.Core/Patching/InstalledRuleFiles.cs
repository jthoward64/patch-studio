// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Patching;

/// <summary>The rule files installed where runtime frameworks read them, each with the record types its rules change and its fingerprint.</summary>
internal sealed class InstalledRuleFiles
{
    // each file's types, null for any type, and its fingerprint, by data path
    private readonly Dictionary<string, (HashSet<string>? Types, string Print)> _files = [with(StringComparer.OrdinalIgnoreCase)];

    /// <param name="sessions">The patchers, opened over <paramref name="read"/>.</param>
    /// <param name="read">The modlist as the frameworks read it.</param>
    /// <param name="modlist">The modlist, for the files' fingerprints.</param>
    public InstalledRuleFiles(PatcherSessions sessions, IModlistContext read, ModlistContext modlist)
    {
        foreach (var (patcher, session) in sessions.Sessions)
        {
            if (sessions.PlacesOf(patcher.Id) is not { } places)
            {
                continue;
            }
            var layers = Untrusted.Try(() => session.RuntimeLayers.ToList()) ?? [];
            // a file with no rules read from it counts for every type its frameworks change
            var any = layers.Count == 0 || layers.Any(l => l.Info.Types is null) ? null : layers.SelectMany(l => l.Info.Types!).ToHashSet(StringComparer.Ordinal);
            Dictionary<string, HashSet<string>?> ruled = [with(StringComparer.OrdinalIgnoreCase)];
            foreach (var layer in layers)
            {
                foreach (var rule in Untrusted.Try(() => layer.Rules.ToList()) ?? [])
                {
                    if (rule.Source is { } source)
                    {
                        var path = DataPath.Normalize(source.Path);
                        var types = RuleScope.RecordTypes(rule.Filter) ?? layer.Info.Types;
                        ruled[path] = ruled.TryGetValue(path, out var known) ? Union(known, types) : types?.ToHashSet(StringComparer.Ordinal);
                    }
                }
            }
            foreach (var path in RuleFileSpots.Installed(read, places))
            {
                var types = ruled.TryGetValue(path, out var found) ? found : any;
                _files[path] = (_files.TryGetValue(path, out var other) ? Union(other.Types, types) : types, InputFingerprints.File(modlist, path));
            }
        }
    }

    /// <summary>A print of the files whose rules change records of the types.</summary>
    /// <param name="types">The record types; every type when null.</param>
    public string Print(IReadOnlySet<string>? types) =>
        InputFingerprints.Hash(string.Join('\n', _files.Where(f => types is null || f.Value.Types is null || f.Value.Types.Overlaps(types))
            .OrderBy(f => f.Key, StringComparer.OrdinalIgnoreCase).Select(f => $"{f.Key}|{f.Value.Print}")));

    // null stands for any type
    private static HashSet<string>? Union(HashSet<string>? known, IReadOnlySet<string>? more) =>
        known is null || more is null ? null : new HashSet<string>([.. known, .. more], StringComparer.Ordinal);
}
