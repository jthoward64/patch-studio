// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

#pragma once

#include <cstdint>

#ifdef _WIN32
	#define PATCHSTUDIO_API __declspec(dllexport)
#else
	#define PATCHSTUDIO_API __attribute__((visibility("default")))
#endif

// Builds one outfit as BodySlide's batch build does; several may be built at once. All text is UTF-8.
//
// folder:       the path of BodySlide's folder as paths has it
// project:      the path of the outfit's .osp under SliderSets there
// outfit:       its name there
// fallout:      whether it is for Fallout 4, else for Skyrim Special Edition
// paths, real:  the files BodySlide may read, and where they are; any other is missing to it, base projects and add-ons too
// sliders, small, big: the preset, in percent, NaN for an end it does not set
// zaps, on:     the zaps the user chose
// output:       the real path of what to write, without weight or extension, in a folder that is there
// morphs:       where the game finds the morph file, under the data folder; null to build none
// problem:      takes why it failed
//
// Returns 0 when it was built.
extern "C" PATCHSTUDIO_API int patchstudio_build_outfit(const char* folder,
														const char* project,
														const char* outfit,
														int32_t fallout,
														int32_t fileCount,
														const char* const* paths,
														const char* const* real,
														int32_t sliderCount,
														const char* const* sliders,
														const float* small,
														const float* big,
														int32_t zapCount,
														const char* const* zaps,
														const uint8_t* on,
														const char* output,
														const char* morphs,
														char* problem,
														int32_t problemSize);

constexpr int32_t PATCHSTUDIO_SLIDER = 0;
constexpr int32_t PATCHSTUDIO_ZAP = 1;
constexpr int32_t PATCHSTUDIO_TOGGLE = 2;

// Told of a slider; the pointers are good only until it returns.
//
// kind:        one of the above
// inverted:    whether it applies the other way round
// small, big:  where it is unless told otherwise, in percent
// held, at:    the sliders and zaps a toggle holds while it is on, and where, in percent
extern "C" typedef void (*patchstudio_slider_told)(
	void* to, const char* name, int32_t kind, int32_t inverted, float small, float big, int32_t heldCount, const char* const* held, const float* at);

// Tells of the sliders an outfit is built with that a user can set, in order; the rest is as above.
//
// told, to:     called with each, before this returns
//
// Returns 0 when it could be read.
extern "C" PATCHSTUDIO_API int patchstudio_read_sliders(const char* folder,
														const char* project,
														const char* outfit,
														int32_t fileCount,
														const char* const* paths,
														const char* const* real,
														patchstudio_slider_told told,
														void* to,
														char* problem,
														int32_t problemSize);
