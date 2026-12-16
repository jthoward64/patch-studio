// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Hhs;

/// <summary>The height HHS raises whoever wears an armor by: the one its addons' meshes give, undecided where they give several.</summary>
/// <remarks>
/// In game HHS takes the first slot of its slot list whose worn mesh has a height, so an armor whose meshes give different heights is left
/// undecided. Its addons are read as the load order leaves them.
/// </remarks>
internal sealed class HhsRuntimeLayer(IModlistContext modlist, HhsHeights heights) : RuleRunLayer
{
    private static readonly IReadOnlySet<string> Armor = new HashSet<string>(StringComparer.Ordinal) { "Armor" };

    public override RuntimeLayerInfo Info { get; } = HhsFramework.Identity.Layer(
        new HashSet<Type> { typeof(SetField) }, new RuntimeStage(ExtenderMessage.F4seActorLoad, HhsFramework.Dll), Strings.LayerDescription, types: Armor);

    public override IReadOnlyList<string> Problems => heights.Problems;

    public override IReadOnlySet<string> ProblemFiles => heights.ProblemFiles;

    /// <summary>A rule per file in the folder, or JSON entry, for the armors whose addons' meshes it decides.</summary>
    public override IReadOnlyList<Rule> Rules => field ??= [.. FolderRules()];

    protected override bool Leaves(string recordType) => recordType != "Armor";

    protected override RuleRun? Run(IRecordContext record)
    {
        var found = HhsArmors.Addons(record, modlist).SelectMany(a => a.Meshes).Select(heights.Of).OfType<HhsHeight>().DistinctBy(h => h.Source).ToList();
        if (found.Count == 0)
        {
            return null;
        }
        var run = new RuleRun(record, modlist);
        var decided = found.Select(h => h.Value).Distinct().Count() == 1;
        foreach (var height in found)
        {
            Change[] changes = [new SetField(RecordField.HeelHeight, height.Value)];
            if (decided)
            {
                run.Apply(changes, height.Source);
            }
            else
            {
                run.Undecided(changes, height.Source);
            }
        }
        return run;
    }

    private IEnumerable<Rule> FolderRules()
    {
        if (heights.FolderNames.Count == 0 && !heights.JsonMeshes.Any())
        {
            yield break;
        }
        var json = heights.JsonMeshes.ToHashSet(StringComparer.Ordinal);
        var addons = (modlist.FormsOf("ArmorAddon") ?? [])
            .Select(f => (Form: f, Record: modlist.Record(f, "ArmorAddon")?.Record as IArmorAddonGetter))
            .Where(a => a.Record is not null)
            .SelectMany(a => HhsArmors.Meshes(a.Record!).Select(m => (a.Form, Mesh: m)))
            .Where(a => heights.FolderNames.Contains(Path.GetFileNameWithoutExtension(HhsPaths.Mesh(a.Mesh))) || json.Contains(HhsPaths.Key(a.Mesh)))
            .ToLookup(a => a.Mesh, a => a.Form, StringComparer.OrdinalIgnoreCase);
        foreach (var group in heights.FromFolder(addons.Select(a => a.Key)).GroupBy(m => (m.Height.Value, m.Height.Source)))
        {
            List<RuleFilter> having = [.. group.SelectMany(m => addons[m.Mesh]).Distinct().Select(a => new InList(RecordList.ArmorAddons, a))];
            yield return new Rule(new AllOf([new RecordTypeIs("Armor"), new AnyOf(having)]), [new SetField(RecordField.HeelHeight, group.Key.Value)], group.Key.Source);
        }
    }
}
