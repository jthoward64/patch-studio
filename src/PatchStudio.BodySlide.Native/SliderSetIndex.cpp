// SPDX-FileCopyrightText: 2026 Caliente and ousnius
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/ousnius/BodySlide-and-Outfit-Studio 7efd4599e8d6aada81bb83fe0cc7aa19b9d3b796: src/components/SliderSetIndex.cpp

// In place of BodySlide's own, which looks through a folder of the disk; without what only its apps ask.

#include "Files.h"

#include "components/SliderSetIndex.h"

SliderSetIndex::SliderSetIndex(const std::string& inProjectPath) {
	Load(inProjectPath);
}

void SliderSetIndex::Load(const std::string& inProjectPath, const std::vector<std::string>&, const std::atomic<bool>*) {
	projectPath = inProjectPath;
	entries.clear();

	for (auto& fileName : Files::Under(projectPath + "/SliderSets")) {
		SliderSetFile file(fileName);
		if (file.fail())
			continue;

		std::vector<std::string> setNames;
		file.GetSetNamesUnsorted(setNames, false);
		for (auto& setName : setNames) {
			SliderSetIndexEntry entry;
			if (file.GetSet(setName, entry.set, true, "", false) != 0)
				continue;

			entry.fileName = fileName;
			entry.setName = setName;
			entry.set.SetBaseDataPath(projectPath + "/ShapeData");
			entries.push_back(std::move(entry));
		}
	}
}

const SliderSetIndexEntry* SliderSetIndex::Find(const std::string& setName) const {
	for (auto& entry : entries)
		if (entry.setName == setName)
			return &entry;

	return nullptr;
}

bool SliderSetIndex::SameFile(const std::string& fileName1, const std::string& fileName2) {
	return Files::Same(fileName1, fileName2);
}
