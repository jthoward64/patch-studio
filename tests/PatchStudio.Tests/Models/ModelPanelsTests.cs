// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Models;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests.Models;

/// <summary>Model, mesh and texture panels by ID, each showing the focused record unless pinned.</summary>
public sealed class ModelPanelsTests
{
    private static readonly RecordKind Armor = new(typeof(IArmorGetter), "Armor", "ARMO");

    [Fact]
    public void UnpinnedPanelsFollowTheFocusAPinnedOneKeepsItsRecordUntilUnpinned()
    {
        using var panels = new ModelPanels(new Dictionary<string, Func<IRecordPanel>> { ["Mesh3D"] = () => new FakePanel() });
        var first = (FakePanel)panels.For("Mesh3D")!;
        panels.Focus(Armor, Record("Iron"));
        var copy = (FakePanel)panels.For(panels.NextId("Mesh3D"))!;
        panels.NextId("Mesh3D").ShouldBe("Mesh3D:3");
        copy.Shown.ShouldBe(["Iron"]);

        copy.IsPinned = true;
        panels.Focus(Armor, Record("Steel"));
        panels.Focus(Armor, Record("Glass"));
        copy.IsPinned = false;

        first.Shown.ShouldBe(["Iron", "Steel", "Glass"]);
        copy.Shown.ShouldBe(["Iron", "Glass"]);
        panels.For("Mesh3D:2").ShouldBeSameAs(copy);
        panels.For("Rocket").ShouldBeNull();
        panels.Release("Mesh3D:2");
        copy.Disposed.ShouldBeTrue();
        panels.NextId("Mesh3D").ShouldBe("Mesh3D:2");
    }

    private static RecordSummary Record(string editorId) => new(new FormKey(ModKey.FromFileName("Armory.esp"), (uint)editorId.Length), editorId, null, []);

    private sealed class FakePanel : ReactiveObject, IRecordPanel
    {
        public List<string> Shown { get; } = [];

        public bool Disposed { get; private set; }

        public bool IsShown { get; set; }

        public bool IsPinned
        {
            get;
            set => this.RaiseAndSetIfChanged(ref field, value);
        }

        public void Show(RecordKind kind, RecordSummary record) => Shown.Add(record.EditorId!);

        public void Move((RecordKind Kind, RecordSummary Record)? shown) => Moved.Add(shown?.Record);

        public List<RecordSummary?> Moved { get; } = [];

        public void Dispose() => Disposed = true;
    }
}
