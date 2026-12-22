// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

// In place of BodySlide's own src/utils/PlatformUtil.cpp.

#include "Files.h"

#include "utils/PlatformUtil.h"

#include <algorithm>
#include <cerrno>
#include <cstdio>
#include <filesystem>
#include <mutex>
#include <shared_mutex>
#include <unordered_map>
#include <vector>

namespace {
// no path of the system has it
constexpr char Mark = '\x1f';

// absolute, as BodySlide puts the project path before any other
#ifdef _WINDOWS
constexpr const char* Start = "C:\\";
#else
constexpr const char* Start = "/";
#endif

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

// what is between the marks, and where what follows them starts; 0 for a path of the system
size_t Split(const std::string& path, std::string& id) {
	const size_t start = path.find(Mark);
	if (start == std::string::npos)
		return 0;
	const size_t end = path.find(Mark, start + 1);
	if (end == std::string::npos)
		return 0;
	id = path.substr(start + 1, end - start - 1);
	return end + 1;
}

// empty when there is no such file
std::string Real(const std::string& path) {
	std::string id;
	const size_t end = Split(path, id);
	if (end == 0)
		return path;
	std::shared_lock<std::shared_mutex> reading(lock);
	const auto files = known.find(id);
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
	id = std::to_string(++last);
	root = Start + (Mark + id) + Mark + "/";
	known[id] = std::move(files);
}

Files::~Files() {
	std::unique_lock<std::shared_mutex> writing(lock);
	known.erase(id);
}

std::vector<std::string> Files::Under(const std::string& folder) {
	std::string id;
	const size_t end = Split(folder, id);
	std::vector<std::string> found;
	if (end == 0)
		return found;
	const std::string start = Plain(folder.substr(end)) + "/";
	std::shared_lock<std::shared_mutex> reading(lock);
	const auto files = known.find(id);
	if (files == known.end())
		return found;
	for (auto& file : files->second)
		if (file.first.compare(0, start.size(), start) == 0)
			found.push_back(folder.substr(0, end) + "/" + file.first);
	std::sort(found.begin(), found.end());
	return found;
}

bool Files::Same(const std::string& path, const std::string& other) {
	const std::string real = Real(path);
	return !real.empty() && real == Real(other);
}

#ifndef _WINDOWS
// BodySlide opens slider set files with fopen, which the linker takes here
extern "C" {
FILE* __real_fopen(const char* path, const char* mode);
FILE* __wrap_fopen(const char* path, const char* mode);
FILE* __wrap_fopen64(const char* path, const char* mode);

FILE* __wrap_fopen(const char* path, const char* mode) {
	const std::string real = Real(path);
	if (real.empty()) {
		errno = ENOENT;
		return nullptr;
	}
	return __real_fopen(real.c_str(), mode);
}

FILE* __wrap_fopen64(const char* path, const char* mode) {
	return __wrap_fopen(path, mode);
}
}
#endif

namespace PlatformUtil {
#ifdef _WINDOWS
std::string WideToMultiByteACP(const std::wstring& text) {
	const int size = WideCharToMultiByte(CP_ACP, 0, text.data(), static_cast<int>(text.size()), nullptr, 0, nullptr, nullptr);
	std::string result(size, 0);
	WideCharToMultiByte(CP_ACP, 0, text.data(), static_cast<int>(text.size()), result.data(), size, nullptr, nullptr);
	return result;
}

// of paths alone, before BodySlide opens a slider set file
std::wstring MultiByteToWideUTF8(const std::string& path) {
	const std::string text = Real(path);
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
