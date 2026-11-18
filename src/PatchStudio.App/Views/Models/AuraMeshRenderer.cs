// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using Aura3D.Avalonia;
using Aura3D.Core.Nodes;
using Aura3D.Core.Resources;
using Avalonia.Input;
using PatchStudio.Core.Assets;
using PatchStudio.ViewModels.Models;

namespace PatchStudio.Views.Models;

/// <summary>Draws shapes with Aura3D's Blinn-Phong pipeline, orbiting a camera around them by dragging and zooming by wheel.</summary>
internal sealed class AuraMeshRenderer : IMeshRenderer
{
    private readonly Aura3DView _view;
    private readonly List<Mesh> _meshes = [];
    private readonly DirectionalLight _light = new();
    private IReadOnlyList<RenderPart>? _pending;
    private bool _ready;
    private Vector3 _target;
    private float _distance = 100;
    private float _yaw = 30;
    private float _pitch = 10;
    private Avalonia.Point? _drag;

    public AuraMeshRenderer(Aura3DView view)
    {
        _view = view;
        _view.SceneInitialized += Initialized;
        _view.PointerPressed += Pressed;
        _view.PointerMoved += Moved;
        _view.PointerReleased += Released;
        _view.PointerWheelChanged += Wheel;
    }

    public void Show(IReadOnlyList<RenderPart> parts)
    {
        if (!_ready)
        {
            _pending = parts;
            return;
        }
        foreach (var mesh in _meshes)
        {
            _view.Remove(mesh);
        }
        _meshes.Clear();
        var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
        foreach (var part in parts)
        {
            // the games are z-up
            var mesh = new Mesh { Geometry = Geometry(part.Part), Material = Material(part), RotationDegrees = new Vector3(-90, 0, 0) };
            _view.AddNode(mesh);
            _meshes.Add(mesh);
            var positions = part.Part.Positions.Span;
            for (var i = 0; i + 2 < positions.Length; i += 3)
            {
                var p = new Vector3(positions[i], positions[i + 2], -positions[i + 1]);
                (min, max) = (Vector3.Min(min, p), Vector3.Max(max, p));
            }
        }
        if (_meshes.Count > 0)
        {
            _target = (min + max) / 2;
            _distance = Math.Max(1, (max - min).Length() * 0.75f);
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
        geometry.SetIndices([.. part.Indices.Span]);
        return geometry;
    }

    private static Material Material(RenderPart part)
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
            material.BaseColor = Texture(diffuse, gamma: true);
        }
        if (part.Normal is { } normal && part.Part.Normals.Length > 0 && part.Part.Uvs.Length > 0)
        {
            material.Normal = Texture(normal, gamma: false);
        }
        return material;
    }

    // Aura3D takes RGBA; the decoder gives BGRA
    private static Texture Texture(DdsImage image, bool gamma)
    {
        var rgba = image.Bgra.ToArray();
        for (var i = 0; i + 3 < rgba.Length; i += 4)
        {
            (rgba[i], rgba[i + 2]) = (rgba[i + 2], rgba[i]);
        }
        // Aura3D clamps by default; the games tile, and meshes such as vault suits map one side at u + 1
        return new Texture().SetLdrData(rgba, (uint)image.Width, (uint)image.Height).SetColorFormat(ColorFormat.RGBA).SetIsGammaSpace(gamma)
            .SetWrapS(TextureWrapMode.Repeat).SetWrapT(TextureWrapMode.Repeat);
    }

    private void Place()
    {
        var (yaw, pitch) = (_yaw * MathF.PI / 180, _pitch * MathF.PI / 180);
        var offset = new Vector3(MathF.Cos(pitch) * MathF.Sin(yaw), MathF.Sin(pitch), MathF.Cos(pitch) * MathF.Cos(yaw)) * _distance;
        if (!_ready)
        {
            return;
        }
        var camera = _view.MainCamera;
        camera.FarPlane = Math.Max(1000, _distance * 10);
        camera.Position = _target + offset;
        camera.LookAt(_target);
        // a headlight: lit wherever the camera looks from
        _light.RotationDegrees = camera.RotationDegrees;
        _view.RequestNextFrameRendering();
    }

    private void Pressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(_view).Properties.IsLeftButtonPressed)
        {
            _drag = e.GetPosition(_view);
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
        if (_drag is not { } from || !_ready)
        {
            return;
        }
        var to = e.GetPosition(_view);
        _yaw -= (float)(to.X - from.X) * 0.5f;
        _pitch = Math.Clamp(_pitch + ((float)(to.Y - from.Y) * 0.5f), -85, 85);
        _drag = to;
        Place();
    }

    private void Wheel(object? sender, PointerWheelEventArgs e)
    {
        if (!_ready)
        {
            return;
        }
        _distance = Math.Max(1, _distance * (e.Delta.Y > 0 ? 0.9f : 1.1f));
        Place();
    }
}
