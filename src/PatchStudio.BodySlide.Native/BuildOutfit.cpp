// SPDX-FileCopyrightText: 2014-2026 Caliente and ousnius
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/ousnius/BodySlide-and-Outfit-Studio 7efd4599e8d6aada81bb83fe0cc7aa19b9d3b796: src/bodyslide/BodySlideAppBuild.cpp
// Ported from https://github.com/ousnius/BodySlide-and-Outfit-Studio 7efd4599e8d6aada81bb83fe0cc7aa19b9d3b796: src/bodyslide/BodySlideAppMorphFiles.cpp
// Ported from https://github.com/ousnius/BodySlide-and-Outfit-Studio 7efd4599e8d6aada81bb83fe0cc7aa19b9d3b796: src/bodyslide/BodySlideAppOutfits.cpp

#include "BuildOutfit.h"
#include "Files.h"

#include "NifFile.hpp"
#include "components/AddOnSliders.h"
#include "components/DiffData.h"
#include "components/SliderManager.h"
#include "components/SliderSet.h"
#include "files/TriFile.h"
#include "utils/ConfigurationManager.h"
#include "utils/PlatformUtil.h"

#include <cmath>
#include <cstring>
#include <exception>
#include <fstream>
#include <memory>
#include <string>
#include <unordered_map>
#include <vector>

using namespace nifly;

// BodySlide's settings, which its app defines; none are set
ConfigurationManager Config;

// settings of BodySlide's preview window, which no build reads
void NormalGenLayer::LoadFromXML(tinyxml2::XMLElement*, std::vector<NormalGenLayer>&) {}
void NormalGenLayer::SaveToXML(tinyxml2::XMLElement*, const std::vector<NormalGenLayer>&) {}

namespace {
using ZapIndices = std::unordered_map<std::string, std::vector<uint16_t>>;

struct Preset {
	std::unordered_map<std::string, float> small;
	std::unordered_map<std::string, float> big;
};

float ValueOr(const std::unordered_map<std::string, float>& values, const std::string& slider, float otherwise) {
	const auto value = values.find(slider);
	return value == values.end() ? otherwise : value->second;
}

struct ContinuousRange {
	uint16_t index = 0;
	size_t length = 0;
};

std::vector<ContinuousRange> FindContinuousRanges(const std::vector<uint16_t>& source) {
	std::vector<ContinuousRange> ranges;
	for (size_t i = 0; i < source.size(); i++) {
		if (i > 0 && source[i] == source[i - 1] + 1)
			ranges.back().length++;
		else
			ranges.push_back({source[i], 1});
	}
	return ranges;
}

template<typename T>
void Erase(std::vector<T>& values, const std::vector<ContinuousRange>& ranges) {
	for (auto range = ranges.rbegin(); range != ranges.rend(); ++range) {
		const auto start = values.cbegin() + range->index;
		values.erase(start, start + range->length);
	}
}

bool WriteMorphTRI(const std::string& path, SliderSet& set, NifFile& nif, ZapIndices& zapIndices) {
	DiffDataSets diffs;
	set.LoadSetDiffData(diffs);

	TriFile tri;
	for (auto it = set.ShapesBegin(); it != set.ShapesEnd(); ++it) {
		auto shape = nif.FindBlockByName<NiShape>(it->first);
		if (!shape)
			continue;

		const std::vector<uint16_t>& zapped = zapIndices[it->first];
		const int vertCount = shape->GetNumVertices() + static_cast<int>(zapped.size());
		if (vertCount <= 0 || (!zapped.empty() && zapped.back() >= vertCount))
			continue;

		const auto zapRanges = FindContinuousRanges(zapped);
		const std::string target = it->second.targetShape;

		for (size_t s = 0; s < set.size(); s++) {
			const std::string dataName = set[s].TargetDataName(target);
			if (dataName.empty() || set[s].bClamp || set[s].bZap)
				continue;

			auto morph = std::make_shared<MorphData>();
			morph->name = set[s].name;

			std::vector<Vector3> offsets;
			if (set[s].bUV) {
				morph->type = MORPHTYPE_UV;
				std::vector<Vector2> uvs(vertCount);
				diffs.ApplyUVDiff(dataName, target, 1.0f, &uvs);
				Erase(uvs, zapRanges);
				for (auto& uv : uvs)
					offsets.emplace_back(uv.u, uv.v, 0.0f);
			}
			else {
				morph->type = MORPHTYPE_POSITION;
				offsets.resize(vertCount);
				diffs.ApplyDiff(dataName, target, 1.0f, &offsets);
				Erase(offsets, zapRanges);
			}

			for (size_t i = 0; i < offsets.size(); i++)
				if (!offsets[i].IsZero(true))
					morph->offsets.emplace(static_cast<uint16_t>(i), offsets[i]);

			if (!morph->offsets.empty())
				tri.AddMorph(it->first, morph);
		}
	}

	return tri.Write(path);
}

void SetTriData(NifFile& nif, const std::string& triPath, bool toRoot) {
	auto& hdr = nif.GetHeader();

	std::vector<uint32_t> obsoleteIds;
	for (uint32_t id = 0; id < hdr.GetNumBlocks(); id++) {
		auto stringExtraData = hdr.GetBlock<NiStringExtraData>(id);
		if (stringExtraData && stringExtraData->name.get() == "BODYTRI")
			obsoleteIds.push_back(id);
	}

	// the highest first, as deleting one moves those after it
	for (auto it = obsoleteIds.rbegin(); it != obsoleteIds.rend(); ++it)
		hdr.DeleteBlock(*it);

	NiAVObject* target = nullptr;
	if (toRoot) {
		target = nif.GetRootNode();
	}
	else {
		for (auto& shape : nif.GetShapes()) {
			if (shape->GetNumVertices() > 0) {
				target = shape;
				break;
			}
		}
	}
	if (!target)
		return;

	auto triExtraData = std::make_unique<NiStringExtraData>();
	triExtraData->name.get() = "BODYTRI";
	triExtraData->stringData.get() = triPath;
	nif.AssignExtraData(target, std::move(triExtraData));
}

void SetLockedNormalsData(NifFile& nif, SliderSet& set) {
	auto& hdr = nif.GetHeader();

	for (auto it = set.ShapesBegin(); it != set.ShapesEnd(); ++it) {
		if (!it->second.lockNormals)
			continue;

		auto shape = nif.FindBlockByName<NiShape>(it->first);
		const uint32_t numVerts = shape ? shape->GetNumVertices() : 0;
		if (numVerts == 0)
			continue;

		NiIntegersExtraData* lockedNormals = nullptr;
		for (auto& extraDataRef : shape->extraDataRefs) {
			auto integersExtraData = hdr.GetBlock<NiIntegersExtraData>(extraDataRef);
			if (integersExtraData && integersExtraData->name == "LOCKEDNORM") {
				lockedNormals = integersExtraData;
				break;
			}
		}

		if (!lockedNormals) {
			auto newExtraData = std::make_unique<NiIntegersExtraData>();
			newExtraData->name.get() = "LOCKEDNORM";
			lockedNormals = newExtraData.get();
			nif.AssignExtraData(shape, std::move(newExtraData));
		}

		lockedNormals->integersData.resize(numVerts);
		for (uint32_t i = 0; i < numVerts; i++)
			lockedNormals->integersData[i] = i;
	}
}

// One of the outfit's meshes, at one end of the weight slider.
struct Weight {
	NifFile nif;
	const std::unordered_map<std::string, float>& preset;
	float SliderData::*otherwise;
	std::vector<Vector3> verts;
	std::vector<Vector2> uvs;
	// by slider; the toggle that holds it, or -1
	std::vector<float> values;
	std::vector<int> heldBy;

	void ReadValues(SliderSet& set) {
		std::vector<Slider> sliders;
		for (size_t s = 0; s < set.size(); s++) {
			sliders.push_back(Slider::FromData(set[s]));
			sliders.back().value = ValueOr(preset, set[s].name, set[s].*otherwise / 100.0f);
		}
		values = ToggledSliderValues(sliders, &heldBy);
		for (size_t s = 0; s < set.size(); s++)
			if (set[s].bInvert)
				values[s] = 1.0f - values[s];
	}
};

bool LoadNif(const std::string& fileName, NifFile& nif) {
	std::fstream file;
	PlatformUtil::OpenFileStream(file, fileName, std::ios::in | std::ios::binary);
	return nif.Load(file) == 0;
}

// the first set of a name counts
ProjectCatalog Listed(const std::string& folder, const std::string& project, SliderSetFile& opened) {
	ProjectCatalog catalog;
	catalog.SetProjectPath(folder);
	const auto add = [&catalog](SliderSetFile& file) {
		std::vector<std::string> names;
		file.GetSetNamesUnsorted(names, false);
		for (auto& name : names)
			catalog.Add(file, name);
	};
	for (auto& fileName : Files::Under(folder + "/SliderSets")) {
		if (Files::Same(fileName, project)) {
			add(opened);
			continue;
		}
		SliderSetFile file(fileName);
		if (!file.fail())
			add(file);
	}
	catalog.Finish();
	return catalog;
}

// Without conforming, as BodySlide is set at first.
void AddAddOns(SliderSet& set, NifFile& nif, const ProjectCatalog& catalog, const std::string& project) {
	const std::string shapeData = catalog.ProjectPath() + "/ShapeData";
	std::vector<std::string> warnings;
	const auto stack = StackSetAddOns(set, catalog, warnings, false, project);
	if (!stack.baseAddOns.empty())
		FitBaseAddOnsToVariant(set, nif, nullptr, stack.baseAddOns, catalog, shapeData, LoadNif, false, warnings);

	const auto ref = FindConformBody(set, catalog, catalog.ProjectPath());
	if (!ref.Found())
		return;
	AnimSkeleton skeleton;
	ConformBody body(skeleton);
	if (body.Load(ref, catalog, shapeData, LoadNif, warnings, false))
		ConformAddOnSliders(set, nif, AnimInfo(skeleton), body);
}

// An outfit with everything it takes from other projects; gives why it cannot be opened.
std::string Open(const std::string& folder, const std::string& project, const std::string& outfit, SliderSet& set, NifFile& nif) {
	const std::string fileName = folder + "/SliderSets/" + project;
	SliderSetFile sliderDoc(fileName);
	if (sliderDoc.fail())
		return "Unable to open slider set file: " + project;
	if (sliderDoc.GetSet(outfit, set))
		return "Unable to get slider set from file: " + project;
	set.SetBaseDataPath(folder + "/ShapeData");
	if (!LoadNif(set.GetInputFileName(), nif))
		return "Unable to load input nif: " + set.GetInputFile();
	AddAddOns(set, nif, Listed(folder, fileName, sliderDoc), fileName);
	return {};
}

std::string Tell(const std::string& folder, const std::string& project, const std::string& outfit, patchstudio_slider_told told, void* to) {
	SliderSet set;
	NifFile nif;
	const std::string failed = Open(folder, project, outfit, set, nif);
	if (!failed.empty())
		return failed;

	for (size_t s = 0; s < set.size(); s++) {
		const SliderData& slider = set[s];
		if (slider.bHidden || slider.bClamp)
			continue;
		std::vector<const char*> held;
		std::vector<float> at;
		for (auto& target : slider.toggleSliders) {
			held.push_back(target.slider.c_str());
			at.push_back(target.value);
		}
		const int32_t kind = slider.bZap && !slider.bUV ? PATCHSTUDIO_ZAP : slider.KeptWithoutData() ? PATCHSTUDIO_TOGGLE : PATCHSTUDIO_SLIDER;
		told(to, slider.name.c_str(), kind, slider.bInvert, slider.defSmallValue, slider.defBigValue, static_cast<int32_t>(held.size()), held.data(), at.data());
	}
	return {};
}

std::string Build(const std::string& folder,
				  const std::string& project,
				  const std::string& outfit,
				  bool fallout,
				  const Preset& preset,
				  const std::unordered_map<std::string, bool>& zapChoices,
				  const std::string& output,
				  const char* morphs) {
	SliderSet set;
	Weight high{{}, preset.big, &SliderData::defBigValue, {}, {}, {}, {}};
	Weight low{{}, preset.small, &SliderData::defSmallValue, {}, {}, {}, {}};
	const std::string failed = Open(folder, project, outfit, set, high.nif);
	if (!failed.empty())
		return failed;

	std::vector<Weight*> weights{&high};
	if (set.GenWeights()) {
		low.nif.CopyFrom(high.nif);
		weights.push_back(&low);
	}

	DiffDataSets diffs;
	set.LoadSetDiffData(diffs);

	const auto applyChoice = [&](SliderData& slider, float& value) {
		const auto choice = zapChoices.find(slider.name);
		if (!slider.bHidden && choice != zapChoices.end())
			value = choice->second ? 1.0f : 0.0f;
	};

	std::vector<size_t> clamps;
	for (size_t s = 0; s < set.size(); s++) {
		if (set[s].bClamp) {
			clamps.push_back(s);
			continue;
		}
		if (!set[s].bZap || set[s].bUV)
			continue;

		float value = ValueOr(preset.big, set[s].name, set[s].defBigValue / 100.0f);
		applyChoice(set[s], value);
		if (value != set[s].defBigValue / 100.0f) {
			for (auto& zapToggle : set[s].zapToggles) {
				auto& slider = set[zapToggle];
				slider.defBigValue = 100.0f - slider.defBigValue;
				slider.defSmallValue = 100.0f - slider.defSmallValue;
			}
		}
	}

	for (auto weight : weights)
		weight->ReadValues(set);

	ZapIndices zapIndices;
	for (auto it = set.ShapesBegin(); it != set.ShapesEnd(); ++it) {
		// a shape without UVs keeps those of the one before, as in BodySlide
		bool read = true;
		for (auto weight : weights) {
			auto shape = weight->nif.FindBlockByName<NiShape>(it->first);
			if (!weight->nif.GetVertsForShape(shape, weight->verts)) {
				read = false;
				break;
			}
			weight->nif.GetUvsForShape(shape, weight->uvs);
		}
		if (!read)
			continue;

		auto& zapped = zapIndices[it->first];
		const std::string target = it->second.targetShape;

		for (size_t s = 0; s < set.size(); s++) {
			const std::string dataName = set[s].TargetDataName(target);
			if (dataName.empty())
				continue;

			if (set[s].bZap && !set[s].bUV) {
				float value = high.values[s];
				if (high.heldBy[s] < 0)
					applyChoice(set[s], value);
				if (value > 0.0f)
					diffs.GetDiffIndices(dataName, target, zapped);
				continue;
			}

			for (auto weight : weights) {
				if (set[s].bUV)
					diffs.ApplyUVDiff(dataName, target, weight->values[s], &weight->uvs);
				else
					diffs.ApplyDiff(dataName, target, weight->values[s], &weight->verts);
			}
		}

		for (auto weight : weights) {
			for (auto c : clamps)
				if (set[c].*(weight->otherwise) > 0)
					diffs.ApplyClamp(set[c].TargetDataName(target), target, &weight->verts);

			auto shape = weight->nif.FindBlockByName<NiShape>(it->first);
			weight->nif.SetVertsForShape(shape, weight->verts);
			weight->nif.SetUvsForShape(shape, weight->uvs);
		}
	}

	for (auto it = set.ShapesBegin(); it != set.ShapesEnd(); ++it) {
		const auto& zapped = zapIndices[it->first];
		for (auto weight : weights) {
			auto shape = weight->nif.FindBlockByName<NiShape>(it->first);
			if (!shape || !weight->nif.GetVertsForShape(shape, weight->verts))
				break;

			if (!it->second.lockNormals)
				weight->nif.CalcNormalsForShape(shape, false, it->second.smoothSeamNormals);
			weight->nif.CalcTangentsForShape(shape);

			// the first flag hides it
			if (set.KeepZappedShapes() && zapped.size() == weight->verts.size())
				shape->flags |= 1;
			else if (weight->nif.DeleteVertsForShape(shape, zapped))
				weight->nif.DeleteShape(shape);
		}
	}
	diffs.Clear();

	if (morphs && !set.PreventMorphFile()) {
		if (!WriteMorphTRI(output + ".tri", set, high.nif, zapIndices))
			return "Unable to save tri file: " + output + ".tri";

		for (auto weight : weights) {
			SetTriData(weight->nif, morphs, fallout);
			for (auto it = set.ShapesBegin(); it != set.ShapesEnd(); ++it)
				weight->nif.SetShapeDynamic(it->first);
			// RaceMenu recalculates those that are not locked
			if (!fallout)
				SetLockedNormalsData(weight->nif, set);
		}
	}

	NifSaveOptions options;
	options.optimize = false;
	for (auto weight : weights) {
		const std::string path = output + (weights.size() == 1 ? ".nif" : weight == &high ? "_1.nif" : "_0.nif");
		std::fstream mesh;
		PlatformUtil::OpenFileStream(mesh, path, std::ios::out | std::ios::binary);
		if (!mesh || weight->nif.Save(mesh, options) || !mesh.flush())
			return "Unable to save nif file: " + path;
	}
	return {};
}

// Returns 0, or 1 with the reason the work gave.
template<typename Work>
int Run(char* problem, int32_t problemSize, Work work) {
	std::string failed;
	try {
		failed = work();
	}
	catch (const std::exception& e) {
		failed = *e.what() ? e.what() : "Unknown error";
	}
	catch (...) {
		failed = "Unknown error";
	}
	if (failed.empty())
		return 0;
	if (problemSize > 0) {
		std::strncpy(problem, failed.c_str(), problemSize - 1);
		problem[problemSize - 1] = 0;
	}
	return 1;
}
} // namespace

int patchstudio_build_outfit(const char* folder,
							 const char* project,
							 const char* outfit,
							 int32_t fallout,
							 int32_t fileCount,
							 const char* const* paths,
							 const char* const* real,
							 int32_t sliderCount,
							 const char* const* sliders,
							 const float* small,
							 const float* big,
							 int32_t zapCount,
							 const char* const* zaps,
							 const uint8_t* on,
							 const char* output,
							 const char* morphs,
							 char* problem,
							 int32_t problemSize) {
	return Run(problem, problemSize, [&] {
		Preset preset;
		for (int32_t i = 0; i < sliderCount; i++) {
			if (!std::isnan(small[i]))
				preset.small[sliders[i]] = small[i] / 100.0f;
			if (!std::isnan(big[i]))
				preset.big[sliders[i]] = big[i] / 100.0f;
		}
		std::unordered_map<std::string, bool> choices;
		for (int32_t i = 0; i < zapCount; i++)
			choices[zaps[i]] = on[i] != 0;

		const Files files(fileCount, paths, real);
		return Build(files.Root() + folder, project, outfit, fallout != 0, preset, choices, output, morphs);
	});
}

int patchstudio_read_sliders(const char* folder,
							 const char* project,
							 const char* outfit,
							 int32_t fileCount,
							 const char* const* paths,
							 const char* const* real,
							 patchstudio_slider_told told,
							 void* to,
							 char* problem,
							 int32_t problemSize) {
	return Run(problem, problemSize, [&] {
		const Files files(fileCount, paths, real);
		return Tell(files.Root() + folder, project, outfit, told, to);
	});
}
