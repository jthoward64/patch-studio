// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.NpcAppearance.Import;

/// <summary>Turns another tool's face choices into an NPC Appearance layer's, against the faces the modlist has.</summary>
public static class NpcChoiceImport
{
    /// <param name="records">The modlist's records.</param>
    /// <param name="imported">What the tool's file chooses.</param>
    public static NpcImported Resolve(RecordResolver records, ImportedFaces imported)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(imported);
        var versions = NpcDonors.Read(records).ToLookup(d => d.Npc);
        var catalog = records.Catalog(records.Kind("Npc"));
        var appearance = KnownGames.For(records.Data.Source.Release).NpcAppearance;
        var chosen = new Dictionary<Mutagen.Bethesda.Plugins.FormKey, NpcFaceChoice>();
        var problems = new List<NpcImportSkip>();
        var otherDefaults = 0;
        foreach (var face in imported.Faces)
        {
            var npc = catalog.Find(face.Npc);
            NpcImportSkip Skip(NpcImportProblem problem) =>
                new(face.Npc, npc?.EditorId, problem, string.Join(", ", face.Plugins.Count > 0 ? face.Plugins.Select(p => p.FileName.String) : face.Mods));
            if (npc is null)
            {
                problems.Add(Skip(NpcImportProblem.NoNpc));
                continue;
            }
            var of = versions[face.Face].ToList();
            var version = face.Plugins.Count > 0
                ? face.Plugins.Select(p => of.FirstOrDefault(v => v.Plugin == p)).FirstOrDefault(v => v is not null)
                : face.Mods.Select(m => of.LastOrDefault(v => string.Equals(v.Mod, m, StringComparison.OrdinalIgnoreCase))).FirstOrDefault(v => v is not null);
            if (version is null)
            {
                problems.Add(Skip(NpcImportProblem.NoFace));
                continue;
            }
            var path = appearance.FaceGenFiles(face.Face)[0];
            var faceGen = face.Mods.FirstOrDefault(m => ModFiles.Of(records.Data, path, m) is not null);
            if (faceGen is null && face.Plugins.Count > 0 && face.Mods.Count > 0)
            {
                problems.Add(Skip(NpcImportProblem.NoFaceGen) with { Named = string.Join(", ", face.Mods) });
            }
            chosen[face.Npc] = new NpcFaceChoice(version.Plugin, faceGen is not null && !string.Equals(faceGen, version.FaceGenMod, StringComparison.OrdinalIgnoreCase) ? faceGen : null)
            {
                Donor = face.Donor,
            };
            if (face.DefaultPlugin is { } rest && rest != npc.Plugin)
            {
                otherDefaults++;
            }
        }
        return new(imported.Tool, NpcFaceChoices.None with { Chosen = chosen }, problems, otherDefaults);
    }
}
