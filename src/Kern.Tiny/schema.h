#pragma once
// Формат описаний для статических и создаваемых во время выполнения типов.
struct Annotation { string name; Values args; };
using Attributes = std::vector<Annotation>;
struct FieldData { string name; int slot; string type; Attributes attributes; };
struct MethodData { string name; int id; bool instance; Attributes attributes; Value closure; };
struct PropertyData { string name; Value getter, setter; };
struct Schema {
	int id = -1, size = 0, ctor = -1;
	bool unit = false, built = false;
	string name;
	Attributes attributes;
	std::vector<FieldData> fields;
	std::vector<MethodData> methods;
	std::vector<PropertyData> properties;
};
Schema schemas[std::size(fieldCounts)];
