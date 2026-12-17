// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Core.Projects;
using PatchStudio.Pandora;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Pandora;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Pandora;
using Shouldly;

namespace PatchStudio.Tests.Pandora;

/// <summary>Pandora layers from the Layers panel: the patches picked, run with Pandora itself into a mod of the project's, and told when out of date.</summary>
public sealed class PandoraRunnerTests
{
    private const string Master = "meshes/actors/character/behaviors/0_master.hkx";

    [Fact]
    public Task ALayerStartsFromTheAuthorsChoiceIsRunAndTellsWhenItsPatchesChange() => Headless.Run(async () =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "nothing mounts the data folder yet");
        using var game = new SkyrimMo2();
        Patch(game, "one", "One", "bFromOne");
        Patch(game, "two", "Two", "bFromTwo");
        Patch(game, "coded", "Coded", "bFromCode");
        game.Files("Moves", "Pandora_Engine/mod/coded/plugins/x/x.dll", "not run");
        game.Files("Theirs", "Pandora_Engine/ActiveMods.json", """[{"code":"two","active":false,"priority":1},{"code":"one","active":true,"priority":2}]""");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.Layers.OffersPandora.ShouldBeTrue();
        project.PandoraCache = game.Tree.Path("cache");
        Action<PandoraViewModel> choose = asked =>
        {
            asked.Outputs.ShouldBe(Formats.Format(Formats.PandoraOutputs, "Theirs"));
            asked.Rows.Select(r => (r.Code, r.IsOn, r.IsEnabled)).ShouldBe([("two", false, true), ("one", true, true), ("coded", false, false)]);
            asked.Rows.Select(r => r.Difference).ShouldBe([null, null, Strings.PandoraUnsupported]);
        };
        using var setting = project.AskBehaviors.RegisterHandler(context =>
        {
            choose(context.Input);
            context.SetOutput(true);
        });
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        var told = new List<NoticeList>();
        using var telling = project.ShowNotice.RegisterHandler(context =>
        {
            told.Add(context.Input);
            context.SetOutput(System.Reactive.Unit.Default);
        });
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsPandora);
        Task Tagged(string? tag) => Ui.Until(() => Found()?.Build is { } build && build.Tag == tag, $"the tag {tag}", () => $"{Found()?.Build}; {string.Join("; ", project.Problems.Select(p => p.Text))}");
        bool Has(string variable) => File.ReadAllBytes(game.Tree.Path("MO2/mods/Test/" + Master)).AsSpan().IndexOf(System.Text.Encoding.ASCII.GetBytes(variable)) >= 0;

        await project.Layers.AddPandora.Execute().ToTask().ConfigureAwait(true);
        await Tagged(Strings.LayerNotBuilt).ConfigureAwait(true);
        (Found()!.Retypes, Found()!.Reruns).ShouldBe((false, false));
        Found()!.Build!.Reasons.ShouldBe(Formats.Format(Formats.PandoraOutputs, "Theirs"));

        await project.Layers.ApplyBehaviors.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(Strings.PandoraOtherOutput).ConfigureAwait(true);
        (Has("bFromOne"), Has("bFromTwo"), Has("bFromCode")).ShouldBe((true, false, false));
        told.ShouldHaveSingleItem().Lines.ShouldBe([Formats.Format(Formats.PandoraNotApplied, "Coded")]);

        choose = asked =>
        {
            asked.Rows[0].IsOn = true;
            asked.Rows[0].Difference.ShouldBe(Formats.Format(Formats.PandoraOffThere, "Theirs"));
        };
        await project.Layers.SetBehaviors.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(Strings.PgPatcherOutOfDate).ConfigureAwait(true);
        Found()!.Build!.Reasons.ShouldStartWith(Strings.PandoraChanged);
        await project.Layers.ApplyBehaviors.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(Strings.PandoraOtherOutput).ConfigureAwait(true);
        Has("bFromTwo").ShouldBeTrue();
        project.Problems.ShouldBeEmpty();
    });

    [Fact]
    public Task TheWindowMovesPatchesMarksWhatDiffersAndGoesBackToTheAuthorsChoice() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        BehaviorPatch[] patches = [.. "abc".Select(c => c.ToString()).Select(c => new BehaviorPatch(c, c.ToUpperInvariant(), "Me", "Mod", c, c, false))];
        var theirs = new BehaviorPatching { Off = ["b"], Order = ["c", "a", "b"] };
        var before = new BehaviorPatching { Off = ["gone"], Order = ["b", "gone", "a"] };
        var settings = new PandoraViewModel(patches, before, (theirs, "Theirs"), []);
        settings.Patching.ShouldBe(before);
        new PandoraViewModel(patches, BehaviorPatching.Default, null, []).Patching.ShouldBe(BehaviorPatching.Default);
        var window = new PandoraWindow(settings);
        window.Show();
        T Find<T>(string name)
            where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        await Ui.Until(() => window.GetVisualDescendants().OfType<CheckBox>().Count() == 3, "the patches").ConfigureAwait(true);

        Find<TextBlock>("Outputs").IsVisible.ShouldBeFalse();
        Find<TextBlock>("Order").Text.ShouldBe(Formats.Format(Formats.PandoraOrderDiffers, "Theirs"));
        settings.Rows.Select(r => r.Difference).ShouldBe([Formats.Format(Formats.PandoraOffThere, "Theirs"), null, null]);
        (Find<Button>("Up").IsEffectivelyEnabled, Find<Button>("Down").IsEffectivelyEnabled).ShouldBe((false, false));
        settings.Selected = settings.Rows[2];
        (Find<Button>("Up").IsEffectivelyEnabled, Find<Button>("Down").IsEffectivelyEnabled).ShouldBe((true, false));
        settings.MoveUp.Execute().Subscribe();
        settings.Selected.ShouldBe(settings.Rows[1]);
        settings.Patching.ShouldBe(new BehaviorPatching { Off = ["gone"], Order = ["b", "c", "a"] });

        settings.UseTheirs.Execute().Subscribe();
        settings.Patching.ShouldBe(new BehaviorPatching { Off = ["gone", "b"], Order = ["c", "a", "b"] });
        Find<TextBlock>("Order").Text.ShouldBeNull();
        settings.Rows.ShouldAllBe(r => r.Difference == null);
        settings.SortByName.Execute().Subscribe();
        settings.Patching.ShouldBe(new BehaviorPatching { Off = ["gone", "b"] });
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });

    // a variable added to the game's main behavior
    private static void Patch(SkyrimMo2 game, string code, string name, string variable)
    {
        game.Files("Moves", $"Pandora_Engine/mod/{code}/info.xml", $"<mod code=\"{code}\"><name>{name}</name><author>Me</author><site>s</site></mod>");
        game.Files("Moves", $"Pandora_Engine/mod/{code}/patches/0_master.xml", $"""
            <patch>
              <Append path="#0106/variableNames"><hkcstring>{variable}</hkcstring></Append>
              <Append path="#0107/wordVariableValues"><hkobject><hkparam name="value">0</hkparam></hkobject></Append>
              <Append path="#0108/variableInfos"><hkobject><hkparam name="role"><hkobject><hkparam name="role">ROLE_DEFAULT</hkparam><hkparam name="flags">0</hkparam></hkobject></hkparam><hkparam name="type">VARIABLE_TYPE_BOOL</hkparam></hkobject></Append>
            </patch>
            """);
    }
}
