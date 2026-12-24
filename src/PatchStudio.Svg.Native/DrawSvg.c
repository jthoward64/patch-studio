/* SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev> */
/* SPDX-License-Identifier: GPL-3.0-only */
#include "DrawSvg.h"

#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#define NANOSVG_IMPLEMENTATION
#define NANOSVG_ALL_COLOR_KEYWORDS
#include "nanosvg.h"
#define NANOSVGRAST_IMPLEMENTATION
#include "nanosvgrast.h"

/* in pixels drawn; past the first a point is far outside any picture, and the second bounds all outlines and dashes together */
static const float FARTHEST = 10000;
static const float MOST_WORK = 1000000;

/* NanoSVG walks outlines and dashes one by one, however many there are; not a number fails every comparison */
static int drawable(const NSVGimage* image, float scale)
{
	float work = 0;
	for (const NSVGshape* shape = image->shapes; shape; shape = shape->next) {
		float outline = 0, dashes = 0;
		for (const NSVGpath* path = shape->paths; path; path = path->next) {
			for (int i = 0; i < path->npts * 2; i++) {
				if (!(fabsf(path->pts[i]) * scale <= FARTHEST))
					return 0;
				if (i >= 2)
					outline += fabsf(path->pts[i] - path->pts[i - 2]) * scale;
			}
		}
		if (!(shape->strokeWidth * scale <= FARTHEST))
			return 0;
		for (int i = 0; i < shape->strokeDashCount; i++)
			dashes += shape->strokeDashArray[i] * scale;
		work += outline;
		if (shape->strokeDashCount > 0)
			work += outline / dashes * shape->strokeDashCount;
		if (!(work <= MOST_WORK))
			return 0;
	}
	return 1;
}

int patchstudio_draw_svg(char* text, int size, unsigned char* rgba, int* width, int* height)
{
	int failed = 1;
	NSVGimage* image = nsvgParse(text, "px", 96);
	NSVGrasterizer* rasterizer = nsvgCreateRasterizer();
	if (image && rasterizer && image->width > 0 && image->height > 0) {
		const float scale = (float)size / fmaxf(image->width, image->height);
		if (drawable(image, scale)) {
			/* Wheeler's older NanoSVG knows no paint-order */
			for (NSVGshape* shape = image->shapes; shape; shape = shape->next)
				shape->paintOrder = nsvg__encodePaintOrder(NSVG_PAINT_FILL, NSVG_PAINT_STROKE, NSVG_PAINT_MARKERS);
			*width = (int)fminf((float)size, fmaxf(1, roundf(image->width * scale)));
			*height = (int)fminf((float)size, fmaxf(1, roundf(image->height * scale)));
			nsvgRasterize(rasterizer, image, 0, 0, scale, rgba, *width, *height, *width * 4);
			failed = 0;
		}
	}
	nsvgDeleteRasterizer(rasterizer);
	nsvgDelete(image);
	return failed;
}
