// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.MeshShape;

/// <summary>The rays a check casts around its aim.</summary>
public abstract record RayPattern;

/// <summary>Rays within a cone around the aim.</summary>
/// <param name="HalfAngle">Degrees from the aim to the cone's edge; 0 for a single ray along the aim.</param>
/// <param name="Count">How many rays.</param>
/// <param name="Ring">On the cone's surface only, evenly around; otherwise one along the aim and the rest spread evenly over the cone.</param>
public sealed record Cone(float HalfAngle = 0, int Count = 1, bool Ring = false) : RayPattern;

/// <summary>Rays fanning out either side of the aim in a plane through it.</summary>
/// <param name="Span">Degrees each fan reaches either side of the aim.</param>
/// <param name="Count">Rays in each fan, both edges included.</param>
/// <param name="Fans">How many fans, turned evenly about the aim: two cross as an X, three or four make a star.</param>
/// <param name="Roll">Degrees the first fan is turned about the aim; at 0 it spreads toward the body's left and right.</param>
public sealed record Fan(float Span, int Count, int Fans = 1, float Roll = 0) : RayPattern;
