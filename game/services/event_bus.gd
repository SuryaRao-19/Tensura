extends Node

signal damage_applied(source_id: StringName, target_id: StringName, amount: int)
signal enemy_defeated(enemy_id: StringName)
signal skill_unlocked(skill_id: StringName)
signal quest_updated(quest_id: StringName, stage: StringName)
signal checkpoint_loaded(slot: int)
signal volume_changed(percent: int)
signal presentation_changed()
