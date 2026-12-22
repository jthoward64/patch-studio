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
