#pragma once
namespace reflection {
Value describe(Kind kind, std::shared_ptr<Schema> schema, I64 index = 0) {
	auto v = object(kind, {}, index);
	v.node().schema = move(schema);
	return v;
}

Value type(const TypeRef& ref) {
	auto schema = ref.id < 0 ? std::make_shared<Schema>() : std::make_shared<Schema>(schemas[ref.id]);
	if (ref.id < 0) schema->name = ref.name.substr(ref.name.find_last_of('.') + 1);
	else if (schema->name.empty()) { schema->id = ref.id; schema->name = shapes[ref.id].name; }
	schema->built = true;
	auto result = describe(Kind::Type, move(schema));
	result.node().types = ref.args;
	return result;
}

Value typeOf(const Value& v) {
	if (v.kind == Kind::Object || v.kind == Kind::Unit)
		return type({int(v.n), shapes[v.n].name, v.node().types});
	if (v.kind == Kind::Dynamic) return describe(Kind::Type, v.node().schema);
	const char* names[] = {"none","nil","void","bool","char","i8","i16","i32","i64","u8","u16","u32","u64","f16","f32","f64","str"};
	if (v.kind <= Kind::Text) return type({-1, names[int(v.kind)]});
	switch (v.kind) {
	case Kind::Type: return type({-1, "type"});
	case Kind::List: return type({-1, "list", v.node().types});
	case Kind::Array: return type({-1, "array", v.node().types});
	case Kind::Dictionary: return type({-1, "dict", v.node().types});
	case Kind::Range: return type({-1, "range"});
	default: return type({-1, "object"});
	}
}

Value annotation(const Annotation& a) {
	auto v = object(Kind::Attribute, a.args);
	v.s = a.name;
	return v;
}

Value attributes(const Attributes& source) {
	Values list;
	for (auto& a : source) list.push_back(annotation(a));
	return object(Kind::List, move(list));
}

Value named(const Values& args, const string& name) {
	for (size_t i = 0; i + 1 < args.size(); ++i) {
		if (args[i].kind != Kind::Text || args[i].s != name) continue;
		if (args[++i].s == "=") ++i;
		if (i < args.size() && args[i].kind != Kind::Nil && args[i].kind != Kind::None)
			return text(format(args[i]));
	}
	return {Kind::Nil};
}

Value instantiate(const Value& attribute) {
	for (auto& schema : schemas) {
		if (schema.name.empty() || _wcsicmp(wide(schema.name).c_str(), wide(attribute.s).c_str())) continue;
		Values items(schema.size);
		auto args = valuesOf(attribute);
		size_t pos = 0;
		for (size_t i = 0; i < args.size(); ++i) {
			if (i + 2 < args.size() && args[i + 1].s == "=") {
				auto it = std::find_if(schema.fields.begin(), schema.fields.end(),
					[&](const FieldData& f) { return f.name == args[i].s; });
				if (it != schema.fields.end()) {
					items.at(it->slot) = args[i + 2];
					i += 2;
					continue;
				}
			}
			if (pos < schema.fields.size()) items.at(schema.fields[pos++].slot) = args[i];
		}
		return object(schema.unit ? Kind::Unit : Kind::Object, move(items), schema.id);
	}
	throw runtime_error("Не найден тип атрибута " + attribute.s);
}

Value create(const std::shared_ptr<Schema>& schema, Values args) {
	auto& t = *schema;
	if (t.ctor < 0 && args.size() != t.size) throw runtime_error("Неверное число полей");
	auto v = object(t.id < 0 ? Kind::Dynamic : t.unit ? Kind::Unit : Kind::Object,
		t.ctor < 0 ? move(args) : Values(t.size), t.id);
	v.node().schema = schema;
	if (t.ctor >= 0) {
		args.insert(args.begin(), v);
		invoke(t.ctor, move(args));
	}
	return v;
}

Value dispatch(Native key, const Values& a) {
	if (key == reflect_module_attributes) return attributes(moduleAttributes);
	auto& self = a.at(0);
	switch (key) {
	case reflect_find_type:
		for (int i = 0; i + 1 < std::size(shapes); ++i) {
			auto& shape = shapes[i];
			if (self.s == shape.name || (shape.full && self.s == shape.full))
				return type({i, shape.name});
		}
		return {Kind::Nil};
	case reflect_types_with_attribute: {
		Values list;
		for (auto& schema : schemas)
			if (std::any_of(schema.attributes.begin(), schema.attributes.end(),
				[&](const Annotation& attr) { return attr.name == self.s; }))
				list.push_back(type({schema.id, schema.name}));
		return object(Kind::List, move(list));
	}
	case reflect_define_type: {
		auto schema = std::make_shared<Schema>();
		schema->name = self.s;
		return describe(Kind::Type, move(schema));
	}
	case attribute_info_matches: return boolean(self.s == a.at(1).s);
	case attribute_info_named: return named(valuesOf(self), a.at(1).s);
	case attribute_info_args: return object(Kind::List, valuesOf(self));
	case attribute_info_instantiate: return instantiate(self);
	}

	auto schema = self.node().schema;
	if (!schema) throw runtime_error("Нет описания типа");
	auto& t = *schema;
	if (key == type_builder_build || key == type_builder_field || key == type_builder_as_unit ||
		key == type_builder_property || key == type_builder_method) {
		std::lock_guard lock(self.node().gate);
		if (t.built) throw runtime_error("Тип уже создан");
		if (key == type_builder_build) t.built = true;
		else if (key == type_builder_as_unit) t.unit = true;
		else if (key == type_builder_field) {
			auto fieldType = a.at(2).node().schema;
			if (!fieldType) throw runtime_error("Ожидался тип поля");
			t.fields.push_back({a.at(1).s, t.size++, fieldType->name});
		}
		else if (key == type_builder_method) t.methods.push_back({a.at(1).s, -1, true, {}, a.at(4)});
		else t.properties.push_back({a.at(1).s, a.at(3), a.at(4)});
		return self;
	}
	switch (key) {
	case object_name: return text(t.name);
	case object_args: {
		Values args;
		for (auto& arg : self.node().types) args.push_back(type(arg));
		return object(Kind::List, move(args));
	}
	case object_create: return create(schema, valuesOf(a.at(1)));
	case object_fields: {
		Values list;
		for (size_t i = 0; i < t.fields.size(); ++i) list.push_back(describe(Kind::Field, schema, i));
		return object(Kind::List, move(list));
	}
	case object_attribute:
		for (auto& attr : t.attributes) if (attr.name == a.at(1).s) return annotation(attr);
		return {Kind::Nil};
	case object_get_method:
		for (size_t i = 0; i < t.methods.size(); ++i)
			if (t.methods[i].name == a.at(1).s) return describe(Kind::Method, schema, i);
		return {Kind::Nil};
	case object_get_property:
		for (size_t i = 0; i < t.properties.size(); ++i)
			if (t.properties[i].name == a.at(1).s) return describe(Kind::Property, schema, i);
		return {Kind::Nil};
	case object_get:
		for (auto& f : t.fields) if (f.name == a.at(2).s) return load(a.at(1), f.slot);
		for (auto& p : t.properties) if (p.name == a.at(2).s) return call(p.getter, {a.at(1)});
		throw runtime_error("Поле или свойство не найдено");
	case field_info_name: return text(t.fields.at(self.n).name);
	case field_info_get: return load(a.at(1), t.fields.at(self.n).slot);
	case field_info_type: return type({-1, t.fields.at(self.n).type});
	case field_info_attributes: return attributes(t.fields.at(self.n).attributes);
	case property_info_get: return call(t.properties.at(self.n).getter, {a.at(1)});
	case property_info_set: return call(t.properties.at(self.n).setter, {a.at(1), a.at(2)});
	case method_info_name: return text(t.methods.at(self.n).name);
	case method_info_attributes: return attributes(t.methods.at(self.n).attributes);
	case method_info_call: {
		auto& method = t.methods.at(self.n);
		auto args = valuesOf(a.at(2));
		if (method.instance) args.insert(args.begin(), a.at(1));
		return method.id < 0 ? call(method.closure, move(args)) : invoke(method.id, move(args));
	}
	default: throw runtime_error("Неизвестный вызов рефлексии");
	}
}
}
