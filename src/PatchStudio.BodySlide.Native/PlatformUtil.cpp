// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

// In place of BodySlide's own src/utils/PlatformUtil.cpp.

#include "Files.h"

#include "utils/PlatformUtil.h"

#include <filesystem>
#include <mutex>
#include <shared_mutex>
#include <vector>

namespace {
// no path of the system starts with it
constexpr char Mark = '\x1f';

using Paths = std::unordered_map<std::string, std::string>;

std::shared_mutex lock;
std::unordered_map<std::string, Paths> known;
uint64_t last = 0;

// in lower case, with forward slashes and no empty or relative parts
std::string Plain(const std::string& path) {
	std::vector<std::string> parts;
	std::string part;
	for (size_t i = 0; i <= path.size(); i++) {
		const char c = i < path.size() ? path[i] : '/';
		if (c != '/' && c != '\\') {
			part += c >= 'A' && c <= 'Z' ? static_cast<char>(c + ('a' - 'A')) : c;
			continue;
		}
		if (part == "..") {
			if (parts.empty())
				return {};
			parts.pop_back();
		}
		else if (!part.empty() && part != ".")
			parts.push_back(part);
		part.clear();
	}
	std::string plain;
	for (auto& p : parts)
		plain += (plain.empty() ? "" : "/") + p;
	return plain;
}

// empty when there is no such file
std::string Real(const std::string& path) {
	if (path.empty() || path[0] != Mark)
		return path;
	const size_t end = path.find(Mark, 1) + 1;
	std::shared_lock<std::shared_mutex> reading(lock);
	const auto files = known.find(path.substr(0, end));
	if (files == known.end())
		return {};
	const auto file = files->second.find(Plain(path.substr(end)));
	return file == files->second.end() ? std::string() : file->second;
}
} // namespace

Files::Files(int count, const char* const* paths, const char* const* real) {
	Paths files;
	for (int i = 0; i < count; i++)
		files[Plain(paths[i])] = real[i];
	std::unique_lock<std::shared_mutex> writing(lock);
	root = Mark + std::to_string(++last) + Mark;
	known[root] = std::move(files);
}

Files::~Files() {
	std::unique_lock<std::shared_mutex> writing(lock);
	known.erase(root);
}

namespace PlatformUtil {
#ifdef _WINDOWS
std::string WideToMultiByteACP(const std::wstring& text) {
	const int size = WideCharToMultiByte(CP_ACP, 0, text.data(), static_cast<int>(text.size()), nullptr, 0, nullptr, nullptr);
	std::string result(size, 0);
	WideCharToMultiByte(CP_ACP, 0, text.data(), static_cast<int>(text.size()), result.data(), size, nullptr, nullptr);
	return result;
}

std::wstring MultiByteToWideUTF8(const std::string& text) {
	const int size = MultiByteToWideChar(CP_UTF8, 0, text.data(), static_cast<int>(text.size()), nullptr, 0);
	std::wstring result(size, 0);
	MultiByteToWideChar(CP_UTF8, 0, text.data(), static_cast<int>(text.size()), result.data(), size);
	return result;
}

void OpenFileStream(std::fstream& file, const std::wstring& fileName, unsigned int mode) {
	file.open(fileName.c_str(), mode);
}

bool FileExists(const std::wstring& fileName) {
	std::error_code failed;
	return std::filesystem::is_regular_file(fileName, failed);
}
#endif

void OpenFileStream(std::fstream& file, const std::string& fileName, std::ios_base::openmode mode) {
	const std::string real = Real(fileName);
	if (real.empty()) {
		file.setstate(std::ios::failbit);
		return;
	}
	file.open(std::filesystem::u8path(real), mode);
}

bool FileExists(const std::string& fileName) {
	std::error_code failed;
	const std::string real = Real(fileName);
	return !real.empty() && std::filesystem::is_regular_file(std::filesystem::u8path(real), failed);
}
} // namespace PlatformUtil
