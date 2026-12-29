// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

#pragma once

#include "vfs/AssetSource.h"
#include "vfs/Ba2.h"

#include <filesystem>
#include <map>
#include <mutex>
#include <set>
#include <unordered_map>
#include <unordered_set>

// The data folder as it was given, remembering what was looked at. Loose files win over archives, as in the game.
class GivenFiles : public lodlite::vfs::AssetSource {
public:
	// written: 0 to take that of the file
	void AddLoose(std::string_view path, std::filesystem::path real, int64_t written);
	// Over those added before; false when it cannot be read.
	bool AddArchive(const std::filesystem::path& path);

	std::optional<std::vector<uint8_t>> read(std::string_view path) const override;
	std::string origin(std::string_view path) const override;
	void listFiles(std::string_view folder, const std::function<void(const std::string&)>& fn) const override;
	uint64_t stamp(std::string_view path) const override;
	uint64_t fingerprint(const std::vector<std::string>& folders, const std::vector<std::string>& except) const override;

	// As they were asked for, lower case with backslashes.
	std::set<std::string> LookedAt() const;
	std::set<std::string> Listed() const;

private:
	struct Loose {
		std::filesystem::path real;
		int64_t written;
	};
	struct Archive {
		lodlite::vfs::Ba2 files;
		uint64_t stamp;
	};

	std::string Look(std::string_view path) const;

	std::unordered_map<std::string, Loose> loose;
	std::vector<Archive> archives;
	std::unordered_map<std::string, uint32_t> archived;
	mutable std::mutex looking;
	mutable std::unordered_set<std::string> lookedAt, listed;
};
