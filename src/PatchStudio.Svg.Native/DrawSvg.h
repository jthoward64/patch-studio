/* SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev> */
/* SPDX-License-Identifier: GPL-3.0-only */
#pragma once

#ifdef _WIN32
#define PATCHSTUDIO_API __declspec(dllexport)
#else
#define PATCHSTUDIO_API __attribute__((visibility("default")))
#endif

/*
 * Draws an SVG with NanoSVG as Wheeler does, its longer side `size` pixels.
 * text: UTF-8 ending in a zero, changed by the call
 * rgba: room for size * size pixels; filled with width * height, rows without gaps, alpha not multiplied in
 * Returns 0, or 1 for text that is no SVG with a size or that would take too long to draw.
 */
PATCHSTUDIO_API int patchstudio_draw_svg(char* text, int size, unsigned char* rgba, int* width, int* height);
