#pragma once

// У каждой задачи свой стек VM. Захваченные ячейки и объекты разделяются.
template<class Work>
Value launch(Work work) {
	auto task = object(Kind::Task);
	task.node().task = std::async(std::launch::async, move(work)).share();
	return task;
}

Value waitFor(const Value& task) {
	if (task.kind != Kind::Task) throw runtime_error("await ожидает задачу");
	return task.node().task.get();
}

Value acquire(Value owner, Native mode) {
	auto guard = object(Kind::Guard, {owner});
	auto& node = owner.node();
	std::unique_lock lock(node.gate);
	auto thread = std::this_thread::get_id();
	node.changed.wait(lock, [&] {
		if (mode == mutex_guard && node.ownerThread == thread) return true;
		return !node.writers && (!node.readers || mode == rw_lock_read);
	});
	if (mode == rw_lock_read) ++node.readers;
	else {
		++node.writers;
		node.ownerThread = thread;
	}
	guard.node().mode = mode;
	return guard;
}

Values snapshot(const Value& list) {
	std::lock_guard lock(list.node().gate);
	return list.node().items;
}

Value parallel(Native key, const Values& args) {
	bool range = key == parallel_for_range, reduce = key == parallel_reduce;
	auto input = range ? Values{} : snapshot(args.at(0));
	size_t count = range ? size_t(std::max<I64>(0, args.at(1).n - args[0].n)) : input.size();
	size_t workers = std::min<size_t>(count, std::max(1u, std::thread::hardware_concurrency()));
	Values output(key == parallel_map ? count : 0);
	Value total = reduce ? args.at(1) : Value{Kind::Void};
	Values jobs;
	for (size_t w = 0; w < workers; ++w) {
		jobs.push_back(launch([&, w, local = total]() mutable {
			for (size_t i = w * count / workers; i < (w + 1) * count / workers; ++i) {
				Value item = range ? Value{Kind::Int, args[0].n + I64(i)} : input[i];
				if (reduce) local = call(args.back(), {local, item});
				else {
					auto result = call(args.back(), {item});
					if (key == parallel_map) output[i] = move(result);
				}
			}
			return local;
		}));
	}
	for (auto& job : jobs) {
		auto partial = waitFor(job);
		if (reduce) total = call(args.back(), {total, partial});
	}
	return key == parallel_map ? object(Kind::List, move(output)) : total;
}

Value threadCall(Native key, const Values& a) {
	switch (key) {
	case kern_core_delay:
		return launch([ms = a.at(0).n] {
			if (ms < 0) throw runtime_error("Отрицательная задержка");
			std::this_thread::sleep_for(std::chrono::milliseconds(ms));
			return Value{Kind::Void};
		});
	case thread_run: return launch([fn = a.at(0)] { return call(fn); });
	case thread_spawn: {
		auto worker = launch([fn = a.at(0)] {
			try { return object(Kind::Result, {call(fn)}, 0); }
			catch (const std::exception& e) { return object(Kind::Result, {text(e.what())}, 1); }
		});
		worker.kind = Kind::Worker;
		return worker;
	}
	case worker_wait: {
		auto task = a.at(0);
		task.kind = Kind::Task;
		return task;
	}
	case tasks_all: return launch([items = snapshot(a.at(0))] {
		Values result;
		for (auto& item : items) result.push_back(waitFor(item));
		return object(Kind::List, move(result));
	});
	case parallel_each: case parallel_map: case parallel_reduce: case parallel_for_range:
		return launch([key, a] { return parallel(key, a); });
	case mutex_mutex: case amutex_amutex: case rw_lock_rw_lock: return object(Kind::Lock);
	case mutex_guard: case rw_lock_read: case rw_lock_write: return acquire(a.at(0), key);
	case amutex_lock: return launch([owner = a.at(0)] { return acquire(owner, amutex_lock); });
	case lock_guard_dispose:
		if (a.at(0).kind != Kind::Guard) throw runtime_error("Ожидался lock_guard");
		a[0].node().release();
		return {Kind::Void};
	case shared_shared: case atomic_atomic: return object(Kind::Shared, {a.at(0)});
	case conc_list_conc_list: case conc_queue_conc_queue: return object(Kind::List);
	case conc_dict_conc_dict: return object(Kind::Dictionary);
	case conc_list_snapshot: return object(Kind::List, snapshot(a.at(0)));
	}

	auto& node = a.at(0).node();
	std::lock_guard lock(node.gate);
	auto& items = node.items;
	switch (key) {
	case atomic_increment: {
		auto& value = items.at(0);
		value.n = I64(U64(value.n) + 1);
		return value;
	}
	case shared_get: case atomic_value: return items.at(0);
	case shared_set: items.at(0) = a.at(1); break;
	case conc_queue_push: case conc_list_add: items.push_back(a.at(1)); break;
	case conc_list_len: return {Kind::Int, I64(items.size())};
	case conc_queue_pop: {
		if (items.empty()) return {Kind::Nil};
		auto front = move(items.front());
		items.erase(items.begin());
		return front;
	}
	case conc_dict_get: case conc_dict_update: {
		size_t i = 0;
		while (i < items.size() && !equal(items[i], a.at(1))) i += 2;
		bool found = i < items.size();
		if (key == conc_dict_get) return found ? items[i + 1] : Value{Kind::Nil};
		auto value = call(a.at(3), {found ? items[i + 1] : a.at(2)});
		if (found) items.at(i + 1) = value;
		else items.insert(items.end(), {a.at(1), value});
		return value;
	}
	default: throw runtime_error("Неизвестный вызов kern.threading");
	}
	return {Kind::Void};
}
