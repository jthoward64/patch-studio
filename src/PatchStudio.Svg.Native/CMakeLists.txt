# SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
# SPDX-License-Identifier: GPL-3.0-only

cmake_minimum_required(VERSION 3.16)
project(PatchStudioSvg LANGUAGES C)

set(NANOSVG ${CMAKE_CURRENT_SOURCE_DIR}/../../external/nanosvg)
if(NOT EXISTS ${NANOSVG}/src/nanosvg.h)
	message(FATAL_ERROR "NanoSVG's source is missing: run git submodule update --init external/nanosvg")
endif()

if(NOT CMAKE_BUILD_TYPE AND NOT CMAKE_CONFIGURATION_TYPES)
	set(CMAKE_BUILD_TYPE Release)
endif()
set(CMAKE_C_STANDARD 11)
set(CMAKE_C_STANDARD_REQUIRED ON)
set(CMAKE_C_VISIBILITY_PRESET hidden)

add_library(patchstudio-svg SHARED DrawSvg.c)
target_include_directories(patchstudio-svg PRIVATE ${CMAKE_CURRENT_SOURCE_DIR} ${NANOSVG}/src)
if(WIN32)
	target_compile_definitions(patchstudio-svg PRIVATE _CRT_SECURE_NO_WARNINGS)
else()
	target_link_libraries(patchstudio-svg PRIVATE m)
	target_link_options(patchstudio-svg PRIVATE -Wl,--no-undefined)
endif()
