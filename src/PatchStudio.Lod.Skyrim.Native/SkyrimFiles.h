// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

#pragma once

#include "GivenFiles.h"

#include <string>
#include <vector>

// Also knows the copies a file wins over, and which mod each file and archive is from.
class SkyrimFiles : public GivenFiles {
public:
	// Of no mod: PatchStudio's own, over every mod, and the game's, below them all.
	static constexpr int32_t Own = -1, Game = -2;

	// mods: their names, highest priority first
	explicit SkyrimFiles(std::vector<std::string> mods) : mods(std::move(mods)) {}

	// The first added at a path is the one the game takes, later ones those it wins over.
	void AddLoose(std::string_view path, std::filesystem::path real, int64_t written, int32_t mod);
	bool AddArchive(const std::filesystem::path& path, int32_t mod);

	uint32_t priority(std::string_view path) const override;
	std::optional<Mod> mod(std::string_view path) const override;
	uint64_t copiesStamp(std::string_view path) const override;
	void forEachCopy(std::string_view path, const std::function<void(const std::vector<uint8_t>&)>& fn) const override;
	uint64_t fingerprint(const std::vector<std::string>& folders, const std::vector<std::string>& except) const override;
	uint64_t lodDiscoveryFingerprint() const override;

private:
	uint32_t RankOf(int32_t mod) const;
	uint64_t Print(const std::function<bool(const std::string&)>& counts) const;

	std::vector<std::string> mods;
	std::unordered_map<std::string, std::vector<Loose>> beaten;
	std::unordered_map<std::string, int32_t> looseMods;
	std::vector<int32_t> archiveMods;
};
