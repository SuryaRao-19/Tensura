class_name Trail
extends CaveMap

@export var theme := "jura"
@export var features: Array[Vector3i] = []
# Third component indexes an authored obstacle or landmark, relative to center row.
const MARKS := ["C","~","B","A","F","X"]
const GROVE_TURN := Vector2(352,58)
var middle: int


func _ready() -> void:
	var row := Registry.lookup("maps",map_id)
	var cols := int(row.field("width_tiles"))/2
	var rows := int(row.field("height_tiles"))/2
	middle = rows/2
	for j in rows:
		var line := ""
		for i in cols:
			var mark := "."
			if j==0 or j==rows-1 or i==0 or i==cols-1 or abs(j-middle)>5:
				mark = "~" if theme=="marsh" and i>0 and i<cols-1 else "#"
			if j==middle:
				if i==2:
					mark = "E"
				elif i==cols-3:
					mark = ">"
			for feature: Vector3i in features:
				if feature.x==i and j==middle+feature.y:
					mark = MARKS[feature.z]
			if map_id=="secret_grove" and j==middle-2 and i>0 and i<cols-1:
				mark = "g" if i==10 else "C"
			line += mark
		plan.append(line)
	terrain = RoadArt.new().paint(plan,theme,map_id)
	east = "next"
	super._ready()
	for key: String in ["E",">"]:
		var marker := Marker2D.new()
		marker.name = "entry" if key=="E" else "Departure"
		marker.position = points[key]
		add_child(marker)


func walkable(cell: Vector2i,slime := true) -> bool:
	return super.walkable(cell,slime) and plan[cell.y>>1][cell.x>>1] not in ["B","A","F","X"]


func task_point(n: int,count: int) -> Vector2:
	var x := 128+int((size.x-256)*(n+1.0)/(count+1))
	return Vector2(x,points["E"].y+(-64 if n%2==0 else 64))


func aside_point(index: int) -> Vector2:
	return points["E"]+[Vector2(86,-18),Vector2(30,60),Vector2(-24,-44)][index]


func request_point(id: String) -> Vector2:
	# A road can carry two different letters. Keep them away from both exits and story markers.
	if id=="roots":
		return Vector2(344,144)
	var x := 0.66 if id in ["scout","watch","supper"] else 0.44
	return Vector2(roundf(size.x*x),points.E.y)
