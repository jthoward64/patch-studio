// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Games;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>Builds an NPC Appearance layer: the faces chosen, the records and files their mods give, and the races they need.</summary>
public sealed class NpcFaceBuild(ProjectSession session)
{
    private sealed record Chosen(FormKey Npc, NpcOptions Options, NpcOption Option, NpcFaceChoice Choice, IReadOnlyList<NpcField> Fields, bool Merged);

    /// <summary>Builds the layer's faces, and puts the files they need into the mod whole or not at all.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What the layer is to take; until it does, its files count as not built.</returns>
    /// <exception cref="ProblemException">A file of the layer's last build was changed since, or a file in the mod is in the way.</exception>
    public NpcFaceBuilt Run(string layer, string mod, CancellationToken cancel = default)
    {
        var project = session.Project;
        var faces = project.Layers.First(l => l.Id == layer).Faces ?? NpcFaceChoices.None;
        var records = session.Records;
        var data = records.Data;
        var release = data.Source.Release;
        var appearance = KnownGames.For(release).NpcAppearance;
        var reader = RecordReaders.For(release);
        var plugins = new PluginReader(data);
        var built = new BuiltMod(mod);
        built.Repair();
        session.BuiltFolder = mod;
        WholeBuilds.ThrowIfEdited(built, layer);

        var layers = data.LoadOrder.Plugins.Where(p => p.File is not null).ToDictionary(p => p.ModKey, p => p.File!.Value.Layer);
        var disabled = DisabledMods.Of(data);
        bool Off(ModKey plugin) => disabled.File(plugin) is not null;
        string ModOf(ModKey plugin) => layers.GetValueOrDefault(plugin)?.Name ?? disabled.ModOf(plugin) ?? plugin.FileName;
        bool OfMod(ModKey plugin, string name) => string.Equals(ModOf(plugin), name, StringComparison.OrdinalIgnoreCase);
        var problems = new List<Problem>();
        var options = NpcOptionFinder.Find(records).ToDictionary(o => o.Npc);
        var npcKind = records.Kind("Npc");
        var offNpcs = disabled.Having(npcKind);
        var npcChains = records.Catalog(npcKind).Records.Where(r => faces.Chosen.ContainsKey(r.FormKey)).ToDictionary(r => r.FormKey, r => r.Overrides);
        bool Has(FormKey npc, ModKey plugin) => npcChains.GetValueOrDefault(npc)?.Contains(plugin) is true || offNpcs.GetValueOrDefault(npc)?.Contains(plugin) is true;
        var chosen = new List<Chosen>();
        foreach (var (npc, choice) in faces.Chosen.OrderBy(c => c.Key.ToString(), StringComparer.Ordinal))
        {
            // a plugin having the NPC is an option only when it changes the face, so one that is not has the first plugin's
            var of = options.GetValueOrDefault(npc);
            var option = of?.Options.FirstOrDefault(o => o.Plugin == choice.Plugin) ?? (of is not null && Has(npc, choice.Plugin) ? of.Options[0] : null);
            if (of is null && Has(npc, choice.Plugin))
            {
                problems.Add(new FaceAlreadyLoads(npc, choice.Plugin));
            }
            else if (option is not null)
            {
                var settings = faces.SettingsOf(option.Mod);
                var fields = appearance.Fields.Where(f => f.On ? !settings.Removed.Contains(f.Name) : settings.Added.Contains(f.Name)).ToList();
                chosen.Add(new Chosen(npc, of!, option, choice, fields, option.Disabled || (!settings.KeepAsMaster && layers.GetValueOrDefault(option.Plugin)?.Kind == DataLayerKind.Mod)));
            }
            else
            {
                problems.Add(new FaceChoiceGone(npc, choice.Plugin));
            }
        }
        cancel.ThrowIfCancellationRequested();

        var faceOf = PluginVersions.Copies(plugins, chosen.Select(c => (c.Option.Plugin, npcKind, c.Npc)));
        // the version an NPC falls back to for what its face does not give: the last not of a merged mod
        ModKey Staying(Chosen c) => npcChains.GetValueOrDefault(c.Npc) is { Count: > 0 } chain
            ? c.Merged ? chain.LastOrDefault(p => !OfMod(p, c.Option.Mod)) : chain[^1]
            : default;
        var staying = PluginVersions.Copies(plugins, chosen.Select(c => (Staying(c), npcKind, c.Npc)).Where(s => !s.Item1.IsNull));
        var merged = chosen.Where(c => c.Merged).Select(c => c.Option.Mod).ToHashSet(StringComparer.OrdinalIgnoreCase);
        // a merged face also takes what it reaches in any disabled plugin, as none loads
        bool Takes(ModKey plugin, string mod) => OfMod(plugin, mod) || (merged.Contains(mod) && Off(plugin));
        var chains = Chains(records, disabled, appearance);
        var walks = chosen.GroupBy(c => c.Option.Mod, StringComparer.OrdinalIgnoreCase).ToDictionary(
            g => g.Key,
            g => FaceWalk.Of(plugins, chains, appearance, p => Takes(p, g.Key), g.SelectMany(c => Linked(c, faceOf[(c.Option.Plugin, c.Npc)]))),
            StringComparer.OrdinalIgnoreCase);
        cancel.ThrowIfCancellationRequested();

        var allocator = StableAllocator.For(project, release, layer);
        var made = merged.Order(StringComparer.OrdinalIgnoreCase).ToDictionary(
            m => m,
            IReadOnlyDictionary<FormKey, FormKey> (m) => walks[m].Versions.OrderBy(v => v.Key.ToString(), StringComparer.Ordinal)
                .ToDictionary(v => v.Key, v => allocator.GetNextFormKey(v.Value.EditorID)),
            StringComparer.OrdinalIgnoreCase);

        var content = new PluginContent(release);
        var files = new Dictionary<string, GameFile>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in made.Keys)
        {
            foreach (var (key, version) in walks[name].Versions.OrderBy(v => v.Key.ToString(), StringComparer.Ordinal))
            {
                var copy = version.Duplicate(made[name][key]);
                Remap(copy, key, name);
                content.Add(copy, null);
                foreach (var path in appearance.Files(copy))
                {
                    if ((FaceFiles.Of(data, path, name) ?? (disabled.Providers(path) is [.., var last] ? last : null)) is { } file)
                    {
                        files[file.Path] = file;
                    }
                }
            }
        }

        List<ProjectAction> actions = [.. content.Actions];
        List<IMajorRecordGetter> carried = [.. content.Stored];
        var edits = new List<Edit>();
        var looked = new List<string>();
        foreach (var c in chosen)
        {
            var source = faceOf[(c.Option.Plugin, c.Npc)];
            var walk = walks[c.Option.Mod];
            var through = walk.Through(Linked(c, source)).ToList();
            if (through.FirstOrDefault(walk.Missing.Contains) is { IsNull: false } missing)
            {
                problems.Add(new FaceLinkMissing(c.Npc, missing));
                continue;
            }
            var fields = c.Fields;
            var race = appearance.Race(source);
            if (c.Merged && fields.Any(f => f.Name == "Race") && Takes(race.ModKey, c.Option.Mod))
            {
                problems.Add(new FaceRaceKept(c.Npc, race, c.Option.Mod));
                fields = [.. fields.Where(f => f.Name != "Race")];
            }
            var stored = source.DeepCopy();
            if (c.Merged)
            {
                var probe = RecordBlank.Of(release, source.GetType(), source.FormKey);
                FieldCopy.CopyIn(probe, source, fields.Where(f => f is not NpcFlagField).Select(f => f.Name));
                Remap(stored, c.Npc, c.Option.Mod, probe.EnumerateFormLinks().Select(l => l.FormKey).ToHashSet());
            }
            List<Change> changes =
            [
                .. fields.OfType<NpcFlagField>().Select(f => new SetRecordFlag(f.Kind, f.Of(source))),
                .. fields.Where(f => f is not NpcFlagField).Select(f => new CarryField(f.Name)),
                .. c.Options.Template is not null ? [new SetRecordFlag(RecordFlagKind.TemplateTraits, false)] : Array.Empty<Change>(),
            ];
            actions.Add(new AddRule(new Rule(new FormIs(c.Npc), changes)));
            carried.Add(stored);

            var becomes = !fields.Any(f => f.Name == "Race") && staying.GetValueOrDefault((Staying(c), c.Npc)) is { } stays ? appearance.Race(stays) : race;
            var map = made.GetValueOrDefault(c.Option.Mod);
            var headParts = fields.FirstOrDefault(f => f.Name == "HeadParts")?.Targets(source) ?? [];
            var skin = fields.Any(f => f.Linked && f.Targets(source).Contains(appearance.Skin(source))) ? appearance.Skin(source) : (FormKey?)null;
            edits.AddRange(FaceRaces.Of(walk, k => map?.GetValueOrDefault(k, k) ?? k, appearance, reader, headParts, skin, becomes, race));

            var faceGenMod = c.Choice.FaceGenMod ?? c.Option.FaceGenMod;
            var faceGen = appearance.FaceGenFiles(c.Npc);
            looked.AddRange(faceGen);
            var found = faceGenMod is null ? [] : faceGen.Select(p => FaceFiles.Of(data, p, faceGenMod)).OfType<GameFile>().ToList();
            if (found.Count == 0)
            {
                problems.Add(new FaceGenMissing(c.Npc, faceGenMod));
            }
            foreach (var file in found)
            {
                files[file.Path] = file;
            }
        }
        actions.AddRange(edits.Distinct().Select(e => new AddRule(e)));
        cancel.ThrowIfCancellationRequested();

        var folder = LayerFolder.In(session.LayerRoot);
        try
        {
            FaceFiles.Write(data, files, folder.Location, cancel);
            var id = Guid.NewGuid().ToString("N");
            var part = BuiltPart.Of(id, folder.Location, files.Keys) with { Layer = layer };
            WholeBuilds.Place(built, project.Id, part, folder.Location);
            var read = walks.Values.SelectMany(w => w.Read).Concat(chosen.Select(c => c.Option.Plugin)).Distinct().Select(p => p.FileName.String);
            var run = new LayerRun(
                NpcAppearanceGenerator.Id, NpcAppearanceGenerator.Version,
                new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    [LayerRun.BuiltSetting] = id,
                },
                DateTimeOffset.Now)
            {
                Inputs = session.FileInputs([.. read, .. files.Keys, .. looked]),
            };
            return new NpcFaceBuilt(new GeneratedStep("NPC Appearance", EspWriter.Id, run, actions) { Carried = carried }, files.Count, problems);
        }
        finally
        {
            folder.Discard();
        }

        // links to the merged mod's records become their copies'; any other of its records a link names is left out, so its plugin is not needed
        void Remap(IMajorRecord record, FormKey named, string name, IReadOnlySet<FormKey>? reported = null)
        {
            var map = made[name];
            var cleared = record.EnumerateFormLinks().Select(l => l.FormKey).Where(k => !k.IsNull && !map.ContainsKey(k) && Takes(k.ModKey, name)).Distinct().ToList();
            foreach (var link in cleared.Where(k => reported?.Contains(k) ?? true))
            {
                problems.Add(new FaceLinkCleared(named, link, name));
            }
            record.RemapLinks(cleared.Aggregate(new Dictionary<FormKey, FormKey>(map), (all, k) => { all[k] = FormKey.Null; return all; }));
        }
    }

    // what the face's ticked linked fields link to
    private static IEnumerable<FormKey> Linked(Chosen chosen, IMajorRecordGetter face) => chosen.Fields.Where(f => f.Linked).SelectMany(f => f.Targets(face));

    // each appearance record's type and the plugins having it, in load order and then disabled mods' plugins
    private static Dictionary<FormKey, (RecordKind Kind, IReadOnlyList<ModKey> Plugins)> Chains(RecordResolver records, DisabledMods disabled, INpcAppearance appearance)
    {
        var chains = new Dictionary<FormKey, (RecordKind, IReadOnlyList<ModKey>)>();
        foreach (var kind in records.Kinds.Where(k => appearance.Reached.Contains(k.Getter)))
        {
            var off = disabled.Having(kind);
            foreach (var record in records.Catalog(kind).Records)
            {
                chains[record.FormKey] = (kind, [.. record.Overrides, .. off.GetValueOrDefault(record.FormKey) ?? []]);
            }
            foreach (var (key, plugins) in off.Where(o => !chains.ContainsKey(o.Key)))
            {
                chains[key] = (kind, plugins);
            }
        }
        return chains;
    }
}
