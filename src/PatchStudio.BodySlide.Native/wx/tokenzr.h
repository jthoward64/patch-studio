// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

// the one class of wxWidgets BodySlide's SliderData.cpp uses, as far as it uses it
#pragma once

#include <string>

class wxStringTokenizer {
public:
	struct Token {
		std::string text;
		std::string ToStdString() const { return text; }
	};

	// text may be null, and has no tokens then
	wxStringTokenizer(const char* text, const char* delimiter)
		: rest(text ? text : "")
		, delimiter(*delimiter) {}

	// an empty token counts, except at the end
	bool HasMoreTokens() const { return rest.find_first_not_of(delimiter) != std::string::npos; }

	Token GetNextToken() {
		const size_t end = rest.find(delimiter);
		Token token{rest.substr(0, end)};
		rest.erase(0, end == std::string::npos ? end : end + 1);
		return token;
	}

private:
	std::string rest;
	char delimiter;
};
