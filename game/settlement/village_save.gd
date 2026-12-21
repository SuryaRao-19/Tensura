class_name VillageSave
extends RefCounted
## One local exercise profile. No game slot access.
var path := "user://village_practice.json"
var current := Village.new()
var damaged := false
var recovery := false


func read(file: String) -> Village:
	if not FileAccess.file_exists(file):
		return null
	return Village.decode(JSON.parse_string(FileAccess.get_file_as_string(file)))


func load_profile() -> void:
	var primary := read(path)
	damaged = not primary and (FileAccess.file_exists(path) or FileAccess.file_exists(path+".bak"))
	recovery = damaged and read(path+".bak")!=null
	if primary:
		current = primary


func _commit(candidate: Village, restore := false) -> bool:
	var file := FileAccess.open(path+".tmp",FileAccess.WRITE)
	if not file:
		return false
	file.store_string(JSON.stringify(candidate.snapshot()))
	file.close()
	var checked := read(path+".tmp")
	if not checked or checked.snapshot()!=candidate.snapshot():
		return false
	if FileAccess.file_exists(path):
		if restore:
			if DirAccess.copy_absolute(path,path+".damaged."+str(Time.get_ticks_usec()))!=OK:
				return false
		else:
			if DirAccess.copy_absolute(path,path+".bak.tmp")!=OK or not read(path+".bak.tmp"):
				return false
			if DirAccess.rename_absolute(path+".bak.tmp",path+".bak")!=OK:
				return false
	if DirAccess.rename_absolute(path+".tmp",path)!=OK:
		return false
	current = checked
	damaged = false
	recovery = false
	return true


func run(verb: String, id := "", count := 1) -> String:
	if damaged:
		if verb=="recover" and recovery:
			var backup := read(path+".bak")
			if backup and _commit(backup,true):
				return ""
		return "Damaged ledger protected"
	var next := Village.decode(current.snapshot())
	if not next:
		return "Invalid ledger"
	var error := next.act(verb,id,count)
	if error!="":
		return error
	return "" if _commit(next) else "Cannot save. Nothing changed."
