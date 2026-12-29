// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

#pragma once

#include <cstdint>

#ifdef _WIN32
	#define PATCHSTUDIO_API __declspec(dllexport)
#else
	#define PATCHSTUDIO_API __attribute__((visibility("default")))
#endif

// What EasyLODF4 makes and how, in its own units; flags are 0 or 1.
struct patchstudio_lod_settings {
	int32_t terrain;
	int32_t objects;
	int32_t generated;    // models for large objects without one for far away
	int32_t detail;       // of those models: 0 normal to 3 maximum
	int32_t textureSize;  // the largest a texture is kept at in the shared sheet, 0 for no sheet
	int32_t grass;
	float grassSpacing;
	float grassFullness;
	float grassHeight;
	int32_t grassCarpet;
	int32_t grassDebris;
	int32_t settlements;
};

constexpr int32_t PATCHSTUDIO_LOD_FILE = 0;
constexpr int32_t PATCHSTUDIO_LOD_FOLDER = 1;
constexpr int32_t PATCHSTUDIO_LOD_SKIPPED = 2;
constexpr int32_t PATCHSTUDIO_LOD_MISSING = 3;

// Told of a file or folder looked at, by data path, there or not, of a world with terrain tiles left out as no texture is
// installed for them, or of a texture that is not installed, whose parts of objects are left out; the text is good only
// until it returns.
//
// tiles, of:  how many tiles were left out, and of how many
extern "C" typedef void (*patchstudio_lod_told)(void* to, int32_t kind, const char* text, int32_t tiles, int32_t of);

struct patchstudio_lod_made {
	int32_t terrainTiles;
	int32_t objectTiles;
	int32_t written;
	int32_t kept;
	int32_t removed;
};

// Makes Fallout 4's LOD into a folder, doing again only what changed since the last time it made it there. All text is
// UTF-8. What it says is on the standard output: "world\t<editor ID>" as each begins, "said\t<text>" for the user,
// other lines are details.
//
// plugins, pluginFiles:   the plugins' names in load order, and where they are
// paths, real, written:   the loose files by data path, where they are, and when they were written, 0 to take that of the file
// archives:               where the archives are, lowest priority first
// output:                 the folder to write into, as if it were the data folder; always the same one for the same cache.
//                         Any other meshes and textures there are taken for an earlier run's, and removed
// cache:                  the folder with what the last build is remembered by
// save:                   the save whose state and settlements to follow; null for none
// worlds:                 the editor IDs of the worlds to make it for; none for all
// told, to:               called before this returns
// problem:                takes why it failed
//
// Returns 0 when it was made.
extern "C" PATCHSTUDIO_API int patchstudio_build_lod(int32_t pluginCount,
													 const char* const* plugins,
													 const char* const* pluginFiles,
													 int32_t fileCount,
													 const char* const* paths,
													 const char* const* real,
													 const int64_t* written,
													 int32_t archiveCount,
													 const char* const* archives,
													 const char* output,
													 const char* cache,
													 const char* save,
													 int32_t worldCount,
													 const char* const* worlds,
													 const patchstudio_lod_settings* settings,
													 patchstudio_lod_told told,
													 void* to,
													 patchstudio_lod_made* made,
													 char* problem,
													 int32_t problemSize);
