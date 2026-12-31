#pragma once
// В Kern индексы строки считают кодовые единицы UTF-16.
std::wstring wide(const string& s) {
	if (s.empty()) return {};
	int size = MultiByteToWideChar(CP_UTF8, 0, s.data(), int(s.size()), nullptr, 0);
	std::wstring result(size, 0);
	if (!MultiByteToWideChar(CP_UTF8, 0, s.data(), int(s.size()), result.data(), size))
		throw runtime_error("Не удалось прочитать строку UTF-8");
	return result;
}

string utf8(const std::wstring& s) {
	if (s.empty()) return {};
	int size = WideCharToMultiByte(CP_UTF8, 0, s.data(), int(s.size()), nullptr, 0, nullptr, nullptr);
	string result(size, 0);
	if (!WideCharToMultiByte(CP_UTF8, 0, s.data(), int(s.size()), result.data(), size, nullptr, nullptr))
		throw runtime_error("Не удалось прочитать строку UTF-16");
	return result;
}

Value character(wchar_t c) {
	return {Kind::Char, c, utf8(std::wstring(1, c))};
}

void checkWrite(const Node& list, const Value& value) {
	if (list.guard >= 0 && !matches(value, list.guard))
		throw runtime_error("Тип значения несовместим с типом элемента списка");
}

Value listCall(Native key, const Values& args) {
	auto& list = args.at(0);
	if (key == list_len || key == list_add) {
		std::lock_guard lock(list.node().gate);
		auto& items = list.node().items;
		if (key == list_len) return {Kind::Int, I64(items.size())};
		checkWrite(list.node(), args.at(1));
		items.push_back(args.at(1));
		return {Kind::Void};
	}
	auto items = valuesOf(list);
	auto& param = args.at(1);
	if (key == list_contains) {
		for (auto& item : items) if (equal(item, param)) return boolean(true);
		return boolean(false);
	}
	if (key == list_map) {
		for (auto& item : items) item = call(param, {item});
		return object(Kind::List, move(items));
	}
	string out;
	for (size_t i = 0; i < items.size(); ++i) {
		if (i) out += param.s;
		out += format(items[i]);
	}
	return text(move(out));
}

// span хранит исходный список и смещение. Запись через срез видна всем владельцам списка.
Value spanCall(Native key, const Values& args) {
	auto& view = args.at(0);
	if (key == span_create) {
		auto& source = view.node();
		std::lock_guard lock(source.gate);
		I64 size = source.items.size();
		I64 start = args.size() > 1 ? args.at(1).n : 0;
		I64 count = args.size() > 1 ? args.at(2).n : size;
		if (start < 0 || count < 0 || start > size - count) throw runtime_error("span: недопустимый диапазон");
		return object(Kind::Span, {view, {Kind::Int, start}}, count);
	}
	if (key == span_len) return {Kind::Int, view.n};
	if (key == span_empty) return boolean(view.n == 0);
	auto& info = view.node().items;
	auto& source = info.at(0).node();
	std::lock_guard lock(source.gate);
	auto start = info.at(1).n;
	if (key == span_list) {
		if (start + view.n > I64(source.items.size())) throw runtime_error("span: список стал короче среза");
		auto first = source.items.begin() + start;
		return object(Kind::List, Values(first, first + view.n));
	}
	auto i = args.at(1).n;
	if (i < 0) i += view.n;
	if (i < 0 || i >= view.n) throw runtime_error("span: индекс вне среза");
	auto& item = source.items.at(start + i);
	if (key == span_get) return item;
	checkWrite(source, args.at(2));
	item = args.at(2);
	return {Kind::Void};
}

size_t findKey(const Values& entries, const Value& key) {
	for (size_t i = 0; i < entries.size(); i += 2)
		if (equal(entries[i], key)) return i;
	return entries.size();
}

void putEntry(Values& entries, const Value& key, const Value& value) {
	size_t pos = findKey(entries, key);
	if (pos == entries.size()) entries.insert(entries.end(), {key, value});
	else entries.at(pos + 1) = value;
}

Value dictionary(int op, const Value& dict, const Value& key = {}, const Value& value = {}) {
	if (dict.kind != Kind::Dictionary) throw runtime_error("Ожидался словарь");
	Values source;
	if (op == op_DictMerge) source = valuesOf(key);
	std::lock_guard lock(dict.node().gate);
	auto& entries = dict.node().items;
	switch (op) {
	case op_DictClone: return object(Kind::Dictionary, entries);
	case op_DictEmpty: return boolean(entries.empty());
	case op_DictMerge:
		for (size_t i = 0; i < source.size(); i += 2) putEntry(entries, source[i], source.at(i + 1));
		return dict;
	case op_DictSet: putEntry(entries, key, value); return dict;
	}
	size_t index = findKey(entries, key);
	if (index == entries.size()) {
		if (op == op_DictTake) return {};
		if (op == op_SafeIndex) return {Kind::Nil};
		throw runtime_error("Ключ отсутствует в словаре");
	}
	auto result = entries.at(index + 1);
	if (op == op_DictTake) entries.erase(entries.begin() + index, entries.begin() + index + 2);
	return result;
}

Value dictCall(Native key, const Values& args) {
	auto entries = valuesOf(args.at(0));
	if (key == dict_len) return {Kind::Int, I64(entries.size() / 2)};
	if (key == dict_keys) {
		Values keys;
		for (size_t i = 0; i < entries.size(); i += 2) keys.push_back(entries[i]);
		return object(Kind::List, move(keys));
	}
	size_t index = findKey(entries, args.at(1));
	if (key == dict_contains_key) return boolean(index < entries.size());
	return index == entries.size() ? args.at(2) : entries.at(index + 1);
}

Value indexed(int op, const Value& target, const Value& key, const Value& item) {
	if (target.kind == Kind::Dictionary) return dictionary(op, target, key);
	I64 index = key.n;
	if (target.kind == Kind::Text) {
		auto s = wide(target.s);
		if (index < 0) index += I64(s.size());
		if (index >= 0 && index < I64(s.size())) return character(s[index]);
	}
	else if (target.kind == Kind::Array || target.kind == Kind::List) {
		std::lock_guard lock(target.node().gate);
		auto& items = target.node().items;
		if (index < 0) index += I64(items.size());
		if (index >= 0 && index < I64(items.size())) {
			if (op == op_ListSet) {
				checkWrite(target.node(), item);
				items[index] = item;
			}
			return items[index];
		}
	}
	if (op == op_SafeIndex) return {Kind::Nil};
	throw runtime_error("Индекс за границами коллекции");
}

bool contains(const Values& range, I64 n) {
	I64 step = range.at(2).n;
	bool start = range[0].kind != Kind::Nil, end = range[1].kind != Kind::Nil;
	I64 a = range[0].n, b = range[1].n;
	if (!step) throw runtime_error("Шаг диапазона равен нулю");
	if (start && (step > 0 ? n < a : n > a)) return false;
	if (end && (step > 0 ? n > b : n < b)) return false;
	if (end && n == b && !range.at(3).n) return false;
	if (!start && !end) return true;
	I64 origin = start ? a : b;
	U64 distance = origin <= n ? U64(n) - origin : U64(origin) - n;
	return distance % (step > 0 ? U64(step) : 0 - U64(step)) == 0;
}

Value slice(const Value& source, const Value& start, const Value& end, I64 step, bool inclusive) {
	bool str = source.kind == Kind::Text;
	std::wstring input = str ? wide(source.s) : L"";
	Values data = str ? Values{} : valuesOf(source);
	I64 count = I64(str ? input.size() : data.size());
	auto normalize = [count](I64 n) { return n < 0 ? n + count : n; };
	bool reverse = step < 0;
	I64 from = reverse ? count - 1 : 0, to = reverse ? -1 : count;
	if (start.kind != Kind::Nil) from = normalize(start.n);
	if (end.kind != Kind::Nil) {
		to = normalize(end.n);
		if (to < 0 || to > count || ((reverse || inclusive) && to == count))
			throw runtime_error("Конец среза вне границ коллекции");
		if (inclusive) to += reverse ? -1 : 1;
	}
	if (!step || (from < 0 && start.kind != Kind::Nil) ||
		(reverse ? from >= count || from < to : from > to) || step < INT32_MIN || step > INT32_MAX)
		throw runtime_error("Неверные границы или шаг среза");
	std::wstring chars;
	Values result;
	for (I64 i = from; reverse ? i > to : i < to; i += step) {
		if (str) chars += input.at(i);
		else result.push_back(data.at(i));
	}
	return str ? text(utf8(chars)) : object(Kind::List, move(result));
}
