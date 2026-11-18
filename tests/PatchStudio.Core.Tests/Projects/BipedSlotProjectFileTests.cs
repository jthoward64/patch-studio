// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

public sealed class BipedSlotProjectFileTests
{
    [Fact]
    public void RoundTripsSlotsAddedAndRemoved()
    {
        using var tree = new TempTree();
        var path = tree.Path("Slots" + ProjectFile.Extension);
        var cuirass = FormKey.Factory("000801:Base.esm");
        ProjectAction[] actions = [new AddManualEdit(new Edit(cuirass, new AddBipedSlot(52))), new AddManualEdit(new Edit(cuirass, new RemoveBipedSlot(32)))];

        ProjectFile.Save(path, new Project(Guid.Empty, actions));

        ProjectFile.Load(path).Project.Actions.ShouldBe(actions);
    }
}
