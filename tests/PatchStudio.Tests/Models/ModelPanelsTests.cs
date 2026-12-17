// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tests.Fakes;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Workspaces;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests.Models;

/// <summary>Model, mesh and texture panels by ID, each showing the focused subject unless pinned.</summary>
public sealed class ModelPanelsTests
{
    [Fact]
    public void UnpinnedPanelsFollowTheFocusAPinnedOneKeepsItsSubjectUntilUnpinned()
    {
        using var panels = new ModelPanels(new Dictionary<string, Func<ISubjectPanel>> { ["Mesh3D"] = () => new FakePanel() });
        var first = (FakePanel)panels.For("Mesh3D")!;
        panels.Focus(new FakeSubject("Iron"));
        var copy = (FakePanel)panels.For(panels.NextId("Mesh3D"))!;
        panels.NextId("Mesh3D").ShouldBe("Mesh3D:3");
        copy.Shown.ShouldBe(["Iron"]);

        copy.IsPinned = true;
        panels.Focus(new FakeSubject("Steel"));
        panels.Focus(new FakeSubject("Glass"));
        copy.IsPinned = false;

        first.Shown.ShouldBe(["Iron", "Steel", "Glass"]);
        copy.Shown.ShouldBe(["Iron", "Glass"]);
        panels.For("Mesh3D:2").ShouldBeSameAs(copy);
        panels.For("Rocket").ShouldBeNull();
        panels.Release("Mesh3D:2");
        copy.Disposed.ShouldBeTrue();
        panels.NextId("Mesh3D").ShouldBe("Mesh3D:2");
    }

    [Fact]
    public void WithNothingInFocusUnpinnedPanelsEmptyAndOnlyWhatAPinnedOneShowsMovesToTheModlistReadAgain()
    {
        using var panels = new ModelPanels(new Dictionary<string, Func<ISubjectPanel>> { ["Mesh3D"] = () => new FakePanel() });
        var (following, pinned) = ((FakePanel)panels.For("Mesh3D")!, (FakePanel)panels.For("Mesh3D:2")!);
        panels.Focus(new FakeSubject("Iron"));
        pinned.IsPinned = true;

        panels.Focus(null);

        panels.Showing.Select(s => s.Name).ShouldBe(["Iron"]);
        panels.Move(new Dictionary<object, ISubject> { ["Iron"] = new FakeSubject("Iron again") });
        following.Shown.ShouldBe(["Iron", "nothing"]);
        pinned.Shown.ShouldBe(["Iron", "moved Iron again"]);
    }

    private sealed class FakePanel : ReactiveObject, ISubjectPanel
    {
        public List<string> Shown { get; } = [];

        public bool Disposed { get; private set; }

        public bool IsShown { get; set; }

        public bool IsPinned
        {
            get;
            set => this.RaiseAndSetIfChanged(ref field, value);
        }

        public void Show(ISubject? subject) => Shown.Add(subject?.Name ?? "nothing");

        public void Move(ISubject? shown) => Shown.Add($"moved {shown?.Name}");

        public void Dispose() => Disposed = true;
    }
}
