#pragma once

#ifdef HAS_REAL
Value floating(int op, double x, double y) {
	switch (op) {
	case op_Lt: return boolean(x < y);
	case op_Le: return boolean(x <= y);
	case op_Gt: return boolean(x > y);
	case op_Ge: return boolean(x >= y);
	case op_Add: return real(x + y);
	case op_Sub: return real(x - y);
	case op_Mul: return real(x * y);
	case op_Div: return real(x / y);
	case op_Mod: return real(std::fmod(x, y));
	case op_Pow: return real(std::pow(x, y));
	case op_PercentAdd: return real(x + x * (y / 100));
	case op_PercentSub: return real(x - x * (y / 100));
	case op_PercentMul: return real(x * (y / 100));
	case op_PercentDiv: return real(x / (y / 100));
	default: throw runtime_error("Неизвестная операция над дробными числами");
	}
}

#endif

// Вычисляем младшие 64 бита результата, не теряя остаток при промежуточном умножении.
U64 percent(int op, I64 x, I64 y) {
	U64 a = x < 0 ? 0 - U64(x) : x;
	bool negative = x < 0;
	if (op == op_PercentSub) y = I64(0 - U64(y));
	U64 b = y < 0 ? 0 - U64(y) : y;
	bool minus = y < 0;
	if (op == op_PercentSub && y == INT64_MIN) minus = false;
	if (op == op_PercentAdd || op == op_PercentSub) {
		if (!minus) b += 100;
		else if (b >= 100) b -= 100;
		else { b = 100 - b; minus = false; }
	}
	U64 total;
	if (op == op_PercentDiv) {
		if (!b) throw runtime_error("Деление на ноль");
		total = a / b * 100;
		U64 rest = 0;
		for (int i = 0; i < 100; ++i) {
			rest += a % b;
			if (rest >= b) { rest -= b; ++total; }
		}
	}
	else total = a / 100 * b + a % 100 * (b / 100) + a % 100 * (b % 100) / 100;
	return negative != minus ? 0 - total : total;
}

U64 unsignedPercent(int op, U64 a, U64 b) {
	if (op == op_PercentDiv) {
		if (!b) throw runtime_error("Деление на ноль");
		U64 total = a / b * 100, rest = 0, part = a % b;
		for (int i = 0; i < 100; ++i) {
			if (rest >= b - part) { rest -= b - part; ++total; }
			else rest += part;
		}
		return total;
	}
	U64 scaled = a / 100 * b + a % 100 * (b / 100) + a % 100 * (b % 100) / 100;
	if (op == op_PercentAdd) return a + scaled;
	if (op == op_PercentSub) return a - scaled - (b < 100 && (a % 100 * b) % 100 != 0);
	return scaled;
}

Value binary(int op, const Value& a, const Value& b) {
	if (op == op_Eq || op == op_Ne) return boolean(equal(a, b) == (op == op_Eq));
	if (op == op_And) return boolean(a.n && b.n);
	if (op == op_Or) return boolean(a.n || b.n);
	if (op == op_Add && a.kind == Kind::Text && b.kind == Kind::Text) return text(a.s + b.s);
	if (op == op_Add && a.kind == Kind::List && b.kind == Kind::List) {
		auto list = valuesOf(a), tail = valuesOf(b);
		list.insert(list.end(), tail.begin(), tail.end());
		return object(Kind::List, move(list));
	}
#ifdef HAS_REAL
	if (fractional(a.kind) || fractional(b.kind)) {
		auto result = floating(op, decimalValue(a), decimalValue(b));
		return result.kind == Kind::Real ? real(decimalValue(result), fractional(a.kind) ? a.kind : b.kind) : result;
	}
#endif
	I64 x = a.n, y = b.n;
	if ((a.kind == Kind::Text || a.kind == Kind::Char) && a.kind == b.kind) { x = wide(a.s).compare(wide(b.s)); y = 0; }
	else if (!integral(a.kind)) throw runtime_error("Ожидалось число");
	bool wideUnsigned = a.kind == Kind::ULong;
	int shift = int(y & (a.kind == Kind::Long || wideUnsigned ? 63 : 31));
	if (wideUnsigned) {
		switch (op) {
		case op_Lt: return boolean(U64(x) < U64(y));
		case op_Le: return boolean(U64(x) <= U64(y));
		case op_Gt: return boolean(U64(x) > U64(y));
		case op_Ge: return boolean(U64(x) >= U64(y));
		case op_Div: case op_Mod:
			if (!y) throw runtime_error("Деление на ноль");
			return number(a.kind, op == op_Div ? U64(x) / U64(y) : U64(x) % U64(y));
		case op_Shr: return number(a.kind, U64(x) >> shift);
		case op_PercentAdd: case op_PercentSub: case op_PercentMul: case op_PercentDiv:
			return number(a.kind, unsignedPercent(op, x, y));
		}
	}
	switch (op) {
	case op_Lt: return boolean(x < y);
	case op_Le: return boolean(x <= y);
	case op_Gt: return boolean(x > y);
	case op_Ge: return boolean(x >= y);
	case op_Add: return number(a.kind, U64(x) + y);
	case op_Sub: return number(a.kind, U64(x) - y);
	case op_Mul: return number(a.kind, U64(x) * y);
	case op_BitAnd: return number(a.kind, x & y);
	case op_BitOr: return number(a.kind, x | y);
	case op_BitXor: return number(a.kind, x ^ y);
	case op_Shl: return number(a.kind, U64(x) << shift);
	case op_Shr: return number(a.kind, x >> shift);
	case op_PercentAdd: case op_PercentSub: case op_PercentMul: case op_PercentDiv:
		return number(a.kind, percent(op, x, y));
	case op_Pow: {
		if (y < 0 && !wideUnsigned) throw runtime_error("Отрицательная степень целого числа");
		U64 factor = x, result = 1, power = y;
		while (power) {
			if (power & 1) result *= factor;
			power >>= 1;
			factor *= factor;
		}
		return number(a.kind, result);
	}
	case op_Div: case op_Mod:
		if (!y) throw runtime_error("Деление на ноль");
		if (x == INT64_MIN && y == -1) throw runtime_error("Переполнение");
		return number(a.kind, op == op_Div ? x / y : x % y);
	default: throw runtime_error("Неизвестная операция");
	}
}

Value integer(const Value& v, Kind target) {
	if (!fractional(v.kind)) return number(target, v.n);
	double x = decimalValue(v);
	if (std::isnan(x)) return number(target, 0);
	if (x >= 0x1p63) return number(target, INT64_MAX);
	if (x <= -0x1p63) return number(target, INT64_MIN);
	return number(target, I64(x));
}

Value parseScalar(std::string_view input, Kind kind) {
	if (kind == Kind::Char) {
		auto s = wide(string(input));
		return s.size() == 1 ? character(s[0]) : Value{Kind::Nil};
	}
	while (!input.empty() && isspace((unsigned char)input.front())) input.remove_prefix(1);
	while (!input.empty() && isspace((unsigned char)input.back())) input.remove_suffix(1);
	if (kind == Kind::Bool) {
		string s(input);
		for (auto& c : s) c = char(tolower((unsigned char)c));
		if (s == "true" || s == "false") return boolean(s == "true");
		return {Kind::Nil};
	}
	if (input.starts_with('+') && input.size() > 1 && input[1] != '-') input.remove_prefix(1);
	if (input.empty()) return {Kind::Nil};
	auto parse = [&](auto& n) {
		auto end = input.data() + input.size();
		auto parsed = std::from_chars(input.data(), end, n);
		return parsed.ec == std::errc{} && parsed.ptr == end;
	};
#ifdef HAS_PARSE_REAL
	if (fractional(kind)) {
		double d;
		return parse(d) ? real(d, kind) : Value{Kind::Nil};
	}
#endif
	if (kind >= Kind::Byte) {
		U64 n;
		if (input.starts_with('-')) {
			I64 signedValue;
			return parse(signedValue) && !signedValue ? number(kind, 0) : Value{Kind::Nil};
		}
		if (parse(n) && U64(number(kind, n).n) == n) return number(kind, n);
	} else {
		I64 n;
		if (parse(n) && number(kind, n).n == n) return number(kind, n);
	}
	return {Kind::Nil};
}

string interpolate(const Value& v, const string& spec) {
	size_t pos = 0;
	bool left = spec[pos] == '<';
	if (left || spec[pos] == '>') ++pos;
	bool zero = spec[pos] == '0';
	auto digits = [&](int max) {
		int n = 0;
		while (pos < spec.size() && isdigit((unsigned char)spec[pos])) {
			n = n * 10 + spec[pos++] - '0';
			if (n > max) throw runtime_error("Слишком большая ширина или точность формата");
		}
		return n;
	};
	int width = digits(1000000), precision = -1;
	if (spec[pos] == '.') { ++pos; precision = digits(999); }
	if (pos < spec.size() && (spec[pos] == 'f' || spec[pos] == 'd' || spec[pos] == 's')) ++pos;
	if (pos != spec.size()) throw runtime_error("Неизвестный формат");
#ifdef HAS_REAL
	string result = fractional(v.kind) ? realString(decimalValue(v), precision, v.kind == Kind::Single) : format(v);
#else
	string result = format(v);
#endif
	int padding = width - int(wide(result).size());
	if (padding > 0) {
		if (zero) result.insert(result.starts_with('-') || result.starts_with('+'), padding, '0');
		else if (left) result.append(padding, ' ');
		else result.insert(0, padding, ' ');
	}
	return result;
}
