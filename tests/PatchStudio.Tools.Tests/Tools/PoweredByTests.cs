// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.ViewModels.Tools;
using PatchStudio.Views.BodySlide;
using PatchStudio.Views.Controls;
using PatchStudio.Views.DynDolod;
using PatchStudio.Views.LipSync;
using PatchStudio.Views.Pandora;
using PatchStudio.Views.PgPatcher;
using PatchStudio.Views.Synthesis;
using PatchStudio.Views.VoiceSynth;
using Shouldly;

namespace PatchStudio.Tests.Tools;

public sealed class PoweredByTests
{
    [Fact]
    public Task EachToolsSettingsCreditItAndLinkToItsPage() => Headless.Run(() =>
    {
        (Func<Window> Open, ToolCredit Tool)[] settings =
        [
            (() => new Window { Content = new LayerOutfitsView() }, ToolCredit.BodySlide),
            (() => new LodWindow(), ToolCredit.DynDolod),
            (() => new TerrainWindow(), ToolCredit.XLodGen),
            (() => new GrassWindow(), ToolCredit.FasterNgio),
            (() => new LipWindow(), ToolCredit.LipGenerator),
            (() => new SynthWindow(), ToolCredit.XVaSynth),
            (() => new PandoraWindow(), ToolCredit.Pandora),
            (() => new PgPatcherWindow(), ToolCredit.PgPatcher),
            (() => new SynthesisSettingsWindow(), ToolCredit.Synthesis),
        ];
        foreach (var (open, tool) in settings)
        {
            var window = open();
            window.Show();
            var note = window.GetVisualDescendants().OfType<PoweredBy>().Single();
            note.IsEffectivelyVisible.ShouldBeTrue(tool.Name);
            note.Bounds.Height.ShouldBeGreaterThan(0, tool.Name);
            note.GetVisualDescendants().OfType<TextBlock>().Single().Text.ShouldBe(tool.Text);
            note.NavigateUri.ShouldBe(tool.Page);
            tool.Text.ShouldContain(tool.Name);
            tool.Text.ShouldContain(tool.Authors);
            window.Close();
        }
        return Task.CompletedTask;
    });
}
