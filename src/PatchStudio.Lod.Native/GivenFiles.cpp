// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

#include "GivenFiles.h"

#include "util/Files.h"
#include "util/Hash.h"

#include <stdexcept>

using namespace lodlite;
namespace fs = std::filesystem;

uint64_t GivenFiles::StampOf(const fs::path& file, int64_t written, std::string_view name) {
	std::error_code error;
	const uint64_t size = fs::file_size(file, error);
	if (written == 0)
		written = static_cast<int64_t>(fs::last_write_time(file, error).time_since_epoch().count());
	// never 0, which means there is no such file
	return Fnv().str(name).add(size).add(written).h | 1;
}

void GivenFiles::AddLoose(std::string_view path, fs::path real, int64_t written) {
	loose.insert_or_assign(vfs::normalizePath(path), Loose{std::move(real), written});
}

bool GivenFiles::AddArchive(const fs::path& path) {
	auto opened = GameArchive::open(path);
	if (!opened)
		return false;
	const auto index = static_cast<uint32_t>(archives.size());
	opened->forEachName([&](const std::string& name) { archived[name] = index; });
	const auto stamp = StampOf(path, 0, opened->name());
	archives.push_back({std::move(*opened), stamp});
	return true;
}

std::string GivenFiles::Look(std::string_view path) const {
	auto name = vfs::normalizePath(path);
	const std::lock_guard lock(looking);
	lookedAt.insert(name);
	return name;
}

std::optional<std::vector<uint8_t>> GivenFiles::read(std::string_view path) const {
	const auto name = Look(path);
	if (const auto file = loose.find(name); file != loose.end()) {
		auto bytes = readBytes(file->second.real);
		if (!bytes)
			throw std::runtime_error("cannot read " + pathU8(file->second.real));
		return bytes;
	}
	if (const auto file = archived.find(name); file != archived.end())
		return archives[file->second].files.read(name);
	return std::nullopt;
}

std::string GivenFiles::origin(std::string_view path) const {
	const auto name = vfs::normalizePath(path);
	if (const auto file = loose.find(name); file != loose.end())
		return pathU8(file->second.real);
	const auto file = archived.find(name);
	return file == archived.end() ? "" : archives[file->second].files.name();
}

void GivenFiles::listFiles(std::string_view folder, const std::function<void(const std::string&)>& fn) const {
	auto prefix = vfs::normalizePath(folder);
	while (prefix.ends_with('\\'))
		prefix.pop_back();
	{
		const std::lock_guard lock(looking);
		listed.insert(prefix);
	}
	if (!prefix.empty())
		prefix += '\\';
	for (const auto& [name, file] : loose)
		if (name.starts_with(prefix))
			fn(name);
	for (const auto& [name, archive] : archived)
		if (name.starts_with(prefix) && !loose.contains(name))
			fn(name);
}

uint64_t GivenFiles::stamp(std::string_view path) const {
	const auto name = Look(path);
	if (const auto file = loose.find(name); file != loose.end())
		return StampOf(file->second.real, file->second.written, "");
	const auto file = archived.find(name);
	return file == archived.end() ? 0 : archives[file->second].stamp;
}

uint64_t GivenFiles::fingerprint(const std::vector<std::string>&, const std::vector<std::string>&) const {
	throw std::logic_error("no build takes a fingerprint");
}

std::set<std::string> GivenFiles::LookedAt() const {
	const std::lock_guard lock(looking);
	return {lookedAt.begin(), lookedAt.end()};
}

std::set<std::string> GivenFiles::Listed() const {
	const std::lock_guard lock(looking);
	return {listed.begin(), listed.end()};
}
