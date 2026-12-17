# SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
# SPDX-License-Identifier: GPL-3.0-only

cmake_minimum_required(VERSION 3.16)
project(PatchStudioBodySlide LANGUAGES CXX)

set(BODYSLIDE ${CMAKE_CURRENT_SOURCE_DIR}/../../external/BodySlide)
set(NIFLY ${BODYSLIDE}/lib/nifly)
if(NOT EXISTS ${NIFLY}/src/NifFile.cpp)
	message(FATAL_ERROR "BodySlide's source is missing: run git submodule update --init external/BodySlide, then git -C external/BodySlide submodule update --init lib/nifly")
endif()

if(NOT CMAKE_BUILD_TYPE AND NOT CMAKE_CONFIGURATION_TYPES)
	set(CMAKE_BUILD_TYPE Release)
endif()
find_package(Threads REQUIRED)
file(GLOB NIFLY_SOURCES CONFIGURE_DEPENDS ${NIFLY}/src/*.cpp)

add_library(patchstudio-bodyslide SHARED
	BuildOutfit.cpp
	PlatformUtil.cpp
	${BODYSLIDE}/lib/TinyXML-2/tinyxml2.cpp
	${BODYSLIDE}/src/components/DiffData.cpp
	${BODYSLIDE}/src/components/SliderData.cpp
	${BODYSLIDE}/src/components/SliderSet.cpp
	${BODYSLIDE}/src/files/TriFile.cpp
	${BODYSLIDE}/src/utils/StringStuff.cpp
	${NIFLY_SOURCES})
# this folder first, for its wx headers
target_include_directories(patchstudio-bodyslide PRIVATE
	${CMAKE_CURRENT_SOURCE_DIR}
	${BODYSLIDE}/src
	${BODYSLIDE}/lib/TinyXML-2
	${NIFLY}/include
	${NIFLY}/external)
target_compile_features(patchstudio-bodyslide PRIVATE cxx_std_17)
set_target_properties(patchstudio-bodyslide PROPERTIES CXX_EXTENSIONS OFF CXX_VISIBILITY_PRESET hidden VISIBILITY_INLINES_HIDDEN ON)
target_link_libraries(patchstudio-bodyslide PRIVATE Threads::Threads)
if(WIN32)
	target_compile_definitions(patchstudio-bodyslide PRIVATE _WINDOWS _CRT_SECURE_NO_WARNINGS WIN32_LEAN_AND_MEAN NOMINMAX)
endif()
