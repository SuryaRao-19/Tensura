"""Bake the cave and arena plans into original pixel atlases. Optional art tool, Pillow 12+."""
import math
import random
from pathlib import Path

from PIL import Image, ImageDraw

GAME = Path(__file__).resolve().parents[1] / 'game'
ART = GAME / 'assets/cavern'
NAMES = ['Cave Entrance', 'Mirror Pool', 'Echo Depths', 'Sealed Chamber']
NOTES = ['A spring runs beneath the stone.', 'Ripples converge at a single point.',
         'The hollow wall hums in reply.', 'A slow pulse stirs the air.']
COLORS = ['48f3e2', '67ccff', 'cd8bff', 'ffa34a']
rng = random.Random(2143)
rand = rng.randint
pick = rng.choice


def crystal(d, x, y, size, hue):
    """Three faces per shard, with dark roots and a white edge."""
    for shift, lean, factor in [(0, 2, 1), (-7, -8, .62), (7, 9, .49), (2, -4, .4)]:
        u, v = x + shift, y + rand(-2, 2)
        h = int(size * factor)
        w = max(3, h // 5)
        tip = (u + lean, v - h)
        left = (u - w + lean, v - h * 3 // 4)
        right = (u + w + lean, v - h * 3 // 4)
        mid = (tip[0] + 1, v - h * 2 // 3)
        d.polygon([(u - w, v), left, tip, right, (u + w, v)], '#364688')
        d.polygon([(u - w, v), left, mid, (u, v - 2)], '#' + hue)
        d.polygon([tip, left, mid, right], '#cefff6')
        d.line([tip, right, (u + w, v - 4)], '#' + hue)
        d.line([left, (u - w, v - 3)], '#c5fffe')


def rock(d, x, y, w, h, tones):
    a, b, c = tones
    points = [(x-w, y), (x-w+2, y-h+3), (x-w//2, y-h), (x+w-3, y-h+1),
              (x+w, y-3), (x+w-4, y+1), (x-2, y+2)]
    d.polygon(points, a)
    d.polygon([*points[:4], (x+w-5, y-h//2), (x, y-h//2+1)], b)
    d.line(points[1:4], c)


def bake(number, key, rows, previous, following):
    w, h = len(rows[0]) * 32, len(rows) * 32
    assert all(len(row)*32 == w for row in rows)
    img = Image.new('RGB', (w, h), '#1c2242')
    d = ImageDraw.Draw(img)
    hue = COLORS[number]
    cells = [(x*32, y*32, c) for y, row in enumerate(rows) for x, c in enumerate(row)]
    def cell(x, y):
        return rows[y//32][x//32] if 0 <= y < h and 0 <= x < w else '#'

    # Broken slate plates and mineral veins. The ochre stones trace the main route.
    for y in range(-4, h+6, 9):
        for x in range(rand(-18, 0), w+20, 17):
            route = cell(x, y) in ':E<>'
            base = pick(['#64516a', '#665668', '#735d69']) if route else pick(
                ['#354263', '#384867', '#364565', '#394866', '#344260'])
            l, r = x-rand(8, 12), x+rand(8, 13)
            d.polygon([(l, y-2), (l+4, y-5), (r-3, y-5), (r, y+1), (r-4, y+5),
                       (l+2, y+5)], base)
            d.line((l+4, y-4, r-5, y-4), '#806c76' if route else '#465575')
            for _ in range(3):
                v, u = rand(y-3, y+3), rand(l, r)
                d.line((u, v, u+rand(1, 3), v), pick(['#526184', '#2b3658', base]))
    # Pools, mineral shelves and timber footbridges.
    for x, y, c in cells:
        if c == '~':
            d.rectangle((x, y, x+31, y+31), '#0b4367')
            for dx, dy in [(1, 0), (0, 1), (-1, 0), (0, -1)]:
                if cell(x+dx*32, y+dy*32) in '~=':
                    continue
                for a in range(32):
                    for b, shade in enumerate(['#141e40', '#4598ab', '#74d6d1', '#287f98', '#1e6886', '#175777']):
                        offset = b + (rand(0, 2) if b >= 3 else 0)
                        u = a if dx == 0 else (31-offset if dx > 0 else offset)
                        v = a if dy == 0 else (31-offset if dy > 0 else offset)
                        d.point((x+u, y+v), shade)
            for _ in range(15):
                u, v = x+rand(1, 25), y+rand(2, 29)
                d.line((u, v, u+rand(1, 6), v), pick(['#17658a', '#1e7394', '#12395a']))
        if c == '=':
            vertical = cell(x, y-32) == '=' or cell(x, y+32) == '='
            planks = Image.new('RGB', (32, 32), '#221c3a')
            p = ImageDraw.Draw(planks)
            for u in range(0, 32, 8):
                p.rectangle((u, 1, u+6, 30), pick(['#996355', '#af755a', '#a46b59']))
                p.line((u+1, 2, u+1, 29), '#d99b67')
                p.line((u+4, 5, u+4, 18), '#784749')
                for v in [3, 27]:
                    p.rectangle((u+3, v, u+4, v+1), '#483349')
            img.paste(planks.transpose(Image.Transpose.ROTATE_90) if vertical else planks, (x, y))
    # Terraced rock faces with moss and luminous fungi at the foot of the cliffs.
    for x, y, c in cells:
        if c not in '#g':
            continue
        width = 16 if c == 'g' else 32
        d.rectangle((x, y, x+width-1, y+31), '#0b1229')
        if cell(x, y+32) != '#' and c != 'g':
            for level in (32, 22, 12):
                for u in range(x+4, x+32, 10):
                    rock(d, u, y+level, rand(5, 9), rand(10, 15),
                         ('#191d3b', '#31335c', '#50527e'))
            for u in range(x, x+32):
                height = rand(1, 4) + int(3*math.sin(u*.34))
                d.line((u, y, u, y+height), '#255365')
                if rand(0, 3) == 0:
                    d.line((u, y+height, u, y+height+rand(1, 9)), '#36918d')
        else:
            for u in range(x, x+width, 8):
                for v in range(y+8, y+32, 10):
                    rock(d, u+4, v, 6, 8, ('#101830', '#171e3b', '#20284a'))
    glows = []
    for x, y, c in cells:
        if c == '#':
            continue
        if c == 'C':
            d.ellipse((x-2, y+12, x+33, y+34), '#182340')
            crystal(d, x+15, y+25, rand(29, 46), hue)
            glows.append((x+16, y+2, hue, 53))
            for _ in range(7):
                rock(d, x+rand(2, 30), y+rand(26, 31), rand(3, 6), rand(4, 8),
                     ('#182142', '#323960', '#537093'))
        if c == '.' and (cell(x, y-32) == '#' or rand(0, 6) == 0):
            center = x+rand(5, 25)
            for _ in range(16):
                u, v = center+rand(-9, 9), y+rand(2, 9)
                d.line((u, v, u+rand(-4, 4), v-rand(3, 7)), pick(['#1b4556', '#397475', '#427e78']))
            if rand(0, 2) == 0:
                for j in range(3):
                    u, v = center+j*4, y+rand(-2, 4)
                    d.line((u, v, u, v+5), '#faaf8b')
                    d.ellipse((u-3, v-2, u+3, v+1), '#f6676e')
                    d.line((u-1, v-2, u+1, v-2), '#ffe3a5')
                glows.append((center, y, 'ff716d', 21))
        if c in '+*<>':
            glows.append((x+16, y+16, 'ffe090' if c != '+' else '6cffe0', 37))
    # Stone lintels frame the portals. Bridge fastenings mark the two banks.
    for x, y, c in cells:
        if c in '<>':
            for dx in (-1, 27):
                for level in range(5):
                    v = y + 22 - level*8
                    d.rectangle((x+dx, v, x+dx+7, v+6), '#26334b')
                    d.line((x+dx, v, x+dx+6, v), '#8291a0')
                    d.line((x+dx, v, x+dx, v+6), '#506478')
            for dx in range(0, 31, 6):
                v = y-14-int(10*math.sin(dx/30*math.pi))
                d.rectangle((x+dx-2, v, x+dx+3, v+7), '#465875')
                d.line((x+dx-2, v, x+dx+2, v), '#b4b9c8')
            d.polygon([(x+16, y-26), (x+20, y-22), (x+16, y-16), (x+12, y-22)], '#ffda80')
        if c == '=':
            vertical = cell(x, y-32) == '=' or cell(x, y+32) == '='
            for edge in [0, 31]:
                for j in range(32):
                    a, b = (edge, j) if vertical else (j, edge)
                    d.point((x+a, y+b), '#de9b5e' if j % 4 else '#81454b')
                for end in [0, 31]:
                    a, b = (edge, end) if vertical else (end, edge)
                    if cell(x+a+(0 if vertical else end//31*2-1),
                            y+b+(end//31*2-1 if vertical else 0)) == '=':
                        continue
                    d.rectangle((x+a-2, y+b-6, x+a+2, y+b+1), '#42283a')
                    d.rectangle((x+a-2, y+b-7, x+a+2, y+b-5), '#e1ab73')
    # Individual landmarks, with no changes to the authored walkable footprint.
    if number == 1:
        for x, y, c in cells:
            if c == '~' and rand(0, 3) == 0:
                for j in range(3):
                    u, v = x+rand(7, 24), y+rand(6, 26)
                    d.ellipse((u-5, v-2, u+6, v+3), '#113859')
                    d.ellipse((u-5, v-3, u+5, v+1), '#269993')
                    d.arc((u-5, v-3, u+5, v+1), 180, 310, '#84e5bf')
                    if j == 1:
                        d.polygon([(u-4,v-4), (u,v-2), (u+3,v-5), (u,v)], '#ff9db8')
                        d.point((u,v-2), '#fff6b2')
    if number == 4:
        for radius in (57, 60, 81, 88, 90):
            box = (240-radius, 144-radius, 240+radius, 144+radius)
            d.ellipse(box, outline='#162444', width=3)
            d.ellipse(box, outline='#9b6058')
        for step in range(32):
            angle = step * math.pi / 16
            u, v = 240 + int(70*math.sin(angle)), 144 + int(70*math.cos(angle))
            d.polygon([(u-3,v), (u,v-5), (u+3,v), (u,v+5)], '#512e47', '#fbc273')
    if number == 3:
        for radius in [44, 50, 72, 82]:
            box = (320-radius, 256-radius, 320+radius, 256+radius)
            d.ellipse(box, outline='#242746', width=3)
            d.ellipse(box, outline='#ca9567')
        for step in range(24):
            theta = math.pi * step / 12
            u, v = 320 + int(62*math.sin(theta)), 256 + int(62*math.cos(theta))
            d.polygon([(u-2,v), (u,v-4), (u+2,v), (u,v+4)], '#ffe0a2')
    shadow = ImageDraw.Draw(img, 'RGBA')
    for x, y, c in cells:
        if c == '#':
            shadow.rectangle((x,y,x+31,y+31), '#04092266')
            if cell(x,y+32) != '#':
                for j in range(0, 24, 3):
                    shadow.rectangle((x,y+32+j,x+31,y+34+j), (6, 9, 40, 110 - j*5))
                for j in range(2 if number == 2 else 1):
                    u = x + rand(2, 26)
                    length = rand(16, 37) if number == 2 else rand(5, 18)
                    for v in range(length):
                        k = u+int(math.sin(v*.3)*1.5)
                        d.point((k, y+v), '#1a3049')
                        if v % 3 == 0:
                            d.line((k, y+v, k+(3 if v%2 else -3), y+v-2),
                                   pick(['#7451a5','#bb7cd3','#d288ef'] if number == 2
                                        else ['#286275','#40a694','#246979']))
        if c in '.:E':
            for j in range(3):
                u, v = x + rand(1,30), y+rand(2,30)
                if rand(0, 3) == 0:
                    rock(d, u, v, rand(2,4), rand(3,4), ('#212f4d','#465578','#637497'))
    for y in range(0, h, 3):
        for x in range(0, w, 3):
            v = int(42 + 24 * math.cos(x/36) + 18 * math.sin(y/31 + x/87))
            shadow.rectangle((x,y,x+2,y+2), (5, 7, 32, v))
    # Low-resolution falloff intentionally banded to preserve pixel edges.
    for x, y, color, radius in glows:
        for r in range(radius, 2, -4):
            ImageDraw.Draw(img, 'RGBA').ellipse((x-r, y-r, x+r, y+r), '#'+color+'08')
    img.save(ART / f'{key}.png')
    lines = ['[gd_scene format=3]', '', '[ext_resource type="Script" path="res://world/cave_map.gd" id="1"]',
             f'[ext_resource type="Texture2D" path="res://assets/cavern/{key}.png" id="2"]', '',
             f'[node name="{key}" type="Node2D"]', 'script = ExtResource("1")',
             f'map_id = "{key}"', f'room_name = "{NAMES[number]}"', f'discovery = "{NOTES[number]}"',
             f'west = "{previous}"', f'east = "{following}"', 'terrain = ExtResource("2")',
             'plan = PackedStringArray(' + ',\n'.join(f'"{r}"' for r in rows) + ')']
    (GAME / 'world/maps' / f'{key}.tscn').write_text('\n'.join(lines)+'\n')


if __name__ == '__main__':
    plans = [p.splitlines() for p in Path(__file__).with_name('caverns.txt').read_text().strip().split('\n\n')]
    for i, (name, *grid) in enumerate(plans):
        bake(i, name, grid, plans[i-1][0] if i else '', plans[i+1][0] if i < 3 else 'jura_path')
    NAMES.append('Serpent Trial')
    COLORS.append('ef795c')
    NOTES.append('')
    bake(4, 'serpent_pit', ['###############', '#C...........C#',
         '#.............#', '#.............#', '#..E..........#',
         '#.............#', '#.............#', '#C...........C#', '###############'], '', 'locked')
