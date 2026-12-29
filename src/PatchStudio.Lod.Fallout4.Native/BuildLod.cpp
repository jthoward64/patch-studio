// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

#include "BuildLod.h"
#include "GivenFiles.h"

#include "Build.h"
#include "util/Files.h"
#include "util/Text.h"

#include <algorithm>
#include <cstdio>
#include <cstring>
#include <exception>

using namespace lodlite;
namespace fs = std::filesystem;

namespace {
fo4::ToolOptions OptionsOf(const patchstudio_lod_settings& settings, const char* save, int32_t worldCount, const char* const* worlds) {
	fo4::ToolOptions options;
	options.noTerrain = !settings.terrain;
	options.noObjects = !settings.objects;
	options.noGenerated = !settings.generated;
	options.lodDetail = settings.detail;
	options.atlasTile = static_cast<uint32_t>(settings.textureSize);
	options.noGrass = !settings.grass;
	options.grassSpacing = settings.grassSpacing;
	options.grassFullness = settings.grassFullness;
	options.grassHeight = settings.grassHeight;
	options.noCarpet = !settings.grassCarpet;
	options.grassDebris = settings.grassDebris;
	options.noSettlements = !settings.settlements;
	options.noSave = !save;
	if (save)
		options.save = u8path(save);
	for (int32_t i = 0; i < worldCount; i++)
		options.worlds.push_back(lower(worlds[i]));
	return options;
}
}

int patchstudio_build_lod(int32_t pluginCount,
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
						  int32_t problemSize) {
	const auto say = [](const char* kind, const std::string& text) {
		std::printf("%s\t%s\n", kind, text.c_str());
		std::fflush(stdout);
	};
	try {
		GivenFiles data;
		for (int32_t i = 0; i < fileCount; i++)
			data.AddLoose(paths[i], u8path(real[i]), written[i]);
		for (int32_t i = 0; i < archiveCount; i++)
			if (!data.AddArchive(u8path(archives[i])))
				say("said", "  note: archive " + pathU8(u8path(archives[i]).filename()) + " cannot be read");
		std::vector<std::pair<std::string, fs::path>> order;
		for (int32_t i = 0; i < pluginCount; i++)
			order.emplace_back(plugins[i], u8path(pluginFiles[i]));

		const auto options = OptionsOf(*settings, save, worldCount, worlds);
		const auto out = u8path(output);
		fo4::BuildCache last(u8path(cache), out, fo4::settingsDigest(options), false);
		if (!last.incremental())
			last.adoptAll();
		fo4::BuildHost host;
		host.say = [&](const std::string& text) { say("said", text); };
		host.world = [&](const std::string& world) { say("world", world); };
		host.log = stdout;
		host.write = [&](const std::string& path, std::span<const uint8_t> bytes) {
			auto below = path;
			std::ranges::replace(below, '\\', '/');
			writeFile(out / u8path(below), bytes);
			return true;
		};
		const auto result = fo4::build(data, order, options, last, host);
		const auto removed = last.finish();

		for (const auto& path : data.LookedAt())
			told(to, PATCHSTUDIO_LOD_FILE, path.c_str(), 0, 0);
		for (const auto& path : data.Listed())
			told(to, PATCHSTUDIO_LOD_FOLDER, path.c_str(), 0, 0);
		for (const auto& [world, tiles, of] : result.withoutTerrainTexture)
			told(to, PATCHSTUDIO_LOD_SKIPPED, world.c_str(), static_cast<int32_t>(tiles), static_cast<int32_t>(of));
		for (const auto& path : result.missingTextures)
			told(to, PATCHSTUDIO_LOD_MISSING, path.c_str(), 0, 0);
		*made = {static_cast<int32_t>(result.terrainTiles), static_cast<int32_t>(result.objectTiles), static_cast<int32_t>(last.writtenCount()),
				 static_cast<int32_t>(last.keptCount()), static_cast<int32_t>(removed)};
		std::fflush(stdout);
		return 0;
	}
	catch (const std::exception& e) {
		std::fflush(stdout);
		std::snprintf(problem, static_cast<size_t>(problemSize), "%s", e.what());
		return 1;
	}
}
