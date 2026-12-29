// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

#include "BuildSkyrimLod.h"
#include "SkyrimFiles.h"

#include "Build.h"
#include "Gpu.h"
#include "util/Files.h"

#include <cstdio>
#include <exception>
#include <span>

using namespace lodlite;

namespace {
lod::BuildOptions OptionsOf(const patchstudio_skyrim_lod_settings& settings, int32_t worldCount, const char* const* worlds) {
	lod::BuildOptions options;
	options.worlds.assign(worlds, worlds + worldCount);
	options.terrain = settings.terrain;
	options.terrainVertexColors = settings.vertexColors;
	options.trees = settings.trees;
	options.treeSize = settings.treeSize;
	options.autoLod = settings.generated;
	options.atlas = settings.atlas;
	options.texGen = settings.stitched;
	options.mapLod32 = settings.map;
	options.seasons = settings.seasons;
	options.largeRefs = settings.largeRefs ? lod::LargeRefMode::Ring : lod::LargeRefMode::Engine;
	return options;
}

bool HasGraphics() {
	try {
		return render::Gpu::create() != nullptr;
	}
	catch (const std::exception&) {
		return false;
	}
}
}

int patchstudio_build_skyrim_lod(int32_t pluginCount,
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
								 int32_t problemSize) {
	const auto say = [](const char* kind, const std::string& text) {
		std::printf("%s\t%s\n", kind, text.c_str());
		std::fflush(stdout);
	};
	try {
		if (!HasGraphics())
			return 2;
		SkyrimFiles data({mods, mods + modCount});
		for (const auto& file : std::span(files, static_cast<size_t>(fileCount)))
			data.AddLoose(file.path, u8path(file.real), file.written, file.mod);
		for (const auto& file : std::span(archives, static_cast<size_t>(archiveCount)))
			if (!data.AddArchive(u8path(file.real), file.mod))
				say("said", "note: archive " + pathU8(u8path(file.real).filename()) + " cannot be read");
		std::vector<std::pair<std::string, std::filesystem::path>> order;
		for (const auto& plugin : std::span(plugins, static_cast<size_t>(pluginCount)))
			order.emplace_back(plugin.path, u8path(plugin.real));

		const auto result = lod::buildLod({data, std::move(order), {}, groundDiffuse, groundNormal, u8path(output), u8path(trees)}, OptionsOf(*settings, worldCount, worlds),
										  {[&](const std::string& text) { say("said", text); }, [&](const std::string& world) { say("world", world); }});
		if (result.notFound.size() == result.worlds.size()) {
			std::snprintf(problem, static_cast<size_t>(problemSize), "no world to make it for");
			return 1;
		}

		auto looked = data.LookedAt();
		for (const auto& path : result.inputFiles)
			looked.insert(vfs::normalizePath(path));
		for (const auto& path : looked)
			told(to, PATCHSTUDIO_LOD_FILE, path.c_str());
		for (const auto& path : data.Listed())
			told(to, PATCHSTUDIO_LOD_FOLDER, path.c_str());
		for (const auto& plugin : result.problems)
			told(to, PATCHSTUDIO_LOD_UNREAD, plugin.c_str());
		for (const auto& tree : result.failedTrees)
			told(to, PATCHSTUDIO_LOD_UNDRAWN, tree.c_str());
		*built = static_cast<int32_t>(result.built);
		return 0;
	}
	catch (const std::exception& e) {
		std::snprintf(problem, static_cast<size_t>(problemSize), "%s", e.what());
		return 1;
	}
}
