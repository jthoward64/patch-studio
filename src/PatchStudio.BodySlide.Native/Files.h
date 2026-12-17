// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

#pragma once

#include <string>
#include <unordered_map>

// Files BodySlide finds under paths of their own for as long as this lives, from any thread.
class Files {
public:
	Files(int count, const char* const* paths, const char* const* real);
	~Files();
	Files(const Files&) = delete;
	Files& operator=(const Files&) = delete;

	// What BodySlide has to put before a path to get one of these.
	const std::string& Root() const { return root; }

private:
	std::string root;
};
