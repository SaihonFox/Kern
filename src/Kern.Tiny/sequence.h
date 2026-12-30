#pragma once

// У каждого представления свой курсор. Источник и уже вычисленные элементы общие.
struct Sequence {
	Values cache;
	std::unique_ptr<Frame> frame;
	Native operation = managed;
	Value source, callback;
	I64 remaining = 0;
	bool finished = false, running = false;
	std::recursive_mutex gate;
	bool pull(Value& item);
};

Value sequenceView(std::shared_ptr<Sequence> core) {
	auto view = object(Kind::Sequence);
	view.node().sequence = move(core);
	return view;
}

Sequence& sequenceOf(const Value& view) {
	auto& core = view.node().sequence;
	if (!core) throw runtime_error("Ожидалась последовательность");
	return *core;
}

bool nextItem(const Value& view, Value& item) {
	auto& core = sequenceOf(view);
	std::lock_guard lock(core.gate);
	auto& cursor = view.node().cursor;
	if (cursor == core.cache.size()) {
		if (core.finished) return false;
		if (core.running) throw runtime_error("Повторный вход в генератор");
		core.running = true;
		Value value;
		core.finished = !core.pull(value);
		core.running = false;
		if (core.finished) {
			core.frame.reset();
			core.source = core.callback = {};
			return false;
		}
		core.cache.push_back(move(value));
	}
	item = core.cache.at(cursor++);
	return true;
}

bool Sequence::pull(Value& item) {
	if (frame) {
		item = frame->run();
		return frame->yielded;
	}
	if (operation == seq_take && remaining <= 0) return false;
	while (nextItem(source, item)) {
		if (operation == seq_skip && remaining > 0) { --remaining; continue; }
		if (operation == seq_filter && !call(callback, {item}).n) continue;
		if (operation == seq_map) item = call(callback, {item});
		if (operation == seq_take) --remaining;
		return true;
	}
	return false;
}

Value seqCall(Native key, const Values& args) {
	auto& seq = args.at(0);
	if (key == seq_next) {
		Value item;
		return nextItem(seq, item) ? item : Value{Kind::Nil};
	}
	auto view = sequenceView(seq.node().sequence);
	if (key == seq_iter) return view;
	if (key == seq_len || key == seq_to_list) {
		Value item;
		while (nextItem(view, item)) {}
		auto& items = sequenceOf(view).cache;
		if (items.size() > INT32_MAX) throw runtime_error("Слишком длинная последовательность");
		return key == seq_len ? Value{Kind::Int, I64(items.size())} : object(Kind::List, items);
	}
	auto core = std::make_shared<Sequence>();
	core->operation = key;
	core->source = move(view);
	if (key == seq_map || key == seq_filter) core->callback = args.at(1);
	else core->remaining = args.at(1).n;
	return sequenceView(move(core));
}
