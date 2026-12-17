// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.ViewModels.Models;
using Shouldly;

namespace PatchStudio.Tests.Models;

public sealed class OrbitCameraTests
{
    private static readonly Vector3 Centre = new(3, 40, -7);

    [Fact]
    public void AnUntouchedCameraSeesABodysFront()
    {
        // the games' bodies face +y, which is -z once z-up is turned to y-up
        var (eye, target) = OrbitCamera.Place(new Orbit(), Centre, 100);

        eye.Z.ShouldBeLessThan(target.Z);
    }

    [Fact]
    public void UnpannedItLooksAtTheCentreFromTheZoomedDistanceAlongYawAndPitch()
    {
        var (eye, target) = OrbitCamera.Place(new Orbit { Yaw = 90, Pitch = 0, Zoom = 0.5f }, Centre, 100);

        target.ShouldBe(Centre);
        Near(eye, Centre + new Vector3(50, 0, 0));
    }

    [Fact]
    public void PanMovesWhatItLooksAtAlongTheViewsRightAndUpByTheFramingDistance()
    {
        var orbit = new Orbit { Yaw = 0, Pitch = 0, Zoom = 2, Pan = new(0.5f, -0.25f) };

        var (eye, target) = OrbitCamera.Place(orbit, Centre, 100);

        Near(target, Centre + new Vector3(50, -25, 0));
        Near(eye, target + new Vector3(0, 0, 200));
    }

    [Theory]
    [InlineData(30, 10, 1, 40, -25)]
    [InlineData(-135, 70, 0.3f, -12, 33)]
    [InlineData(200, -60, 4, 5, 5)]
    public void DraggingToPanKeepsThePointLookedAtUnderThePointer(float yaw, float pitch, float zoom, float dx, float dy)
    {
        const float width = 640, height = 480, fieldOfView = 75, distance = 80;
        var orbit = new Orbit { Yaw = yaw, Pitch = pitch, Zoom = zoom, Pan = new(0.1f, 0.2f) };
        var (_, looked) = OrbitCamera.Place(orbit, Centre, distance);
        var before = Screen(orbit, looked);

        orbit.Pan = OrbitCamera.Pan(orbit, new Vector2(dx, dy), height, fieldOfView);
        var after = Screen(orbit, looked);

        (after - before).X.ShouldBe(dx, 0.01f);
        (after - before).Y.ShouldBe(dy, 0.01f);

        // as Aura3D projects: a y-up look-at view and a vertical field of view in degrees, y down on screen
        static Vector2 Screen(Orbit orbit, Vector3 point)
        {
            var (eye, target) = OrbitCamera.Place(orbit, Centre, distance);
            var clip = Vector4.Transform(new Vector4(point, 1), Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(fieldOfView * MathF.PI / 180, width / height, 0.1f, 10000));
            return new Vector2(((clip.X / clip.W) + 1) * 0.5f * width, (1 - (clip.Y / clip.W)) * 0.5f * height);
        }
    }

    private static void Near(Vector3 actual, Vector3 expected) => Vector3.Distance(actual, expected).ShouldBeLessThan(0.001f, $"{actual} vs {expected}");
}
