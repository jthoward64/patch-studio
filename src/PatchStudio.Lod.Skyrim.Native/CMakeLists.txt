# SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
# SPDX-License-Identifier: GPL-3.0-only

cmake_minimum_required(VERSION 3.24)
project(PatchStudioLodSkyrim LANGUAGES C CXX)

set(SHARED ${CMAKE_CURRENT_SOURCE_DIR}/../PatchStudio.Lod.Native)
set(EXTERNAL ${CMAKE_CURRENT_SOURCE_DIR}/../../external)
set(NIFLY ${EXTERNAL}/PGPatcher/external/nifly)
if(NOT EXISTS ${EXTERNAL}/lodlite/src/lod/Build.h)
	message(FATAL_ERROR "lodlite's source is missing: run git submodule update --init external/lodlite")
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
set(CMAKE_MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")
find_package(Threads REQUIRED)
find_package(ZLIB REQUIRED)
find_package(lz4 CONFIG REQUIRED)
find_package(directxtex CONFIG REQUIRED)
find_package(nlohmann_json CONFIG REQUIRED)

file(GLOB NIFLY_SOURCES CONFIGURE_DEPENDS ${NIFLY}/src/*.cpp)
add_library(nifly STATIC ${NIFLY_SOURCES})
target_include_directories(nifly SYSTEM PUBLIC ${NIFLY}/include ${NIFLY}/external)
target_compile_features(nifly PUBLIC cxx_std_17)

if(NOT WIN32)
	# Direct3D 11 over Vulkan. Its window system is XCB as it must have one: nothing is ever shown.
	if(NOT EXISTS ${EXTERNAL}/dxvk/subprojects/libdisplay-info/meson.build)
		message(FATAL_ERROR "DXVK's source is missing: run git submodule update --init --recursive external/dxvk")
	endif()
	find_program(MESON meson REQUIRED)
	include(ExternalProject)
	set(DXVK ${CMAKE_BINARY_DIR}/dxvk)
	file(MAKE_DIRECTORY ${DXVK}/include/dxvk)
	ExternalProject_Add(dxvk
		SOURCE_DIR ${EXTERNAL}/dxvk
		BINARY_DIR ${CMAKE_BINARY_DIR}/dxvk-build
		CONFIGURE_COMMAND ${MESON} setup --buildtype release --strip --prefix ${DXVK} --libdir lib --force-fallback-for=libdisplay-info
			-Denable_d3d8=false -Denable_d3d9=false -Denable_d3d10=false
			-Dnative_xcb=enabled -Dnative_sdl2=disabled -Dnative_sdl3=disabled -Dnative_glfw=disabled -Dnative_wayland=disabled <BINARY_DIR> <SOURCE_DIR>
		BUILD_COMMAND ${MESON} compile -C <BINARY_DIR>
		INSTALL_COMMAND ${MESON} install -C <BINARY_DIR> --quiet
		BUILD_ALWAYS ON
		BUILD_BYPRODUCTS ${DXVK}/lib/libdxvk_d3d11.so.0 ${DXVK}/lib/libdxvk_dxgi.so.0)
	# the name lodlite looks for
	add_library(PkgConfig::DXVK INTERFACE IMPORTED GLOBAL)
	target_include_directories(PkgConfig::DXVK INTERFACE ${DXVK}/include/dxvk)
	target_link_libraries(PkgConfig::DXVK INTERFACE ${DXVK}/lib/libdxvk_d3d11.so.0 ${DXVK}/lib/libdxvk_dxgi.so.0)
endif()

add_subdirectory(${EXTERNAL}/lodlite lodlite EXCLUDE_FROM_ALL)

add_library(patchstudio-lod-skyrim SHARED BuildSkyrimLod.cpp SkyrimFiles.cpp ${SHARED}/GivenFiles.cpp)
target_compile_features(patchstudio-lod-skyrim PRIVATE cxx_std_23)
target_include_directories(patchstudio-lod-skyrim PRIVATE ${CMAKE_CURRENT_SOURCE_DIR} ${SHARED})
target_link_libraries(patchstudio-lod-skyrim PRIVATE lodlite_lod Threads::Threads)
if(NOT WIN32)
	add_dependencies(lodlite_gpu dxvk)
	set_target_properties(patchstudio-lod-skyrim PROPERTIES BUILD_RPATH $ORIGIN BUILD_WITH_INSTALL_RPATH ON INSTALL_RPATH $ORIGIN)
	target_link_options(patchstudio-lod-skyrim PRIVATE -Wl,--no-undefined -Wl,--exclude-libs,ALL)
	add_custom_command(TARGET patchstudio-lod-skyrim POST_BUILD
		COMMAND ${CMAKE_COMMAND} -E copy_if_different ${DXVK}/lib/libdxvk_d3d11.so.0 ${DXVK}/lib/libdxvk_dxgi.so.0 $<TARGET_FILE_DIR:patchstudio-lod-skyrim>)
endif()
