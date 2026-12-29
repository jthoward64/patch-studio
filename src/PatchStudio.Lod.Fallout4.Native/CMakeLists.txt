# SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
# SPDX-License-Identifier: GPL-3.0-only

cmake_minimum_required(VERSION 3.24)
project(PatchStudioLodFallout4 LANGUAGES C CXX)

set(SHARED ${CMAKE_CURRENT_SOURCE_DIR}/../PatchStudio.Lod.Native)
set(EASYLODF4 ${CMAKE_CURRENT_SOURCE_DIR}/../../external/EasyLODF4)
# the commit EasyLODF4 is written against
set(NIFLY ${CMAKE_CURRENT_SOURCE_DIR}/../../external/PGPatcher/external/nifly)
if(NOT EXISTS ${EASYLODF4}/src/fo4/Build.h)
	message(FATAL_ERROR "EasyLODF4's source is missing: run git submodule update --init external/EasyLODF4")
endif()
if(NOT EXISTS ${NIFLY}/src/NifFile.cpp)
	message(FATAL_ERROR "nifly's source is missing: run git submodule update --init external/PGPatcher, then git -C external/PGPatcher submodule update --init external/nifly")
endif()

if(NOT CMAKE_BUILD_TYPE AND NOT CMAKE_CONFIGURATION_TYPES)
	set(CMAKE_BUILD_TYPE Release)
endif()
set(CMAKE_CXX_VISIBILITY_PRESET hidden)
set(CMAKE_VISIBILITY_INLINES_HIDDEN ON)
set(CMAKE_POSITION_INDEPENDENT_CODE ON)
set(CMAKE_INTERPROCEDURAL_OPTIMIZATION_RELEASE ON)
# as EASYLODF4_ONLY sets it for EasyLODF4's own
set(CMAKE_MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")
find_package(Threads REQUIRED)
find_package(ZLIB REQUIRED)
find_package(lz4 CONFIG REQUIRED)

file(GLOB NIFLY_SOURCES CONFIGURE_DEPENDS ${NIFLY}/src/*.cpp)
add_library(nifly STATIC ${NIFLY_SOURCES})
target_include_directories(nifly SYSTEM PUBLIC ${NIFLY}/include ${NIFLY}/external)
target_compile_features(nifly PUBLIC cxx_std_17)

set(EASYLODF4_ONLY ON CACHE BOOL "" FORCE)
add_subdirectory(${EASYLODF4} EasyLODF4 EXCLUDE_FROM_ALL)

add_library(patchstudio-lod-fallout4 SHARED BuildLod.cpp ${SHARED}/GivenFiles.cpp)
target_compile_features(patchstudio-lod-fallout4 PRIVATE cxx_std_23)
target_include_directories(patchstudio-lod-fallout4 PRIVATE ${CMAKE_CURRENT_SOURCE_DIR} ${SHARED})
target_link_libraries(patchstudio-lod-fallout4 PRIVATE lodlite_fo4_build Threads::Threads)
if(NOT WIN32)
	target_link_options(patchstudio-lod-fallout4 PRIVATE -Wl,--no-undefined -Wl,--exclude-libs,ALL)
endif()
