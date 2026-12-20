class_name EnemyArt
extends RefCounted
## Pixel masks are authored facing left. Draw the far limbs behind the shell.

const SHELL := [
	"    y     y    ",
	"    yg   gy    ",
	"  p  ggggg  p  ",
	"   pcoogocc p  ",
	"  pcooygoccpp  ",
	" pcoooogooocpp ",
	" pcoocpgpccccp ",
	"  ppppppppppp  ",
	"  pgpepppepgp  ",
	"   ppgpppgpp   ",
	"     y   y     "]
const SPIDER := [
	"     ppppp     ",
	"    plllvlp    ",
	"   plvvmvvlp   ",
	"   plvmmmvvp   ",
	"   pvvvmvvvp   ",
	"    pvpppvp    ",
	"   pppeeeppp   ",
	"   ppemmm e    ",
	"    ppppppp    ",
	"     w   w     "]
const COBRA := [
	" g                   g ",
	" yg       y         gy ",
	"  yg     ygy       gy  ",
	"  ggg   pgggp     ggg  ",
	"   ggtpptttttpppttgg   ",
	"   ptttttaaattttttp    ",
	"  ptaatttgwgtttaaatp   ",
	" ptaatbtttytttbtbaatp  ",
	" ptatbbptttttpbbbtatp  ",
	" ptatbppeptpeppbbtatp  ",
	" ptatbpeeytyeepbbtatp  ",
	"  ptbtptttttttpbtbtp   ",
	"  ptbgptbtttbtpgbbtp   ",
	"   ptbpgtttttgpbbtp    ",
	"    pbpwwpppwwpbpp     ",
	"     pp wrrrw pp       ",
	"       pgrrrgp         ",
	"        pgggp          "]
const INKS := {"p":"151129","o":"fa9050","c":"b4434b","g":"da9549","y":"fff087",
	"e":"ff4c45","l":"c285ff","m":"ff659e","v":"60377e","w":"fff4cc",
	"t":"259487","b":"214160","a":"76f9c8","r":"8f2445"}


static func paint(foe: CaveEnemy) -> void:
	var spider := foe.kind == "spider"
	var mask: Array = COBRA if foe.boss else SPIDER if spider else SHELL
	var scale := 1 if foe.kind == "hatchling" else 2
	var sway := 0 if Settings.reduced_motion else roundi(sin(foe.clock * 6.0) * 2)
	var width := 23 if foe.boss else 15
	var base := -9 if foe.boss else 0
	foe.draw_rect(Rect2(-width, -4, width*2, 8), Color("100f2a99"))
	if foe.boss:
		for i in range(14, -1, -1):
			var pos := Vector2(-foe.facing * (i*2 + 6*sin(i*0.6)), -6 + roundf(5*sin(i*0.5)))
			var size := 10 - i/2
			foe.draw_circle(pos, size+2, Color("151129"))
			foe.draw_circle(pos, size, Color("214160"))
			foe.draw_circle(pos + Vector2.UP*2, size-2, Color("259487"))
			foe.draw_rect(Rect2(pos + Vector2(-2,-size), Vector2(4,3)), Color("ffd579"))
	else:
		for side in [-1,1]:
			for leg in (4 if spider else 3):
				var knee := Vector2(side * (13+leg*2), -16+5*leg+sway)
				var foot := knee + Vector2(4*side, 8-leg)
				foe.draw_polyline(PackedVector2Array([Vector2(0,-8), knee, foot]), Color("161733"), 4)
				foe.draw_rect(Rect2(knee, Vector2(2,2)), Color("e19bff" if spider else "ffd687"))
	for row in mask.size():
		for col in mask[row].length():
			var ink: String = mask[row][col]
			if ink == " ":
				continue
			var color := Color(INKS[ink])
			if ink == "a" and foe.phase > 1:
				color = Color("ffd875" if foe.phase == 2 else "ff8564")
			if foe.flash > 0:
				color = color.lerp(Color.WHITE, 0.72)
			foe.draw_rect(Rect2i((col - width/2)*scale, (row-mask.size())*scale + base + sway, scale, scale), color)
	if not foe.boss:
		foe.draw_rect(Rect2i(-13,-30,26,4), Color("120e24"))
		foe.draw_rect(Rect2i(-12,-29,roundi(24.0*foe.hp/foe.maximum),2), Color("ffc64e" if foe.elite else "ff7664"))
