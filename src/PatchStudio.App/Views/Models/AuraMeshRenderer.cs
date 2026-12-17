// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using System.Runtime.InteropServices;
using Aura3D.Avalonia;
using Aura3D.Core.Nodes;
using Aura3D.Core.Resources;
using Avalonia.Input;
using PatchStudio.Core.Assets;
using PatchStudio.ViewModels.Models;

namespace PatchStudio.Views.Models;

/// <summary>Draws shapes with Aura3D's Blinn-Phong pipeline, orbiting a camera around them by dragging, panning it by middle or Shift dragging and zooming by wheel.</summary>
internal sealed class AuraMeshRenderer : IMeshRenderer
{
    private readonly Aura3DView _view;
    private readonly ShownParts<Mesh> _meshes;
    private readonly DirectionalLight _light = new();
    private IReadOnlyList<RenderPart>? _pending;
    private bool _ready;
    private Vector3 _centre;
    private float _distance = 100;
    private Orbit _orbit = new();
    private (Avalonia.Point At, bool Pan)? _drag;
    private int _showing;
    private bool _framed;

    // each image handed to Aura3D once, as color or as normals, for every part and model showing it; nodes taken out of the scene keep theirs
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<RgbaImage, Texture> _colors = [];
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<RgbaImage, Texture> _normals = [];

    public AuraMeshRenderer(Aura3DView view)
    {
        _view = view;
        _meshes = new ShownParts<Mesh>(Make, mesh => _view.AddNode(mesh), _view.Remove);
        _view.SceneInitialized += Initialized;
        _view.PointerPressed += Pressed;
        _view.PointerMoved += Moved;
        _view.PointerReleased += Released;
        _view.PointerWheelChanged += Wheel;
    }

    public Orbit Orbit
    {
        set
        {
            _orbit.PropertyChanged -= Turned;
            _orbit = value;
            _orbit.PropertyChanged += Turned;
            Place();
        }
    }

    public void Show(IReadOnlyList<RenderPart> parts, bool keepsView = false)
    {
        if (!_ready)
        {
            _pending = parts;
            return;
        }
        _ = ShowAsync(parts, ++_showing, keepsView);
    }

    // the meshes of parts not shown are made off the UI thread, and shown only if no other parts were asked for meanwhile
    private async Task ShowAsync(IReadOnlyList<RenderPart> parts, int showing, bool keepsView)
    {
        List<RenderPart> fresh = [.. parts.Where(p => !_meshes.Shows(p))];
        var made = fresh.Count == 0 ? null : await Task.Run(() =>
        {
            Dictionary<RenderPart, Queue<Mesh>> meshes = [with(ReferenceEqualityComparer.Instance)];
            foreach (var part in fresh)
            {
                if (!meshes.TryGetValue(part, out var queue))
                {
                    meshes[part] = queue = [];
                }
                queue.Enqueue(Make(part));
            }
            return meshes;
        }).ConfigureAwait(true);
        if (showing != _showing)
        {
            return;
        }
        _meshes.Show(parts, made);
        if (keepsView && _framed)
        {
            _view.RequestNextFrameRendering();
            return;
        }
        _framed = _meshes.Any;
        var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
        foreach (var part in parts)
        {
            var positions = part.Part.Positions.Span;
            for (var i = 0; i + 2 < positions.Length; i += 3)
            {
                var p = new Vector3(positions[i], positions[i + 2], -positions[i + 1]);
                (min, max) = (Vector3.Min(min, p), Vector3.Max(max, p));
            }
        }
        if (_meshes.Any)
        {
            _centre = (min + max) / 2;
            _distance = Math.Max(1, (max - min).Length() * 0.75f);
            _orbit.Zoom = 1;
            _orbit.Pan = Vector2.Zero;
            Place();
        }
    }

    private void Initialized(object? sender, InitializedRoutedEventArgs e)
    {
        _ready = true;
        _view.PipelineSettings.AmbientIntensity = 0.35f;
        _view.Scene!.Background = Aura3D.Core.Resources.Texture.CreateFromColor(System.Drawing.Color.FromArgb(255, 40, 41, 46));
        _view.AddNode(_light);
        Place();
        if (_pending is { } pending)
        {
            _pending = null;
            Show(pending);
        }
    }

    // the games are z-up
    private Mesh Make(RenderPart part) => new() { Geometry = Geometry(part.Part), Material = Material(part), RotationDegrees = new Vector3(-90, 0, 0) };

    private static Geometry Geometry(MeshPart part)
    {
        var geometry = new Geometry { PrimitiveType = PrimitiveType.Triangles };
        geometry.SetVertexAttribute(BuildInVertexAttribute.Position, 3, [.. part.Positions.Span]);
        if (part.Normals.Length > 0)
        {
            geometry.SetVertexAttribute(BuildInVertexAttribute.Normal, 3, [.. part.Normals.Span]);
        }
        if (part.Uvs.Length > 0)
        {
            geometry.SetVertexAttribute(BuildInVertexAttribute.TexCoord_0, 2, [.. part.Uvs.Span]);
        }
        var (tangents, bitangents) = MeshTangents.Of(part);
        if (tangents.Length > 0)
        {
            geometry.SetVertexAttribute(BuildInVertexAttribute.Tangent, 3, [.. tangents]);
            // the games' normal maps point green down, OpenGL's up
            geometry.SetVertexAttribute(BuildInVertexAttribute.Bitangent, 3, [.. bitangents.Select(b => -b)]);
        }
        // Aura3D copies the indices, so an array behind them is handed over as it is
        geometry.SetIndices(MemoryMarshal.TryGetArray(part.Indices, out var indices) ? indices : part.Indices.ToArray());
        return geometry;
    }

    private Material Material(RenderPart part)
    {
        var material = new Material
        {
            DoubleSided = true,
            BlendMode = part.Part.Shape.Alpha switch
            {
                { Test: true } => BlendMode.Masked,
                { Blend: true } => BlendMode.Translucent,
                _ => BlendMode.Opaque,
            },
        };
        if (part.Part.Shape.Alpha is { Test: true } test)
        {
            material.AlphaCutoff = test.Threshold / 255f;
        }
        if (part.Diffuse is { } diffuse)
        {
            material.BaseColor = _colors.GetValue(diffuse, image => Texture(image, gamma: true));
        }
        if (part.Normal is { } normal && part.Part.Normals.Length > 0 && part.Part.Uvs.Length > 0)
        {
            material.Normal = _normals.GetValue(normal, image => Texture(image, gamma: false));
        }
        return material;
    }

    private static Texture Texture(RgbaImage image, bool gamma) =>
        // Aura3D clamps by default; the games tile, and meshes such as vault suits map one side at u + 1
        new Texture().SetLdrData(image.Rgba.Span, (uint)image.Width, (uint)image.Height).SetColorFormat(ColorFormat.RGBA).SetIsGammaSpace(gamma)
            .SetWrapS(TextureWrapMode.Repeat).SetWrapT(TextureWrapMode.Repeat);

    private void Place()
    {
        if (!_ready)
        {
            return;
        }
        var (eye, target) = OrbitCamera.Place(_orbit, _centre, _distance);
        var camera = _view.MainCamera;
        camera.FarPlane = Math.Max(1000, _distance * _orbit.Zoom * 10);
        camera.Position = eye;
        camera.LookAt(target);
        // a headlight: lit wherever the camera looks from
        _light.RotationDegrees = camera.RotationDegrees;
        _view.RequestNextFrameRendering();
    }

    private void Pressed(object? sender, PointerPressedEventArgs e)
    {
        var buttons = e.GetCurrentPoint(_view).Properties;
        if (buttons.IsLeftButtonPressed || buttons.IsMiddleButtonPressed)
        {
            _drag = (e.GetPosition(_view), buttons.IsMiddleButtonPressed || e.KeyModifiers.HasFlag(KeyModifiers.Shift));
            e.Pointer.Capture(_view);
        }
    }

    private void Released(object? sender, PointerReleasedEventArgs e)
    {
        _drag = null;
        e.Pointer.Capture(null);
    }

    private void Moved(object? sender, PointerEventArgs e)
    {
        if (_drag is not { } drag || !_ready)
        {
            return;
        }
        var (from, to) = (drag.At, e.GetPosition(_view));
        _drag = (to, drag.Pan);
        if (drag.Pan)
        {
            _orbit.Pan = OrbitCamera.Pan(_orbit, new Vector2((float)(to.X - from.X), (float)(to.Y - from.Y)), (float)_view.Bounds.Height, _view.MainCamera.FieldOfView);
            return;
        }
        _orbit.Yaw -= (float)(to.X - from.X) * 0.5f;
        _orbit.Pitch = Math.Clamp(_orbit.Pitch + ((float)(to.Y - from.Y) * 0.5f), -85, 85);
    }

    private void Wheel(object? sender, PointerWheelEventArgs e)
    {
        if (!_ready)
        {
            return;
        }
        _orbit.Zoom = Math.Max(1 / _distance, _orbit.Zoom * (e.Delta.Y > 0 ? 0.9f : 1.1f));
    }

    // the camera moved, here or in a linked view
    private void Turned(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => Place();
}
