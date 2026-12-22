# SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
# SPDX-License-Identifier: GPL-3.0-only

cmake_minimum_required(VERSION 3.16)
project(PatchStudioBodySlide LANGUAGES CXX)

set(BODYSLIDE ${CMAKE_CURRENT_SOURCE_DIR}/../../external/BodySlide)
set(NIFLY ${BODYSLIDE}/lib/nifly)
set(WX ${CMAKE_CURRENT_SOURCE_DIR}/../../external/wxWidgets)
if(NOT EXISTS ${NIFLY}/src/NifFile.cpp)
	message(FATAL_ERROR "BodySlide's source is missing: run git submodule update --init external/BodySlide, then git -C external/BodySlide submodule update --init lib/nifly")
endif()
if(NOT EXISTS ${WX}/CMakeLists.txt)
	message(FATAL_ERROR "wxWidgets' source is missing: run git submodule update --init external/wxWidgets")
endif()

if(NOT CMAKE_BUILD_TYPE AND NOT CMAKE_CONFIGURATION_TYPES)
	set(CMAKE_BUILD_TYPE Release)
endif()
# BodySlide's code does not compile as C++20
set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_VISIBILITY_PRESET hidden)
set(CMAKE_VISIBILITY_INLINES_HIDDEN ON)
find_package(Threads REQUIRED)

# only the base library, without what needs wxWidgets' own submodules or libraries of the system
foreach(option BUILD_SHARED BUILD_INSTALL USE_GUI USE_REGEX USE_ZLIB USE_EXPAT USE_XML USE_ZIPSTREAM USE_WEBREQUEST USE_SECRETSTORE USE_VISIBILITY)
	set(wx${option} OFF CACHE STRING "" FORCE)
endforeach()
# text is UTF-8 whatever the locale, else a name outside it is lost
set(wxUSE_UNICODE_UTF8 ON CACHE STRING "" FORCE)
add_subdirectory(${WX} wxWidgets EXCLUDE_FROM_ALL)

file(GLOB NIFLY_SOURCES CONFIGURE_DEPENDS ${NIFLY}/src/*.cpp)

add_library(patchstudio-bodyslide SHARED
	BuildOutfit.cpp
	PlatformUtil.cpp
	SliderSetIndex.cpp
	${BODYSLIDE}/lib/TinyXML-2/tinyxml2.cpp
	${BODYSLIDE}/src/components/AddOnSliders.cpp
	${BODYSLIDE}/src/components/Anim.cpp
	${BODYSLIDE}/src/components/Automorph.cpp
	${BODYSLIDE}/src/components/DiffData.cpp
	${BODYSLIDE}/src/components/Mesh.cpp
	${BODYSLIDE}/src/components/SliderData.cpp
	${BODYSLIDE}/src/components/SliderManager.cpp
	${BODYSLIDE}/src/components/SliderPresets.cpp
	${BODYSLIDE}/src/components/SliderSet.cpp
	${BODYSLIDE}/src/components/SliderSetInheritance.cpp
	${BODYSLIDE}/src/files/TriFile.cpp
	${BODYSLIDE}/src/utils/AABBTree.cpp
	${BODYSLIDE}/src/utils/ConfigurationManager.cpp
	${BODYSLIDE}/src/utils/ProjectUtil.cpp
	${BODYSLIDE}/src/utils/StringStuff.cpp
	${NIFLY_SOURCES})
target_include_directories(patchstudio-bodyslide PRIVATE
	${CMAKE_CURRENT_SOURCE_DIR}
	${BODYSLIDE}/src
	${BODYSLIDE}/lib/TinyXML-2
	${BODYSLIDE}/lib/gli
	${NIFLY}/include
	${NIFLY}/external)
set_target_properties(patchstudio-bodyslide PROPERTIES CXX_EXTENSIONS OFF)
target_link_libraries(patchstudio-bodyslide PRIVATE Threads::Threads wx::base)
if(NOT WIN32)
	target_link_options(patchstudio-bodyslide PRIVATE -Wl,--no-undefined -Wl,--wrap=fopen -Wl,--wrap=fopen64)
endif()
if(WIN32)
	target_compile_definitions(patchstudio-bodyslide PRIVATE _WINDOWS _CRT_SECURE_NO_WARNINGS WIN32_LEAN_AND_MEAN NOMINMAX)
endif()
