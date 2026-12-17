// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.MeshShape;

/// <summary>The scene a tracer thread holds on its device, so casts against the same geometry or body upload them once; an upload that fails leaves nothing held.</summary>
internal sealed class HeldScene
{
    private TraceGeometry? _geometry;
    private FlatMesh? _bodyMesh;
    private TraceMesh _body;
    private TraceScene _scene;

    /// <param name="geometry">What to cast against.</param>
    /// <param name="uploadBody">Puts a body's mesh on the device.</param>
    /// <param name="upload">Puts the rest of the geometry on the device, with the body already there.</param>
    public TraceScene For(TraceGeometry geometry, Func<FlatMesh, TraceMesh> uploadBody, Func<TraceGeometry, TraceMesh, TraceScene> upload)
    {
        if (ReferenceEquals(_geometry, geometry))
        {
            return _scene;
        }
        // forgotten first, as a failed upload may already have freed or overwritten what was held
        _geometry = null;
        if (!ReferenceEquals(_bodyMesh, geometry.Body))
        {
            _bodyMesh = null;
            _body = uploadBody(geometry.Body);
            _bodyMesh = geometry.Body;
        }
        _scene = upload(geometry, _body);
        _geometry = geometry;
        return _scene;
    }
}
