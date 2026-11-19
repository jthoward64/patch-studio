// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;
using PatchStudio.ViewModels.Models;
using PatchStudio.Views.Models;
using Shouldly;

namespace PatchStudio.Tests.Models;

public sealed class ShownPartsTests
{
    [Fact]
    public void APartShownAgainKeepsItsNodeAndEveryNodeGoesBackInThePartsOrder()
    {
        var (body, cuirass, boots) = (Part("body"), Part("cuirass"), Part("boots"));
        var scene = new Scene();
        scene.Shown.Show([cuirass, body]);
        var bodyNode = scene.Drawn.Single(n => n.Part == body);

        scene.Shown.Show([boots, body]);

        scene.Made.Select(n => n.Part).ShouldBe([cuirass, body, boots]);
        scene.Drawn.Select(n => n.Part).ShouldBe([boots, body]);
        scene.Drawn[1].ShouldBeSameAs(bodyNode);
    }

    [Fact]
    public void AnEqualPartThatIsAnotherObjectIsMadeAnew()
    {
        var body = Part("body");
        var scene = new Scene();
        scene.Shown.Show([body]);

        scene.Shown.Show([body with { }]);

        scene.Made.Count.ShouldBe(2);
        scene.Drawn.ShouldHaveSingleItem().ShouldBeSameAs(scene.Made[1]);
    }

    [Fact]
    public void APartGivenTwiceIsDrawnTwiceAndKeepsBothNodes()
    {
        var body = Part("body");
        var scene = new Scene();
        scene.Shown.Show([body, body]);
        var first = scene.Drawn.ToList();

        scene.Shown.Show([body, body]);

        scene.Made.Count.ShouldBe(2);
        scene.Drawn.ShouldBe(first, ignoreOrder: true);
        scene.Shown.Any.ShouldBeTrue();
    }

    [Fact]
    public void ShowingNothingEmptiesTheSceneAndAPartShownOnlyBeforeThatIsMadeAnew()
    {
        var body = Part("body");
        var scene = new Scene();
        scene.Shown.Show([body]);
        scene.Shown.Show([]);

        scene.Drawn.ShouldBeEmpty();
        scene.Shown.Any.ShouldBeFalse();
        scene.Shown.Show([body]);
        scene.Made.Count.ShouldBe(2);
    }

    private static RenderPart Part(string name) => new(new MeshPart(name, new float[] { 0, 0, 0 }, default, default, new uint[] { 0 }, new NifShape(name, [], null)), null, null);

    private sealed class Node(RenderPart part)
    {
        public RenderPart Part => part;
    }

    private sealed class Scene
    {
        public Scene() => Shown = new ShownParts<Node>(
            part =>
            {
                var node = new Node(part);
                Made.Add(node);
                return node;
            },
            Drawn.Add,
            node => Drawn.Remove(node).ShouldBeTrue());

        public ShownParts<Node> Shown { get; }

        public List<Node> Made { get; } = [];

        public List<Node> Drawn { get; } = [];
    }
}
