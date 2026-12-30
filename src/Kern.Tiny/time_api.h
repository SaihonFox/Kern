#pragma once
namespace clock_api {
using namespace std::chrono;
constexpr I64 dayMs = 86400000;

I64 ticks() {
	return duration_cast<milliseconds>(steady_clock::now().time_since_epoch()).count();
}

string padded(I64 value, int width) {
	string s = to_string(value);
	if (s.size() < width) s.insert(0, width - s.size(), '0');
	return s;
}

string durationText(I64 value) {
	U64 n = value < 0 ? 0 - U64(value) : U64(value);
	string out;
	auto append = [&](string part) {
		if (!out.empty()) out += ' ';
		out += part;
	};
	for (auto [unit, suffix] : {std::pair{86400000, "d"}, {3600000, "h"}, {60000, "m"}}) {
		if (n >= unit) append(to_string(n / unit) + suffix);
		n %= unit;
	}
	if (n || out.empty()) {
		string seconds = to_string(n / 1000);
		if (n % 1000) {
			seconds += "." + padded(n % 1000, 3);
			while (seconds.back() == '0') seconds.pop_back();
		}
		append(seconds + "s");
	}
	return value < 0 ? "-" + out : out;
}

I64 parseDuration(const string& s) {
	size_t pos = 0;
	bool any = false;
	U64 total = 0;
	while (pos < s.size()) {
		if (isspace((unsigned char)s[pos])) { ++pos; continue; }
		size_t start = pos;
		while (pos < s.size() && (isdigit((unsigned char)s[pos]) || s[pos] == '.')) ++pos;
		char* end;
		string part = s.substr(start, pos - start);
		double n = strtod(part.c_str(), &end);
		if (part.empty() || *end || pos == s.size()) throw runtime_error("Неверная длительность");
		switch (s[pos++]) {
		case 'd': n *= dayMs; break;
		case 'h': n *= 3600000; break;
		case 'm':
			if (s[pos] == 's') ++pos;
			else n *= 60000;
			break;
		case 's': n *= 1000; break;
		default: throw runtime_error("Неизвестная единица времени");
		}
		if (n >= 0x1p63) throw runtime_error("Слишком большая длительность");
		total += U64(nearbyint(n));
		any = true;
	}
	if (!any) throw runtime_error("Пустая длительность");
	return I64(total);
}

struct Date {
	sys_days date;
	year_month_day ymd;
	hh_mm_ss<milliseconds> time;

	explicit Date(I64 ms) : date(floor<days>(sys_time<milliseconds>{milliseconds{ms}})), ymd(date),
		time(sys_time<milliseconds>{milliseconds{ms}} - date) {}
	int y() const { return int(ymd.year()); }
	int m() const { return unsigned(ymd.month()); }
	int d() const { return unsigned(ymd.day()); }
};

Value checkedDate(I64 ms) {
	if (ms < -62135596800000LL || ms > 253402300799999LL) throw runtime_error("Дата вне диапазона");
	return {Kind::Date, ms};
}

string dateText(I64 ms, const string& pattern) {
	Date date(ms);
	auto& t = date.time;
	string out;
	for (size_t i = 0; i < pattern.size();) {
		char c = pattern[i++];
		if (c == '\'' || c == '"') {
			size_t end = pattern.find(c, i);
			if (end == string::npos) throw runtime_error("Незакрытая кавычка в формате даты");
			out += pattern.substr(i, end - i);
			i = end + 1;
			continue;
		}
		int count = 1;
		while (i < pattern.size() && pattern[i] == c) { ++count; ++i; }
		if ((c == 'M' || c == 'd') && count > 2)
			throw runtime_error("--tiny: названия месяцев и дней не поддерживаются");
		switch (c) {
		case 'y': out += padded(count <= 2 ? date.y() % 100 : date.y(), count); break;
		case 'M': out += padded(date.m(), count); break;
		case 'd': out += padded(date.d(), count); break;
		case 'H': out += padded(t.hours().count(), count); break;
		case 'm': out += padded(t.minutes().count(), count); break;
		case 's': out += padded(t.seconds().count(), count); break;
		case 'f': out += (padded(t.subseconds().count(), 3) + "0000").substr(0, count); break;
		default:
			if (isalpha((unsigned char)c) && c != 'T' && c != 'Z') throw runtime_error("--tiny: неизвестный формат даты");
			out.append(count, c);
		}
	}
	return out;
}

Value timeCall(Native key, const Values& a) {
	I64 x = a.empty() ? 0 : a[0].n, y = a.size() < 2 ? 0 : a[1].n;
	auto span = [](U64 ms) -> Value { return {Kind::Duration, I64(ms)}; };
	switch (key) {
	case kern_time_sleep: std::this_thread::sleep_for(milliseconds{x}); return {Kind::Void};
	case kern_time_measure: {
		I64 start = ticks();
		call(a.at(0));
		return span(ticks() - start);
	}
	case stopwatch_stopwatch: return {Kind::Watch, ticks()};
	case stopwatch_elapsed: return span(ticks() - x);
	case duration_from_ms: return span(x);
	case duration_from_seconds: return span(U64(x) * 1000);
	case duration_from_minutes: return span(U64(x) * 60000);
	case duration_from_hours: return span(U64(x) * 3600000);
	case duration_parse: return span(parseDuration(a.at(0).s));
	case duration_total_ms: return {Kind::Long, x};
	case duration_total_seconds: return {Kind::Long, x / 1000};
	case duration_total_minutes: return {Kind::Long, x / 60000};
	case duration_total_hours: return {Kind::Long, x / 3600000};
	case duration_total_days: return {Kind::Long, x / dayMs};
	case duration_add: return span(U64(x) + y);
	case duration_subtract: return span(U64(x) - y);
	case duration_multiply: return span(U64(x) * y);
	case duration_less: return boolean(x < y);
	case duration_less_or_equal: return boolean(x <= y);
	case duration_greater: return boolean(x > y);
	case duration_greater_or_equal: return boolean(x >= y);
	case duration_equal: return boolean(x == y);
	case duration_not_equal: return boolean(x != y);
	case datetime_of: {
		auto component = [&](int i, int max) {
			I64 n = i < a.size() ? a[i].n : 0;
			if (n < 0 || n > max) throw runtime_error("Неверный компонент даты");
			return int(n);
		};
		auto date = year{component(0, 9999)} / component(1, 12) / component(2, 31);
		if (!date.ok()) throw runtime_error("Неверная дата");
		return checkedDate(sys_days(date).time_since_epoch().count() * dayMs +
			((component(3, 23) * 60 + component(4, 59)) * 60 + component(5, 59)) * 1000);
	}
	case datetime_add: return checkedDate(I64(U64(x) + y));
	case datetime_subtract: return span(x - y);
	case datetime_format: return text(dateText(x, a.at(1).s));
	case datetime_add_months: {
		if (y < -120000 || y > 120000) throw runtime_error("Недопустимое число месяцев");
		Date before(x);
		auto date = before.ymd + months{int(y)};
		if (!date.ok()) date = date.year() / date.month() / last;
		return checkedDate(x + (sys_days(date) - before.date).count() * dayMs);
	}
	case datetime_year: return {Kind::Long, Date(x).y()};
	case datetime_month: return {Kind::Long, Date(x).m()};
	case datetime_day: return {Kind::Long, Date(x).d()};
	case datetime_hour: return {Kind::Long, Date(x).time.hours().count()};
	case datetime_minute: return {Kind::Long, Date(x).time.minutes().count()};
	case datetime_second: return {Kind::Long, Date(x).time.seconds().count()};
	case datetime_weekday: return {Kind::Long, weekday(Date(x).date).iso_encoding()};
	default: throw runtime_error("Неизвестная функция времени");
	}
}
}
using clock_api::durationText;
using clock_api::dateText;
