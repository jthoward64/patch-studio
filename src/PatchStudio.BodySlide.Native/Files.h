// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

#pragma once

#include <string>
#include <vector>

// Files BodySlide finds under paths of their own for as long as this lives, from any thread.
class Files {
public:
	Files(int count, const char* const* paths, const char* const* real);
	~Files();
	Files(const Files&) = delete;
	Files& operator=(const Files&) = delete;

	// What BodySlide has to put before a path to get one of these.
	const std::string& Root() const { return root; }

	// Those anywhere under a folder that starts with a root, with its root, by path.
	static std::vector<std::string> Under(const std::string& folder);
	// Whether both are the same file, and there.
	static bool Same(const std::string& path, const std::string& other);

private:
	std::string id;
	std::string root;
};
