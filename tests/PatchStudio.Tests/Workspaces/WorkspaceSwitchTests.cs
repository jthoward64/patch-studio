// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Fakes;
using PatchStudio.ViewModels.Workspaces;
using PatchStudio.Views.Workspaces;
using Shouldly;

namespace PatchStudio.Tests.Workspaces;

/// <summary>The active layer picking what the main window shows.</summary>
public sealed class WorkspaceSwitchTests
{
    private static readonly RulesLayer Edits = new("1", "Edits", "esp");
    private static readonly RulesLayer Outfits = new("2", "Outfits", "outfits");

    [Fact]
    public void TheActiveLayersWorkspaceIsShownAndOnlyItsEditorWorksAndOnlyItsFocusIsFollowed()
    {
        var (outfits, records) = (new FakeWorkspace("outfits"), new FakeWorkspace(null));
        var workspaces = new WorkspaceSwitch([outfits, records]);
        var shown = new List<string?>();
        using var following = workspaces.Focuses.Subscribe(s => shown.Add(s?.Name));
        workspaces.Follow(Edits);
        records.Focus("Iron");
        outfits.Focus("Ignored");
        workspaces.Current.ShouldBeSameAs(records);

        workspaces.Follow(Outfits);
        workspaces.Current.ShouldBeSameAs(outfits);
        (outfits.EditorShown, records.EditorShown).ShouldBe((true, false));
        records.Focus("Steel");
        outfits.Focus("Robes");
        workspaces.IsEditorShown = false;
        workspaces.Follow(null);

        workspaces.Current.ShouldBeSameAs(records);
        (outfits.EditorShown, records.EditorShown).ShouldBe((false, false));
        shown.ShouldBe(["Iron", "Ignored", "Robes", "Steel"]);
    }

    [Fact]
    public void AWorkspaceWithNothingInFocusEmptiesTheSidePanelsAndOneForAnotherLayerOfItsTypeStaysAsItWas()
    {
        var (outfits, records) = (new FakeWorkspace("outfits"), new FakeWorkspace(null));
        var workspaces = new WorkspaceSwitch([outfits, records]);
        var shown = new List<string?>();
        using var following = workspaces.Focuses.Subscribe(s => shown.Add(s?.Name));
        records.Focus("Iron");

        workspaces.Follow(Outfits);
        workspaces.Follow(Outfits with { Id = "3" });

        shown.ShouldBe(["Iron", null]);
        outfits.Followed.ShouldBe(["2", "3"]);
        records.Followed.ShouldBeEmpty();
    }

    [Fact]
    public void OnlyTheWorkspaceNoLongerShownIsLeft()
    {
        var (outfits, records) = (new FakeWorkspace("outfits"), new FakeWorkspace(null));
        var workspaces = new WorkspaceSwitch([outfits, records]);

        workspaces.Follow(new RulesLayer("a", "A", "outfits"));
        workspaces.Follow(new RulesLayer("b", "B", "outfits"));
        (outfits.Left, records.Left).ShouldBe((0, 1));
        workspaces.Follow(null);

        (outfits.Left, records.Left).ShouldBe((1, 1));
    }

    [Fact]
    public async Task EveryWorkspaceMovesToTheModlistReadAgainShownOrNot()
    {
        var (outfits, records) = (new FakeWorkspace("outfits"), new FakeWorkspace(null));

        await new WorkspaceSwitch([outfits, records]).MoveAsync().ConfigureAwait(true);

        (outfits.Moves, records.Moves).ShouldBe((1, 1));
    }

    [Fact]
    public Task APanelShowsTheWorkspacesViewAndTheSameOneOnComingBack() => Headless.Run(() =>
    {
        var workspaces = new WorkspaceSwitch([new FakeWorkspace("outfits"), new FakeWorkspace(null)]);
        var panel = new WorkspaceView(workspaces, w => new TextBox { Text = ((FakeWorkspace)w!).Target });
        var window = new Window { Content = panel };
        window.Show();
        var records = panel.Child.ShouldBeOfType<TextBox>();
        records.Text = "typed";

        workspaces.Follow(Outfits);
        panel.Child.ShouldBeOfType<TextBox>().Text.ShouldBe("outfits");
        window.Content = null;
        workspaces.Follow(Edits);
        panel.Child.ShouldNotBeSameAs(records);
        window.Content = panel;

        panel.Child.ShouldBeSameAs(records);
        records.Text.ShouldBe("typed");
        window.Close();
        return Task.CompletedTask;
    });
}
