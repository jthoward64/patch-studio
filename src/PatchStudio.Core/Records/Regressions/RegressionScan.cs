// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Bash;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>Records whose winning override puts back a field to the base game's value that a lower plugin changed, as PJM's previs checker finds them
/// (FO4Check_PreVisbines.pas V4.9i, <c>GetLastOverrideWithElementUnlikeBase</c>, lines 3173-3250).</summary>
internal static class RegressionScan
{
    /// <summary>
    /// Those records, by FormKey; a plugin that cannot be read is left out, and a record whose winning version is a partial form or comes from a PatchStudio
    /// export is passed over.
    /// </summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="only">The one record to check; every one when null.</param>
    public static IReadOnlyList<Regression> Of(GameData data, RecordSummary? only = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        var release = data.Source.Release;
        var based = BasePlugins.Of(data);
        var tags = new Lazy<BashTags>(() => BashTags.Of(data));
        var chains = OverrideChains.Of(
            data, RegressionKind.For(release), k => k.Getter, 3, mod => (mod.ModKey, Tags: tags.Value.For(mod), Exported: ProjectStamp.Read(PluginHeaders.Description(mod) ?? "") is not null,
                Masters: mod.MasterReferences.Select(m => m.Master).ToHashSet()),
            (kind, record) => kind.Partial(record) ? null : Slim(release, kind, record),
            holders => holders.SkipLast(1).Any(h => !based.Contains(h)), only);
        List<Regression> found = [];
        foreach (var chain in chains)
        {
            if (chain.Versions[^1].Value is null || chain.Versions[^1].Plugin.Exported)
            {
                continue;
            }
            List<(ModKey Plugin, IMajorRecordGetter Slim)> versions = [.. chain.Versions.Where(v => v.Value is not null).Select(v => (v.Plugin.ModKey, v.Value!))];
            var tagged = chain.Versions.ToDictionary(v => v.Plugin.ModKey, v => v.Plugin.Tags);
            var winner = versions[^1].Slim;
            List<RegressionSetter> fields = [];
            foreach (var field in chain.Kind.Fields.Where(f => f.Applies?.Invoke(winner) is not false))
            {
                if (field.Find(versions, based, () => RecordBlank.Of(release, chain.Kind.Class, chain.Record)) is { } setter)
                {
                    fields.Add(setter with
                    {
                        Tagged = field.Tags.Count == 0 || field.Tags.Any(tagged[setter.Setter].Contains),
                        Reported = field.Reported && !chain.Versions[^1].Plugin.Masters.Contains(setter.Setter),
                    });
                }
            }
            if (fields.Count > 0)
            {
                found.Add(new(chain.Record, chain.Kind, versions[^1].Plugin, fields, winner));
            }
        }
        return [.. found.OrderBy(r => r.Record.ToString(), StringComparer.Ordinal)];
    }

    // the checked fields and the flags alone, read while the plugin is open
    private static IMajorRecordGetter Slim(GameRelease release, RegressionKind kind, IMajorRecordGetter record)
    {
        var slim = RecordBlank.Of(release, kind.Class, record.FormKey);
        FieldCopy.CopyIn(slim, record, [.. kind.Fields.Select(f => f.Field.Name), "Flags", "EditorID"]);
        return slim;
    }
}
