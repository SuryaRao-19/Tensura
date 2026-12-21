"""Generate original, cel-shaded, multi-frame animated HD-2D character sprite sheets.

Outputs crisp binary-alpha pixel-art sprite sheets under game/assets/hd2d_cast/
plus a JSON manifest with exact frame rects, clip lengths, and FPS.
100% original procedural fan art studies (no ripped assets, offline, free).
"""
import json
import math
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "game/assets/hd2d_cast"
OUT.mkdir(parents=True, exist_ok=True)


def hex_c(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def outline_img(img, color=hex_c("#0b0f1e")):
    """Add a crisp 1px dark outline around all opaque pixels."""
    w, h = img.size
    src = img.load()
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dst = out.load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3] > 0:
                dst[x, y] = src[x, y]
                continue
            hit = False
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3] > 0:
                    hit = True
                    break
            if hit:
                dst[x, y] = color
    return out


def shade_sphere(img, cx, cy, rx, ry, ramp, eye_y=0.0, squash=1.0, shine=True):
    px = img.load()
    w, h = img.size
    rxx = rx * squash
    ryy = ry / max(0.7, squash)
    for y in range(h):
        for x in range(w):
            nx = (x - cx) / max(1.0, rxx)
            ny = (y - cy) / max(1.0, ryy)
            if ny > 0.72:
                continue
            # Slightly wider teardrop base for authentic slime silhouette.
            taper = 1.0 + max(0.0, -ny) * 0.24
            d = (nx * taper) ** 2 + ny ** 2
            if d > 1.0:
                continue
            light = max(0.0, min(1.0, 0.58 - ny * 0.42 - nx * 0.18 - d * 0.24))
            idx = min(len(ramp) - 1, int(light * len(ramp)))
            col = ramp[idx]
            if ny > 0.30 and d > 0.42:
                col = ramp[0]  # cool deep rim bounce
            px[x, y] = col
    d = ImageDraw.Draw(img)
    if shine:
        d.ellipse([cx - rxx * 0.55, cy - ryy * 0.65, cx - rxx * 0.12, cy - ryy * 0.30], fill=hex_c("#eefcff"))
        d.point([(int(cx - rxx * 0.05), int(cy - ryy * 0.58))], fill=hex_c("#ffffff"))
    # Expressive curved eyes.
    ey = int(cy + eye_y)
    for sgn in (-1, 1):
        ex = int(cx + sgn * rxx * 0.26)
        d.rectangle([ex - 1, ey - 1, ex + 1, ey + 2], fill=hex_c("#08142b"))
        d.point([(ex, ey - 1)], fill=hex_c("#8ef5ff"))


def make_rimuru_slime():
    fw, fh = 48, 40
    clips = {"idle": 4, "hop": 6, "attack": 4}
    cols = max(clips.values())
    sheet = Image.new("RGBA", (fw * cols, fh * len(clips)), (0, 0, 0, 0))
    ramp = [hex_c("#124899"), hex_c("#1b6ec8"), hex_c("#2ea8f6"), hex_c("#63e2ff"), hex_c("#b8f8ff")]
    for row, (name, count) in enumerate(clips.items()):
        for f in range(count):
            img = Image.new("RGBA", (fw, fh), (0, 0, 0, 0))
            t = f / max(1, count)
            squash = 1.0
            cy = 27.0
            cx = 24.0
            eye_y = -2.0
            if name == "idle":
                squash = 1.0 + math.sin(t * math.tau) * 0.07
                cy = 27.0 + math.sin(t * math.tau) * 0.8
            elif name == "hop":
                arc = math.sin(t * math.pi)
                cy = 27.0 - arc * 9.0
                squash = 1.15 - arc * 0.25
                eye_y = -3.0 if arc > 0.3 else -1.0
            elif name == "attack":
                cx = 24.0 + (6.0 if f in (1, 2) else -2.0)
                squash = 1.24 if f in (1, 2) else 0.92
                eye_y = -2.0
            shade_sphere(img, cx, cy, 13.5, 10.5, ramp, eye_y=eye_y, squash=squash)
            if name == "idle" and f == 3:
                dr = ImageDraw.Draw(img)
                # Blink frame.
                dr.rectangle([18, int(cy + eye_y - 2), 29, int(cy + eye_y + 2)], fill=ramp[3])
                dr.line([18, int(cy + eye_y), 21, int(cy + eye_y)], fill=hex_c("#08142b"))
                dr.line([26, int(cy + eye_y), 29, int(cy + eye_y)], fill=hex_c("#08142b"))
            img = outline_img(img)
            sheet.paste(img, (f * fw, row * fh))
    sheet.save(OUT / "rimuru_slime.png")
    return {"file": "rimuru_slime.png", "frame": [fw, fh], "clips": {k: [i, v, 8 if k != "attack" else 12] for i, (k, v) in enumerate(clips.items())}}


def draw_humanoid(img, cfg, bob=0, leg_swing=0, arm_swing=0, sword_angle=None, scarf_sway=0, cast_glow=False, mask=False):
    dr = ImageDraw.Draw(img)
    cx = 32
    y0 = 14 + bob
    skin = cfg["skin"]
    hair = cfg["hair"]
    coat = cfg["coat"]
    trim = cfg["trim"]
    accent = cfg["accent"]
    eye = cfg["eye"]
    boot = cfg["boot"]

    # Flowing back scarf / cape / hair behind body.
    cape_pts = [
        (cx - 8, y0 + 17), (cx + 8, y0 + 17),
        (cx + 12 + scarf_sway, y0 + 36 + abs(scarf_sway) // 2),
        (cx - 12 + scarf_sway, y0 + 38)
    ]
    dr.polygon(cape_pts, fill=coat[0])
    if cfg.get("long_hair"):
        dr.polygon([(cx - 9, y0 + 9), (cx + 9, y0 + 9),
                    (cx + 11 + scarf_sway // 2, y0 + 27), (cx - 11 + scarf_sway // 2, y0 + 27)], fill=hair[1])

    # Legs + boots with crisp walk stride.
    dr.rectangle([cx - 5 + leg_swing, y0 + 31, cx - 2 + leg_swing, y0 + 43], fill=coat[1])
    dr.rectangle([cx + 2 - leg_swing, y0 + 31, cx + 5 - leg_swing, y0 + 43], fill=coat[0])
    dr.rectangle([cx - 6 + leg_swing, y0 + 41, cx - 1 + leg_swing, y0 + 46], fill=boot)
    dr.rectangle([cx + 1 - leg_swing, y0 + 41, cx + 6 - leg_swing, y0 + 46], fill=boot)

    # Coat torso + layered highlights.
    dr.polygon([(cx - 8, y0 + 17), (cx + 8, y0 + 17), (cx + 11, y0 + 35), (cx - 11, y0 + 35)], fill=coat[1])
    dr.rectangle([cx - 4, y0 + 18, cx + 4, y0 + 33], fill=coat[2])
    dr.rectangle([cx - 7, y0 + 27, cx + 7, y0 + 29], fill=accent)  # sash/belt
    dr.rectangle([cx - 2, y0 + 27, cx + 2, y0 + 29], fill=hex_c("#ffd984"))  # buckle

    # Fur / ribbon collar.
    dr.ellipse([cx - 9, y0 + 14, cx + 9, y0 + 21], fill=trim[1])
    dr.line([cx - 7, y0 + 16, cx + 7, y0 + 16], fill=trim[2])

    # Flowing scarf tail.
    if cfg.get("scarf"):
        dr.polygon([(cx + 3, y0 + 17), (cx + 9, y0 + 18),
                    (cx + 16 + scarf_sway, y0 + 27), (cx + 11 + scarf_sway, y0 + 31)], fill=accent)

    # Arms + sleeves.
    dr.rectangle([cx - 11, y0 + 19 - arm_swing, cx - 7, y0 + 29 - arm_swing], fill=coat[1])
    dr.rectangle([cx - 11, y0 + 28 - arm_swing, cx - 8, y0 + 31 - arm_swing], fill=skin[1])
    dr.rectangle([cx + 7, y0 + 19 + arm_swing, cx + 11, y0 + 29 + arm_swing], fill=coat[2])
    dr.rectangle([cx + 8, y0 + 28 + arm_swing, cx + 11, y0 + 31 + arm_swing], fill=skin[2])

    # Sword / Katana (hip or mid-swing!).
    if cfg.get("sword"):
        if sword_angle is None:
            dr.line([cx - 12, y0 + 33, cx + 12, y0 + 24], fill=hex_c("#262b42"), width=3)
            dr.line([cx + 11, y0 + 24, cx + 15, y0 + 22], fill=hex_c("#ffd984"), width=2)
        else:
            ang = math.radians(sword_angle)
            hx, hy = cx + 9, y0 + 24
            tx, ty = int(hx + math.cos(ang) * 23), int(hy + math.sin(ang) * 23)
            dr.line([hx, hy, tx, ty], fill=hex_c("#e8f7ff"), width=3)
            dr.line([hx, hy, tx, ty], fill=hex_c("#67e8f9"), width=1)
            dr.ellipse([hx - 3, hy - 3, hx + 3, hy + 3], fill=hex_c("#ffd984"))

    # Head + cel-shaded face.
    dr.ellipse([cx - 8, y0 + 2, cx + 8, y0 + 17], fill=skin[1])
    dr.ellipse([cx - 6, y0 + 4, cx + 6, y0 + 15], fill=skin[2])

    # Expressive JRPG eyes.
    for sgn in (-1, 1):
        ex = cx + sgn * 3
        dr.rectangle([ex - 1, y0 + 9, ex + 1, y0 + 12], fill=eye)
        dr.point([(ex, y0 + 9)], fill=hex_c("#ffffff"))
        dr.line([ex - 2, y0 + 8, ex + 2, y0 + 8], fill=hex_c("#1a162b"))

    # Optional horns (Shuna / Oni).
    if cfg.get("horns"):
        for sgn in (-1, 1):
            dr.polygon([(cx + sgn * 4, y0 + 2), (cx + sgn * 8, y0 - 6), (cx + sgn * 6, y0 + 3)],
                       fill=hex_c("#f6e7d4"))
            dr.line([cx + sgn * 4, y0 + 2, cx + sgn * 8, y0 - 6], fill=hex_c("#fffaf2"))

    # Layered styled hair with specular band.
    dr.chord([cx - 10, y0 - 2, cx + 10, y0 + 14], 180, 360, fill=hair[1])
    dr.polygon([(cx - 10, y0 + 5), (cx - 8, y0 + 14), (cx - 4, y0 + 10)], fill=hair[0])
    dr.polygon([(cx + 10, y0 + 5), (cx + 8, y0 + 14), (cx + 4, y0 + 10)], fill=hair[0])
    dr.polygon([(cx - 5, y0 + 3), (cx + 2, y0 + 9), (cx + 6, y0 + 3)], fill=hair[2])
    dr.line([cx - 6, y0 + 2, cx + 5, y0 + 2], fill=hair[3], width=2)  # hair sheen

    # Optional brow mask (Rimuru / Shizu style).
    if mask:
        dr.rounded_rectangle([cx - 6, y0 - 3, cx + 6, y0 + 4], radius=2, fill=hex_c("#f6f6fb"))
        dr.line([cx - 4, y0, cx - 2, y0 + 2], fill=hex_c("#df3b57"))
        dr.line([cx + 4, y0, cx + 2, y0 + 2], fill=hex_c("#df3b57"))

    if cast_glow:
        dr.ellipse([cx - 16, y0 + 10, cx + 16, y0 + 42], outline=hex_c("#67e8f9"), width=1)


def make_human_sheet(name, cfg, clips):
    fw, fh = 64, 64
    cols = max(clips.values())
    sheet = Image.new("RGBA", (fw * cols, fh * len(clips)), (0, 0, 0, 0))
    for row, (cname, count) in enumerate(clips.items()):
        for f in range(count):
            img = Image.new("RGBA", (fw, fh), (0, 0, 0, 0))
            t = f / max(1, count)
            bob = 0
            leg = 0
            arm = 0
            sway = int(math.sin(t * math.tau) * 3)
            sword_ang = None
            glow = False
            if cname == "idle":
                bob = 1 if f in (1, 2) else 0
            elif cname == "walk":
                leg = int(round(math.sin(t * math.tau) * 4))
                arm = int(round(math.cos(t * math.tau) * 3))
                bob = -1 if abs(leg) >= 3 else 0
            elif cname == "attack":
                angles = [-120, -25, 35, 95]
                sword_ang = angles[f % len(angles)]
                arm = -3 if f in (1, 2) else 1
                sway = 5 if f in (1, 2) else -2
            elif cname == "cast":
                bob = -2 if f in (1, 2) else 0
                arm = -4
                glow = f in (1, 2, 3)
            elif cname == "wave":
                arm = -5 if f % 2 else -2
                bob = 1 if f % 2 else 0
            draw_humanoid(img, cfg, bob=bob, leg_swing=leg, arm_swing=arm,
                          sword_angle=sword_ang, scarf_sway=sway, cast_glow=glow, mask=cfg.get("mask", False))
            img = outline_img(img)
            sheet.paste(img, (f * fw, row * fh))
    sheet.save(OUT / f"{name}.png")
    return {"file": f"{name}.png", "frame": [fw, fh], "clips": {k: [i, v, 7 if k in ("idle", "wave") else 10] for i, (k, v) in enumerate(clips.items())}}


def make_ifrit():
    fw, fh = 96, 96
    clips = {"idle": 4, "cast": 4}
    sheet = Image.new("RGBA", (fw * 4, fh * 2), (0, 0, 0, 0))
    for row, (cname, count) in enumerate(clips.items()):
        for f in range(count):
            img = Image.new("RGBA", (fw, fh), (0, 0, 0, 0))
            dr = ImageDraw.Draw(img)
            cx = 48
            hover = int(math.sin(f / count * math.tau) * 4)
            cy = 44 + hover
            # Swirling fiery mantle behind.
            for k in range(7):
                ang = k / 7.0 * math.tau + f * 0.45
                px = cx + math.cos(ang) * 24
                py = cy + 6 + math.sin(ang) * 14
                dr.polygon([(cx, cy + 28), (px - 7, py), (px, py - 18), (px + 7, py)], fill=hex_c("#c82628"))
                dr.polygon([(cx, cy + 24), (px - 4, py), (px, py - 12), (px + 4, py)], fill=hex_c("#ff6b1a"))
            # Broad blazing torso.
            dr.polygon([(cx - 17, cy - 8), (cx + 17, cy - 8), (cx + 11, cy + 24), (cx - 11, cy + 24)], fill=hex_c("#4a1426"))
            dr.polygon([(cx - 11, cy - 4), (cx + 11, cy - 4), (cx + 7, cy + 20), (cx - 7, cy + 20)], fill=hex_c("#ff5912"))
            dr.ellipse([cx - 6, cy + 1, cx + 6, cy + 13], fill=hex_c("#ffe875"))
            # Flame gauntlets raised during cast.
            arm_y = cy - (12 if cname == "cast" else 2)
            for sgn in (-1, 1):
                dr.ellipse([cx + sgn * 24 - 8, arm_y - 8, cx + sgn * 24 + 8, arm_y + 8], fill=hex_c("#ff7b1e"))
                dr.ellipse([cx + sgn * 24 - 4, arm_y - 4, cx + sgn * 24 + 4, arm_y + 4], fill=hex_c("#fff09c"))
            # Head + flaming crown + curved obsidian horns.
            dr.ellipse([cx - 12, cy - 26, cx + 12, cy - 4], fill=hex_c("#b5282c"))
            dr.polygon([(cx - 10, cy - 20), (cx - 22, cy - 40), (cx - 13, cy - 17)], fill=hex_c("#261220"))
            dr.polygon([(cx + 10, cy - 20), (cx + 22, cy - 40), (cx + 13, cy - 17)], fill=hex_c("#261220"))
            for hx in (-7, 0, 7):
                flick = (f + hx) % 3 * 2
                dr.polygon([(cx + hx - 4, cy - 24), (cx + hx, cy - 38 - flick), (cx + hx + 4, cy - 24)], fill=hex_c("#ffb72b"))
            for sgn in (-1, 1):
                dr.rectangle([cx + sgn * 5 - 2, cy - 16, cx + sgn * 5 + 2, cy - 13], fill=hex_c("#fff282"))
            img = outline_img(img, hex_c("#1a0714"))
            sheet.paste(img, (f * fw, row * fh))
    sheet.save(OUT / "ifrit.png")
    return {"file": "ifrit.png", "frame": [fw, fh], "clips": {"idle": [0, 4, 8], "cast": [1, 4, 10]}}


def make_direwolf():
    fw, fh = 80, 64
    clips = {"idle": 4, "run": 4}
    sheet = Image.new("RGBA", (fw * 4, fh * 2), (0, 0, 0, 0))
    for row, (cname, count) in enumerate(clips.items()):
        for f in range(count):
            img = Image.new("RGBA", (fw, fh), (0, 0, 0, 0))
            dr = ImageDraw.Draw(img)
            stride = int(math.sin(f / count * math.tau) * (7 if cname == "run" else 1))
            bob = -2 if (cname == "run" and f % 2 == 1) else 0
            cy = 34 + bob
            # Bushy swept tail.
            dr.polygon([(20, cy - 2), (6, cy - 14 + stride // 2), (10, cy + 2), (22, cy + 5)], fill=hex_c("#3e4766"))
            dr.polygon([(12, cy - 10 + stride // 2), (6, cy - 14 + stride // 2), (9, cy - 5)], fill=hex_c("#cfd8f0"))
            # Four muscular legs.
            for lx, off in ((24, stride), (31, -stride), (45, -stride), (52, stride)):
                dr.rectangle([lx + off // 2, cy + 6, lx + 4 + off // 2, cy + 21], fill=hex_c("#2c3352"))
                dr.rectangle([lx + off // 2, cy + 18, lx + 5 + off // 2, cy + 22], fill=hex_c("#cbd5f0"))
            # Sleek body + mane.
            dr.ellipse([20, cy - 10, 56, cy + 12], fill=hex_c("#343c5c"))
            dr.polygon([(38, cy - 14), (58, cy - 10), (54, cy + 4), (36, cy + 2)], fill=hex_c("#69759c"))
            dr.ellipse([44, cy - 3, 57, cy + 9], fill=hex_c("#d5e0fa"))  # chest fur
            # Wolf head + horn crest + ears + glowing eye.
            dr.ellipse([46, cy - 22, 68, cy - 4], fill=hex_c("#343c5c"))
            dr.polygon([(62, cy - 16), (73, cy - 10), (61, cy - 6)], fill=hex_c("#cbd5f0"))
            dr.polygon([(50, cy - 20), (48, cy - 31), (55, cy - 20)], fill=hex_c("#343c5c"))
            dr.polygon([(58, cy - 20), (61, cy - 30), (64, cy - 19)], fill=hex_c("#69759c"))
            dr.polygon([(54, cy - 20), (60, cy - 33), (58, cy - 18)], fill=hex_c("#8be8ff"))  # Tempest star horn!
            dr.rectangle([59, cy - 15, 62, cy - 12], fill=hex_c("#ffbf4a"))
            img = outline_img(img)
            sheet.paste(img, (f * fw, row * fh))
    sheet.save(OUT / "direwolf.png")
    return {"file": "direwolf.png", "frame": [fw, fh], "clips": {"idle": [0, 4, 6], "run": [1, 4, 10]}}


def make_wisp():
    fw, fh = 48, 48
    sheet = Image.new("RGBA", (fw * 4, fh), (0, 0, 0, 0))
    for f in range(4):
        img = Image.new("RGBA", (fw, fh), (0, 0, 0, 0))
        dr = ImageDraw.Draw(img)
        cx, cy = 24, 24 + int(math.sin(f / 4.0 * math.tau) * 3)
        # Orbiting crystal shards.
        for k in range(3):
            ang = f * 0.8 + k * 2.094
            ox, oy = int(cx + math.cos(ang) * 14), int(cy + math.sin(ang) * 8)
            dr.polygon([(ox, oy - 4), (ox + 3, oy), (ox, oy + 4), (ox - 3, oy)], fill=hex_c("#c4b5fd"))
        # Glowing diamond core.
        dr.polygon([(cx, cy - 12), (cx + 10, cy), (cx, cy + 12), (cx - 10, cy)], fill=hex_c("#7c3aed"))
        dr.polygon([(cx, cy - 8), (cx + 6, cy), (cx, cy + 8), (cx - 6, cy)], fill=hex_c("#c084fc"))
        dr.ellipse([cx - 4, cy - 4, cx + 4, cy + 4], fill=hex_c("#f5d0fe"))
        # Twin glowing eyes.
        dr.rectangle([cx - 4, cy - 1, cx - 2, cy + 1], fill=hex_c("#1a0b2e"))
        dr.rectangle([cx + 2, cy - 1, cx + 4, cy + 1], fill=hex_c("#1a0b2e"))
        img = outline_img(img, hex_c("#120826"))
        sheet.paste(img, (f * fw, 0))
    sheet.save(OUT / "ember_wisp.png")
    return {"file": "ember_wisp.png", "frame": [fw, fh], "clips": {"float": [0, 4, 8]}}


def main():
    manifest = {
        "rimuru_slime": make_rimuru_slime(),
        "rimuru_human": make_human_sheet("rimuru_human", {
            "skin": [hex_c("#b56b72"), hex_c("#f2b699"), hex_c("#ffdfc4")],
            "hair": [hex_c("#4373a8"), hex_c("#75b8e8"), hex_c("#b4e7ff"), hex_c("#eaf9ff")],
            "coat": [hex_c("#11172a"), hex_c("#1d2847"), hex_c("#344775")],
            "trim": [hex_c("#634c43"), hex_c("#c49a6c"), hex_c("#f0d7a8")],
            "accent": hex_c("#8b5cf6"),
            "eye": hex_c("#e69c24"),
            "boot": hex_c("#181a2a"),
            "long_hair": True, "scarf": True, "sword": True, "mask": True
        }, {"idle": 4, "walk": 6, "attack": 4, "cast": 4}),
        "shuna": make_human_sheet("shuna", {
            "skin": [hex_c("#c27b82"), hex_c("#f5c2a8"), hex_c("#ffe6d4")],
            "hair": [hex_c("#9e4265"), hex_c("#df7a9e"), hex_c("#f9b8ce"), hex_c("#ffe6ef")],
            "coat": [hex_c("#4a283e"), hex_c("#eef0fa"), hex_c("#ffffff")],
            "trim": [hex_c("#8e1d3b"), hex_c("#c93048"), hex_c("#ff6b7d")],
            "accent": hex_c("#d63a52"),
            "eye": hex_c("#e0528c"),
            "boot": hex_c("#5e2433"),
            "long_hair": True, "horns": True
        }, {"idle": 4, "wave": 4}),
        "goblin_scout": make_human_sheet("goblin_scout", {
            "skin": [hex_c("#264c45"), hex_c("#4d8260"), hex_c("#7eb57a")],
            "hair": [hex_c("#1b1929"), hex_c("#332f47"), hex_c("#524d6e"), hex_c("#756f91")],
            "coat": [hex_c("#3b2626"), hex_c("#6b4032"), hex_c("#996242")],
            "trim": [hex_c("#422820"), hex_c("#805338"), hex_c("#ba855d")],
            "accent": hex_c("#38bdf8"),
            "eye": hex_c("#f5a623"),
            "boot": hex_c("#2e1c1a"),
            "sword": True
        }, {"idle": 4, "walk": 4}),
        "ifrit": make_ifrit(),
        "direwolf": make_direwolf(),
        "ember_wisp": make_wisp(),
    }
    (OUT / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print(f"Generated {len(manifest)} multi-frame HD-2D character sheets in {OUT}")


if __name__ == "__main__":
    main()
