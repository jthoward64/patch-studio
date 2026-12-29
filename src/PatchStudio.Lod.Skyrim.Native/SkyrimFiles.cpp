// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

#include "SkyrimFiles.h"

#include "util/Files.h"
#include "util/Hash.h"

#include <algorithm>

using namespace lodlite;
namespace fs = std::filesystem;

namespace {
// What Mo2Assets::lodDiscoveryFingerprint counts: files a build finds by listing folders.
bool IsFoundByListing(const std::string& path) {
	const auto name = std::string_view(path).substr(path.find_last_of('\\') + 1);
	const bool lod = name.contains("_lod");
	if (path.starts_with("lodsettings\\"))
		return path.ends_with(".lod");
	if (path.starts_with("meshes\\") && path.ends_with(".nif"))
		return !path.starts_with("meshes\\terrain\\") && !path.starts_with("meshes\\lodlite\\") && (lod || path.starts_with("meshes\\dyndolod\\"));
	if (path.starts_with("textures\\") && path.ends_with(".dds"))
		return !path.starts_with("textures\\terrain\\") && !path.starts_with("textures\\lodlite\\") &&
			   (lod || path.starts_with("textures\\lod\\") || name.ends_with("noalpha.dds") || name.ends_with("lod.dds") || name.ends_with("lod_n.dds"));
	return false;
}
}

void SkyrimFiles::AddLoose(std::string_view path, fs::path real, int64_t written, int32_t mod) {
	const auto name = vfs::normalizePath(path);
	if (loose.contains(name)) {
		beaten[name].push_back({std::move(real), written});
		return;
	}
	GivenFiles::AddLoose(name, std::move(real), written);
	looseMods[name] = mod;
}

bool SkyrimFiles::AddArchive(const fs::path& path, int32_t mod) {
	if (!GivenFiles::AddArchive(path))
		return false;
	archiveMods.push_back(mod);
	return true;
}

uint32_t SkyrimFiles::RankOf(int32_t mod) const {
	return mod == Own ? 0 : mod == Game ? static_cast<uint32_t>(mods.size()) + 1 : static_cast<uint32_t>(mod) + 1;
}

uint32_t SkyrimFiles::priority(std::string_view path) const {
	const auto name = Look(path);
	if (const auto file = looseMods.find(name); file != looseMods.end())
		return RankOf(file->second);
	const auto file = archived.find(name);
	return file == archived.end() ? UINT32_MAX : RankOf(Game) + static_cast<uint32_t>(archives.size() - file->second);
}

std::optional<vfs::AssetSource::Mod> SkyrimFiles::mod(std::string_view path) const {
	const auto name = Look(path);
	auto from = Game;
	if (const auto file = looseMods.find(name); file != looseMods.end())
		from = file->second;
	else if (const auto other = archived.find(name); other != archived.end())
		from = archiveMods[other->second];
	return from < 0 ? std::nullopt : std::optional(Mod{mods[static_cast<size_t>(from)], static_cast<uint32_t>(from)});
}

uint64_t SkyrimFiles::copiesStamp(std::string_view path) const {
	const auto name = Look(path);
	Fnv stamps;
	bool any = false;
	const auto add = [&](uint64_t stamp) {
		stamps.add(stamp);
		any = true;
	};
	if (const auto file = loose.find(name); file != loose.end())
		add(StampOf(file->second.real, file->second.written, ""));
	if (const auto others = beaten.find(name); others != beaten.end())
		for (const auto& [real, written] : others->second)
			add(StampOf(real, written, ""));
	for (const auto& archive : archives)
		if (archive.files.contains(name))
			add(archive.stamp);
	return any ? stamps.h | 1 : 0;
}

void SkyrimFiles::forEachCopy(std::string_view path, const std::function<void(const std::vector<uint8_t>&)>& fn) const {
	const auto name = Look(path);
	if (loose.contains(name))
		fn(*read(name));
	if (const auto others = beaten.find(name); others != beaten.end())
		for (const auto& copy : others->second)
			if (const auto bytes = readBytes(copy.real))
				fn(*bytes);
	for (auto archive = archives.rbegin(); archive != archives.rend(); ++archive)
		if (archive->files.contains(name))
			if (const auto bytes = archive->files.read(name))
				fn(*bytes);
}

uint64_t SkyrimFiles::Print(const std::function<bool(const std::string&)>& counts) const {
	std::vector<std::pair<std::string_view, uint64_t>> found;
	for (const auto& [name, file] : loose)
		if (counts(name))
			found.emplace_back(name, StampOf(file.real, file.written, ""));
	for (const auto& [name, archive] : archived)
		if (!loose.contains(name) && counts(name))
			found.emplace_back(name, archives[archive].stamp);
	std::ranges::sort(found);
	Fnv print;
	for (const auto& [name, stamp] : found)
		print.str(name).add(stamp);
	return print.h;
}

uint64_t SkyrimFiles::fingerprint(const std::vector<std::string>& folders, const std::vector<std::string>& except) const {
	const auto below = [](const std::string& name, const std::vector<std::string>& in) {
		return std::ranges::any_of(in, [&](const std::string& folder) { return name.starts_with(vfs::normalizePath(folder) + '\\'); });
	};
	return Print([&](const std::string& name) { return below(name, folders) && !below(name, except); });
}

uint64_t SkyrimFiles::lodDiscoveryFingerprint() const {
	return Print(IsFoundByListing);
}
