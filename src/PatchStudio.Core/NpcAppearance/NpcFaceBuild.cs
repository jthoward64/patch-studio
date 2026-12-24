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
    private sealed record Chosen(FormKey Npc, FormKey Face, NpcOptions? Options, NpcOption Option, NpcFaceChoice Choice, IReadOnlyList<CopiedField> Fields, bool Merged);

    /// <summary>Builds the layer's faces, and puts the files they need into the mod whole or not at all.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What the layer is to take; until it does, its files count as not built.</returns>
    /// <exception cref="ProblemException">A file of the layer's last build was changed since, or a file in the mod is in the way.</exception>
    public NpcFaceBuilt Run(string layer, string mod, CancellationToken cancel = default)
    {
        var built = new BuiltMod(mod);
        built.Repair();
        session.BuiltFolder = mod;
        WholeBuilds.ThrowIfEdited(built, layer);
        var plan = Plan(layer, cancel);
        var data = session.Records.Data;
        var folder = LayerFolder.In(session.LayerRoot);
        try
        {
            FaceFiles.Write(data, plan.Files, folder.Location, cancel);
            foreach (var (nif, textures) in plan.Retargets)
            {
                FaceGenRetarget.Apply(Path.Combine(folder.Location, nif), textures);
            }
            var id = Guid.NewGuid().ToString("N");
            var part = BuiltPart.Of(id, folder.Location, plan.Files.Keys) with { Layer = layer };
            WholeBuilds.Place(built, session.Project.Id, part, folder.Location);
            var run = new LayerRun(
                NpcAppearanceGenerator.Id, NpcAppearanceGenerator.Version,
                new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    [LayerRun.BuiltSetting] = id,
                },
                DateTimeOffset.Now)
            {
                Inputs = session.FileInputs([.. plan.Read, .. plan.Files.Keys]),
            };
            return new NpcFaceBuilt(new GeneratedStep("NPC Appearance", EspWriter.Id, run, plan.Actions) { Carried = plan.Carried }, plan.Files.Count, plan.Problems);
        }
        finally
        {
            folder.Discard();
        }
    }

    /// <summary>Works out what building the layer's faces gives, the problems included, without writing anything.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    public NpcFacePlan Plan(string layer, CancellationToken cancel = default)
    {
        var project = session.Project;
        var faces = project.Layers.First(l => l.Id == layer).Faces ?? NpcFaceChoices.None;
        var records = session.Records;
        var data = records.Data;
        var release = data.Source.Release;
        var appearance = KnownGames.For(release).NpcAppearance;
        var reader = RecordReaders.For(release);
        var plugins = new PluginReader(data);

        var mods = new PluginMods(data);
        var disabled = mods.Disabled;
        var problems = new List<Problem>();
        var options = NpcOptionFinder.Find(records).ToDictionary(o => o.Npc);
        var npcKind = records.Kind("Npc");
        var offNpcs = disabled.Having(npcKind);
        var wanted = faces.Chosen.SelectMany(c => (FormKey[])[c.Key, c.Value.FaceOf(c.Key)]).ToHashSet();
        var npcChains = records.Catalog(npcKind).Records.Where(r => wanted.Contains(r.FormKey)).ToDictionary(r => r.FormKey, r => r.Overrides);
        bool Has(FormKey npc, ModKey plugin) => npcChains.GetValueOrDefault(npc)?.Contains(plugin) is true || offNpcs.GetValueOrDefault(npc)?.Contains(plugin) is true;
        var chosen = new List<Chosen>();
        foreach (var (npc, choice) in faces.Chosen.OrderBy(c => c.Key.ToString(), StringComparer.Ordinal))
        {
            // a plugin having the NPC is an option only when it changes the face, so one that is not has the first plugin's
            var face = choice.FaceOf(npc);
            var of = options.GetValueOrDefault(npc);
            var donated = options.GetValueOrDefault(face);
            var option = donated?.Options.FirstOrDefault(o => o.Plugin == choice.Plugin)
                ?? (!Has(face, choice.Plugin) ? null : face != npc ? DonorOption(face, choice.Plugin) : of?.Options[0]);
            if (face == npc && of?.Options.Count is null or 1 && Has(npc, choice.Plugin))
            {
                problems.Add(new FaceAlreadyLoads(npc, choice.Plugin));
            }
            else if (option is not null)
            {
                var settings = faces.SettingsOf(option.Mod);
                var fields = appearance.Fields.Where(f => f.Name == "Race" && choice.TakesRace is { } race ? race : settings.Takes(f.Name, f.On)).ToList();
                chosen.Add(new Chosen(npc, face, of, option, choice, fields, option.Disabled || (!settings.KeepAsMaster && mods.InMod(option.Plugin))));
            }
            else
            {
                problems.Add(new FaceChoiceGone(npc, choice.Plugin));
            }
        }
        cancel.ThrowIfCancellationRequested();

        var faceOf = PluginVersions.Copies(plugins, chosen.Select(c => (c.Option.Plugin, npcKind, c.Face)));
        // the version an NPC falls back to for what its face does not give: the last not of a merged mod
        ModKey Staying(Chosen c) => npcChains.GetValueOrDefault(c.Npc) is { Count: > 0 } chain
            ? c.Merged ? chain.LastOrDefault(p => !mods.Is(p, c.Option.Mod)) : chain[^1]
            : default;
        var staying = PluginVersions.Copies(plugins, chosen.Select(c => (Staying(c), npcKind, c.Npc)).Where(s => !s.Item1.IsNull));
        var merged = chosen.Where(c => c.Merged).Select(c => c.Option.Mod).ToHashSet(StringComparer.OrdinalIgnoreCase);
        // whether a merged face cannot link to the plugin's own records, as it is to be turned off or never loads
        bool Takes(ModKey plugin, string mod) => mods.Is(plugin, mod) || (merged.Contains(mod) && mods.Off(plugin));
        // whose version of a record a face takes, of the plugins having it: its mod's, or for a merged face a disabled plugin's when none loads;
        // null to leave it as the load order has it
        ModKey Giving(IReadOnlyList<ModKey> having, string mod) => having.LastOrDefault(p => mods.Is(p, mod)) is { IsNull: false } own ? own
            : merged.Contains(mod) && having.All(mods.Off) ? having[^1] : default;
        var chains = Chains(records, disabled, appearance);
        var walks = chosen.GroupBy(c => c.Option.Mod, StringComparer.OrdinalIgnoreCase).ToDictionary(
            g => g.Key,
            g => FaceWalk.Of(plugins, chains, appearance, having => Giving(having, g.Key), g.SelectMany(c => Linked(c, faceOf[(c.Option.Plugin, c.Face)]))),
            StringComparer.OrdinalIgnoreCase);
        cancel.ThrowIfCancellationRequested();

        // each merged mod's records the faces that can be built reach
        var reached = merged.ToDictionary(m => m, _ => new HashSet<FormKey>(), StringComparer.OrdinalIgnoreCase);
        var whole = new List<Chosen>();
        foreach (var c in chosen)
        {
            var walk = walks[c.Option.Mod];
            var through = walk.Through(Linked(c, faceOf[(c.Option.Plugin, c.Face)])).ToList();
            if (through.FirstOrDefault(walk.Missing.Contains) is { IsNull: false } missing)
            {
                problems.Add(new FaceLinkMissing(c.Npc, missing));
                continue;
            }
            whole.Add(c);
            reached.GetValueOrDefault(c.Option.Mod)?.UnionWith(through);
        }

        var allocator = StableAllocator.For(project, release, layer);
        var made = merged.Order(StringComparer.OrdinalIgnoreCase).ToDictionary(
            m => m,
            IReadOnlyDictionary<FormKey, FormKey> (m) => walks[m].Versions.Where(v => reached[m].Contains(v.Key)).OrderBy(v => v.Key.ToString(), StringComparer.Ordinal)
                .ToDictionary(v => v.Key, v => allocator.GetNextFormKey(v.Value.EditorID)),
            StringComparer.OrdinalIgnoreCase);

        var content = new PluginContent(release);
        var files = new Dictionary<string, GameFile>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, copies) in made)
        {
            foreach (var (key, version) in walks[name].Versions.Where(v => copies.ContainsKey(v.Key)).OrderBy(v => v.Key.ToString(), StringComparer.Ordinal))
            {
                var copy = version.Duplicate(copies[key]);
                Remap(copy, key, name);
                content.Add(copy, null);
                foreach (var path in appearance.Files(copy))
                {
                    if ((ModFiles.Of(data, path, name) ?? (!data.TryGet(path, out _) && disabled.Providers(path) is [.., var last] ? last : null)) is { } file)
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
        var retargets = new List<(string Nif, IReadOnlyDictionary<string, string> Textures)>();
        foreach (var c in whole)
        {
            var source = faceOf[(c.Option.Plugin, c.Face)];
            var walk = walks[c.Option.Mod];
            var fields = c.Fields;
            var race = appearance.Race(source);
            if (c.Merged && fields.Any(f => f.Name == "Race") && Takes(race.ModKey, c.Option.Mod))
            {
                problems.Add(new FaceRaceKept(c.Npc, race, c.Option.Mod));
                fields = [.. fields.Where(f => f.Name != "Race")];
            }
            var stored = source.Duplicate(c.Npc);
            if (c.Merged)
            {
                var probe = RecordBlank.Of(release, source.GetType(), source.FormKey);
                FieldCopy.CopyIn(probe, source, fields.Where(f => f is not CopiedFlag).Select(f => f.Name));
                Remap(stored, c.Npc, c.Option.Mod, probe.EnumerateFormLinks().Select(l => l.FormKey).ToHashSet());
            }
            List<Change> changes =
            [
                .. fields.OrderBy(f => f is not CopiedFlag).Select(f => f.Restore(source)),
                .. Template(c) is not null ? [new SetRecordFlag(RecordFlagKind.TemplateTraits, false)] : Array.Empty<Change>(),
            ];
            actions.Add(new AddRule(new Rule(new FormIs(c.Npc), changes)));
            carried.Add(stored);

            var becomes = !fields.Any(f => f.Name == "Race") && staying.GetValueOrDefault((Staying(c), c.Npc)) is { } stays ? appearance.Race(stays) : race;
            var map = made.GetValueOrDefault(c.Option.Mod);
            var headParts = fields.FirstOrDefault(f => f.Name == "HeadParts")?.Targets(source) ?? [];
            var skin = fields.Any(f => f.Linked && f.Targets(source).Contains(appearance.Skin(source))) ? appearance.Skin(source) : (FormKey?)null;
            edits.AddRange(FaceRaces.Of(walk, k => map?.GetValueOrDefault(k, k) ?? k, appearance, reader, headParts, skin, becomes, race));

            var faceGenMod = c.Choice.FaceGenMod ?? c.Option.FaceGenMod;
            // a donor's FaceGen goes to the NPC's own paths, where the game looks for it
            var from = appearance.FaceGenFiles(c.Face);
            var to = appearance.FaceGenFiles(c.Npc);
            looked.AddRange(from);
            var found = faceGenMod is null ? [] : from.Zip(to).Select(p => (To: p.Second, File: ModFiles.Of(data, p.First, faceGenMod))).Where(p => p.File is not null).ToList();
            if (found.Count == 0)
            {
                problems.Add(new FaceGenMissing(c.Npc, faceGenMod));
            }
            foreach (var (path, file) in found)
            {
                files[path] = file!;
            }
            if (c.Face != c.Npc && found.Any(f => f.To == to[0]))
            {
                retargets.Add((to[0], from.Skip(1).Zip(to.Skip(1)).ToDictionary(p => p.First, p => p.Second, StringComparer.OrdinalIgnoreCase)));
            }
        }
        actions.AddRange(edits.Distinct().Select(e => new AddRule(e)));
        cancel.ThrowIfCancellationRequested();
        var read = walks.Values.SelectMany(w => w.Read).Concat(chosen.Select(c => c.Option.Plugin)).Distinct().Select(p => p.FileName.String);
        return new NpcFacePlan(actions, carried, files, retargets, problems, [.. read, .. looked]);

        // the template an NPC takes its face from, which a face of its own replaces
        FormKey? Template(Chosen c) => c.Options is { } of ? of.Template
            : staying.GetValueOrDefault((Staying(c), c.Npc)) is { } stays ? appearance.FaceTemplate(stays) : null;

        // a donor's version that is not one of its options, with the FaceGen its mod or else the load order gives
        NpcOption DonorOption(FormKey donor, ModKey plugin)
        {
            var mod = mods.Of(plugin);
            var (source, faceGenMod) = NpcDonors.FaceGenOf(data, appearance, donor, mod);
            return new NpcOption(plugin, mod, source, faceGenMod, null, [], default, null) { Disabled = mods.Off(plugin) };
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
