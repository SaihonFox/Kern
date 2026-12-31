#pragma once

#ifdef HAS_MATH
Value mathCall(Native key, const Values& args) {
	if (key == math_pi) return real(3.14159265358979323846);
	if (key == math_e) return real(2.71828182845904523536);
	auto& item = args.at(0);
	if (integral(item.kind)) {
		auto n = item.n;
		switch (key) {
		case math_to_f64: return real(double(n));
		case math_sign: return {Kind::Int, (n > 0) - (n < 0)};
		case math_min: return n < args.at(1).n ? item : args.at(1);
		case math_max: return n > args.at(1).n ? item : args.at(1);
		case math_abs:
			if (n == INT64_MIN || (item.kind == Kind::Int && n == INT32_MIN)) throw runtime_error("Переполнение abs");
			return {item.kind, n < 0 ? -n : n};
		}
	}
	double x = decimalValue(item), y = args.size() > 1 ? decimalValue(args[1]) : 0;
	switch (key) {
	case math_min: return real(std::isnan(x) || x < y || (x == y && std::signbit(x)) ? x : y);
	case math_max: return real(std::isnan(x) || x > y || (x == y && !std::signbit(x)) ? x : y);
	case math_clamp_real: {
		double z = decimalValue(args.at(2));
		if (y > z) throw runtime_error("Неверные границы clamp");
		return real(x < y ? y : x > z ? z : x);
	}
	case math_abs: return real(std::abs(x));
	case math_sign:
		if (std::isnan(x)) throw runtime_error("У NaN нет знака");
		return real((x > 0) - (x < 0));
	case math_is_inf: return boolean(std::isinf(x));
	case math_is_nan: return boolean(std::isnan(x));
	case math_sqrt: return real(std::sqrt(x));
	case math_cbrt: return real(std::cbrt(x));
	case math_exp: return real(std::exp(x));
	case math_pow: return real(std::pow(x, y));
	case math_log: return real(std::log(x));
	case math_log2: return real(std::log2(x));
	case math_log10: return real(std::log10(x));
	case math_atan2: return real(std::atan2(x, y));
	case math_atan: return real(std::atan(x));
	case math_asin: return real(std::asin(x));
	case math_acos: return real(std::acos(x));
	case math_sin: return real(std::sin(x));
	case math_cos: return real(std::cos(x));
	case math_tan: return real(std::tan(x));
	case math_hypot: return real(std::sqrt(x * x + y * y));
	case math_floor: return real(std::floor(x));
	case math_ceil: return real(std::ceil(x));
	case math_truncate: return real(std::trunc(x));
	case math_round: {
		if (y < 0 || y > 15) throw runtime_error("Точность round должна быть от 0 до 15");
		if (std::abs(x) >= 1e16) return item;
		double scale = 1;
		for (int i = 0; i < int(y); ++i) scale *= 10;
		return real(std::nearbyint(x * scale) / scale);
	}
	case math_to_i32:
		if (!(std::trunc(x) >= INT32_MIN && std::trunc(x) <= INT32_MAX))
			throw runtime_error("Переполнение при преобразовании в i32");
		return {Kind::Int, int32_t(x)};
	default: throw runtime_error("Неизвестный вызов kern.math");
	}
}
#endif

#ifdef HAS_STRINGS
// Пробелы char.IsWhiteSpace, включая неразрывные и разделители строк и абзацев.
bool whitespace(wchar_t c) {
	return (c >= 9 && c <= 13) || c == 32 || c == 0x85 || c == 0xa0 || c == 0x1680 ||
		(c >= 0x2000 && c <= 0x200a) || c == 0x2028 || c == 0x2029 || c == 0x202f || c == 0x205f || c == 0x3000;
}

Value stringCall(Native key, const Values& args) {
	auto& s = args.at(0).s;
	switch (key) {
	case str_is_empty: return boolean(s.empty());
	case str_contains: return boolean(s.find(args.at(1).s) != string::npos);
	case str_starts_with: return boolean(s.starts_with(args.at(1).s));
	case str_ends_with: return boolean(s.ends_with(args.at(1).s));
	case str_to_bool: return s == "true" || s == "false" ? boolean(s == "true") : Value{Kind::Nil};
	case str_to_i64: return parseScalar(s, Kind::Long);
	case str_to_f64: {
		auto v = parseScalar(s, Kind::Real);
		return std::isfinite(decimalValue(v)) ? v : Value{Kind::Nil};
	}
	case str_repeat: {
		auto count = args.at(1).n;
		if (count < 0 || (!s.empty() && count > INT32_MAX / s.size())) throw runtime_error("Неверное число повторов");
		string out;
		if (s.empty()) return text("");
		out.reserve(s.size() * count);
		for (I64 i = 0; i < count; ++i) out += s;
		return text(move(out));
	}
	case str_replace: {
		auto& from = args.at(1).s;
		auto& to = args.at(2).s;
		if (from.empty()) throw runtime_error("replace: пустая подстрока");
		string result;
		size_t pos = 0;
		for (;;) {
			auto next = s.find(from, pos);
			result.append(s, pos, next - pos);
			if (next == string::npos) return text(move(result));
			result += to;
			pos = next + from.size();
		}
	}
	case str_split: case str_lines: {
		const auto& sep = key == str_lines ? string("\n") : args.at(1).s;
		Values result;
		size_t pos = 0;
		for (;;) {
			auto next = sep.empty() ? string::npos : s.find(sep, pos);
			auto count = next - pos;
			if (key == str_lines && next != string::npos && count && s[next - 1] == '\r') --count;
			result.push_back(text(s.substr(pos, count)));
			if (next == string::npos) return object(Kind::List, move(result));
			pos = next + sep.size();
		}
	}
	}
	auto input = wide(s);
	I64 length = input.size();
	switch (key) {
	case str_len: return {Kind::Int, length};
	case str_chars: {
		Values chars;
		for (auto c : input) chars.push_back(character(c));
		return object(Kind::List, move(chars));
	}
	case str_is_blank: return boolean(std::all_of(input.begin(), input.end(), whitespace));
	case str_index_of: case str_last_index_of: {
		auto value = wide(args.at(1).s);
		auto pos = key == str_index_of ? input.find(value) : input.rfind(value);
		return {Kind::Int, pos == std::wstring::npos ? -1 : I64(pos)};
	}
	case str_substring: {
		auto start = args.at(1).n;
		if (start < 0) start += length;
		auto count = args.size() > 2 ? args.at(2).n : length - start;
		if (start < 0 || start > length || count < 0 || count > length - start)
			throw runtime_error("substring: выход за границы строки");
		return text(utf8(input.substr(start, count)));
	}
	case str_pad_left: case str_pad_right: {
		auto width = args.at(1).n;
		if (width < 0) throw runtime_error("Отрицательная ширина строки");
		if (width > length) input.insert(key == str_pad_left ? 0 : input.size(), width - length, wchar_t(args.at(2).n));
		return text(utf8(input));
	}
	case str_trim: case str_trim_start: case str_trim_end: {
		size_t start = 0, end = input.size();
		if (key != str_trim_end) while (start < end && whitespace(input[start])) ++start;
		if (key != str_trim_start) while (end > start && whitespace(input[end - 1])) --end;
		return text(utf8(input.substr(start, end - start)));
	}
	default: throw runtime_error("Неизвестная операция со строкой");
	}
}
#endif
