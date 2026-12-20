class_name Definition
extends Resource
## Stable ID and deeply read-only source data. Registry never exposes its indexes.

var id: String:
	get: return _data.id
var _data: Dictionary


func _init(row: Dictionary) -> void:
	_data = row.duplicate(true)
	_freeze(_data)


func field(key: String) -> Variant:
	return _data.get(key)


func _freeze(value: Variant) -> void:
	if value is Dictionary:
		for child: Variant in value.values():
			_freeze(child)
		value.make_read_only()
	elif value is Array:
		for child: Variant in value:
			_freeze(child)
		value.make_read_only()
