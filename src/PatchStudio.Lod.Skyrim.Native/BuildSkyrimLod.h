// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

#pragma once

#include <cstdint>

#ifdef _WIN32
	#define PATCHSTUDIO_API __declspec(dllexport)
#else
	#define PATCHSTUDIO_API __attribute__((visibility("default")))
#endif

// What lodlite makes and how; flags are 0 or 1.
struct patchstudio_skyrim_lod_settings {
	int32_t terrain;
	int32_t vertexColors;  // of the land, in the textures of terrain
	int32_t trees;
	int32_t treeSize;   // pixels along a tree's largest side
	int32_t generated;  // models for objects without one for far away
	int32_t atlas;      // objects share texture sheets
	int32_t stitched;   // textures for far away put together from the full ones
	int32_t map;        // the level only 3D maps show
	int32_t seasons;    // for each season, when Seasons of Skyrim is installed
	int32_t largeRefs;  // large references shown by lodlite's game plugin, not the game
};

constexpr int32_t PATCHSTUDIO_LOD_FILE = 0;
constexpr int32_t PATCHSTUDIO_LOD_FOLDER = 1;
constexpr int32_t PATCHSTUDIO_LOD_UNREAD = 2;
constexpr int32_t PATCHSTUDIO_LOD_UNDRAWN = 3;

// Told of a file or folder looked at, by data path, there or not, of a plugin that could not be read, or of a tree
// that could not be drawn; the text is good only until it returns.
extern "C" typedef void (*patchstudio_skyrim_lod_told)(void* to, int32_t kind, const char* text);

// A file: where it is, when it was written, 0 to take that of the file, and the mod it is from: a place in the list of
// mods, -1 for none but over them all, -2 for the game.
struct patchstudio_skyrim_lod_file {
	const char* path;
	const char* real;
	int64_t written;
	int32_t mod;
};

// Makes Skyrim's LOD into a folder, doing again only what changed since the last time it made it there. All text is
// UTF-8. What it says is on the standard output: "world\t<editor ID>" as each begins, "said\t<text>" for the user.
//
// plugins:      the plugins in load order, by name and where they are
// files:        the loose files by data path, plugins among them; of several at one path the first is the one the game
//               takes and the others are those it wins over
// archives:     where the archives are, lowest priority first, and their mods; path is not read
// mods:         the names of the mods, highest priority first
// ground:       the INI settings of the default land texture and its normal map, or empty
// output:       the folder to write into, as if it were the data folder; what is remembered of a build is there too, in lodlite
// trees:        the folder drawn trees are kept in, for any output
// worlds:       the editor IDs of the worlds to make it for; none for all
// told, to:     called before this returns
// built:        takes how many worlds were not up to date
// problem:      takes why it failed
//
// Returns 0 when it was made, 2 when there is no graphics card to draw with, 1 when it failed otherwise.
extern "C" PATCHSTUDIO_API int patchstudio_build_skyrim_lod(int32_t pluginCount,
															const patchstudio_skyrim_lod_file* plugins,
															int32_t fileCount,
															const patchstudio_skyrim_lod_file* files,
															int32_t archiveCount,
															const patchstudio_skyrim_lod_file* archives,
															int32_t modCount,
															const char* const* mods,
															const char* groundDiffuse,
															const char* groundNormal,
															const char* output,
															const char* trees,
															int32_t worldCount,
															const char* const* worlds,
															const patchstudio_skyrim_lod_settings* settings,
															patchstudio_skyrim_lod_told told,
															void* to,
															int32_t* built,
															char* problem,
															int32_t problemSize);
