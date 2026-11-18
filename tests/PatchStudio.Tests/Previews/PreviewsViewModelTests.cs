// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Assets.Swf;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Previews;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Previews;

public sealed class PreviewsViewModelTests
{
    private static readonly RecordKind Armor = new(typeof(IArmorGetter), "Armor", "ARMO");

    [Fact]
    public Task SkyUIsPreviewFollowsTheProjectsChangesBeforeAnyExport() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorMaterialIron");
        game.Mod("SkyUI_SE");
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        cuirass.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.LightArmor, FirstPersonFlags = BipedObjectFlag.Body };
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        project.Previews!.IsShown = true;
        ProjectSetup.Select(project, project.Records!.Rows.Single());

        await Shows(project, "Other").ConfigureAwait(true);
        Rows(project).ShouldBe(["Weight class=Light", "Slot=Body", "Material=Other", "Icon=lightarmor_body"]);
        await project.Act.Execute([new ApplyTrait("vanilla:ArmorMaterialIron", [cuirass.FormKey])]).ToTask().ConfigureAwait(true);
        await Shows(project, "Iron").ConfigureAwait(true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Shows(project, "Other").ConfigureAwait(true);
    });

    [Fact]
    public Task SaysItIsWorkingFromAReadUntilItsAnswer() => Headless.Run(async () =>
    {
        var answer = new TaskCompletionSource<RecordPreviews>();
        using var previews = new PreviewsViewModel((_, _) => answer.Task, new IconFiles(_ => Task.FromResult<SwfMovie?>(null), _ => Task.FromResult<string?>(null)))
        {
            IsShown = true,
        };
        previews.Working.ShouldBeFalse();

        previews.Show(Armor, new RecordSummary(new FormKey(ModKey.FromFileName("Armory.esp"), 0x800), "Cuirass", "Cuirass", [ModKey.FromFileName("Armory.esp")]));
        previews.Working.ShouldBeTrue();
        answer.SetResult(new RecordPreviews(Covered: true, []));

        await Ui.Until(() => !previews.Working, "the answer to end the work").ConfigureAwait(true);
        previews.Message.ShouldBe(Strings.PreviewsNone);
    });

    [Fact]
    public Task SaysNoPatcherPreviewsTheKindWhenNoneInstalledShowsIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        project.Previews!.IsShown = true;
        ProjectSetup.Select(project, project.Records!.Rows.Single());

        await Ui.Until(() => project.Previews.Message == Strings.PreviewsNoneForKind, "no patcher to preview armor", () => $"{project.Previews.Message}").ConfigureAwait(true);
        project.Previews.Previews.ShouldBeEmpty();
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task SaysWhetherNothingShownIsTheRecordOrItsKind(bool covered) => Headless.Run(async () =>
    {
        using var previews = new PreviewsViewModel(
            (_, _) => Task.FromResult(new RecordPreviews(covered, [])),
            new IconFiles(_ => Task.FromResult<SwfMovie?>(null), _ => Task.FromResult<string?>(null)));
        previews.IsShown = true;

        previews.Show(Armor, new RecordSummary(new FormKey(ModKey.FromFileName("Armory.esp"), 1), "Cuirass", null, []));
        var expected = covered ? Strings.PreviewsNone : Strings.PreviewsNoneForKind;
        await Ui.Until(() => previews.Message == expected, expected, () => $"{previews.Message}").ConfigureAwait(true);
    });

    // SkyUI's preview showing that material
    private static Task Shows(ProjectViewModel project, string material) =>
        Ui.Until(() => Rows(project).Contains($"Material={material}"), $"the material to show {material}", () => string.Join("; ", Rows(project)));

    private static List<string> Rows(ProjectViewModel project) =>
        [.. project.Previews!.Previews.Where(p => p.Name == "SkyUI").SelectMany(p => p.Rows).Select(r => $"{r.Row.Label}={r.Row.Value}")];
}
