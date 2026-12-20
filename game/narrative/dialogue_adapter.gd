class_name DialogueAdapter
extends RefCounted
## Only call with compiled, reviewed resources. Story outcomes belong to the caller.

func opening(resource: DialogueResource, cue: String) -> DialogueLine:
	if not resource.get_cues().has(cue):
		return null
	return await resource.get_next_dialogue_line(cue)


func choose(resource: DialogueResource, line: DialogueLine, choice: int) -> DialogueLine:
	if choice < 0 or choice >= line.responses.size():
		return null
	return await resource.get_next_dialogue_line(line.responses[choice].next_id)
