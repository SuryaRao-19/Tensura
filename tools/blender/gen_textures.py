"""Generates cohesive hand-painted anime stylized textures for Tempest Origins 3D.

All outputs are 100% original procedural painted art saved to game/assets/textures3d/.
Run: python tools/blender/gen_textures.py
"""
import math
import os
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUT_DIR = os.path.join(ROOT, "game", "assets", "textures3d")
os.makedirs(OUT_DIR, exist_ok=True)


def save_rgb(arr, name):
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")
    path = os.path.join(OUT_DIR, name)
    img.save(path, optimize=True)
    print(f"[TEX] {name} ({img.size[0]}x{img.size[1]})")


def tileable_fbm(size, octaves=(4, 8, 16, 32), seed=42):
    rng = np.random.default_rng(seed)
    acc = np.zeros((size, size), dtype=np.float32)
    amp = 0.5
    norm = 0.0
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / size
    for freq in octaves:
        grid = rng.random((freq, freq)).astype(np.float32)
        gx = xx * freq
        gy = yy * freq
        x0 = np.floor(gx).astype(np.int32) % freq
        y0 = np.floor(gy).astype(np.int32) % freq
        x1 = (x0 + 1) % freq
        y1 = (y0 + 1) % freq
        fx = gx - np.floor(gx)
        fy = gy - np.floor(gy)
        sx = fx * fx * (3.0 - 2.0 * fx)
        sy = fy * fy * (3.0 - 2.0 * fy)
        v00 = grid[y0, x0]
        v10 = grid[y0, x1]
        v01 = grid[y1, x0]
        v11 = grid[y1, x1]
        n = (v00 * (1 - sx) + v10 * sx) * (1 - sy) + (v01 * (1 - sx) + v11 * sx) * sy
        acc += n * amp
        norm += amp
        amp *= 0.5
    return acc / max(norm, 1e-6)


def make_anime_grass(size=512):
    n1 = tileable_fbm(size, (4, 8, 16, 32), seed=11)
    n2 = tileable_fbm(size, (8, 16, 48), seed=23)
    # Lush Jura meadow emerald-lime palette (Studio Ghibli / Genshin painterly tone).
    c_deep = np.array([42, 92, 54], dtype=np.float32)
    c_mid = np.array([76, 146, 68], dtype=np.float32)
    c_sun = np.array([138, 194, 86], dtype=np.float32)
    img = np.zeros((size, size, 3), dtype=np.float32)
    t = np.clip((n1 - 0.18) / 0.65, 0.0, 1.0)[..., None]
    img = np.where(t < 0.55, c_deep + (c_mid - c_deep) * (t / 0.55), c_mid + (c_sun - c_mid) * ((t - 0.55) / 0.45))
    # Painted grass brush tufts (wrapped seamlessly).
    pil = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), "RGB")
    draw = ImageDraw.Draw(pil)
    rng = random.Random(101)
    for _ in range(900):
        x = rng.randrange(size)
        y = rng.randrange(size)
        col_pick = rng.random()
        if col_pick < 0.35:
            col = (52, 112, 52)
        elif col_pick < 0.78:
            col = (104, 174, 72)
        else:
            col = (162, 212, 98)
        for ox in (-size, 0, size):
            for oy in (-size, 0, size):
                if -20 <= x + ox <= size + 20 and -20 <= y + oy <= size + 20:
                    h = rng.randint(5, 13)
                    sw = rng.randint(-4, 4)
                    draw.line([(x + ox, y + oy), (x + ox + sw, y + oy - h)], fill=col, width=rng.randint(1, 2))
    # Tiny clover & wildflower specks.
    for _ in range(90):
        x, y = rng.randrange(size), rng.randrange(size)
        fc = rng.choice([(255, 245, 198), (190, 232, 255), (255, 214, 234)])
        draw.ellipse([x - 1, y - 1, x + 2, y + 2], fill=fc)
    # Subtle painterly grain blend.
    arr = np.asarray(pil, dtype=np.float32) * (0.90 + 0.20 * n2[..., None])
    save_rgb(arr, "anime_grass.png")


def make_anime_cobble(size=512):
    # Seamless painted mossy stone plaza tiles.
    rng = random.Random(55)
    pts = [(rng.random(), rng.random(), rng.uniform(-12, 14)) for _ in range(42)]
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / size
    d1 = np.full((size, size), 99.0, dtype=np.float32)
    d2 = np.full((size, size), 99.0, dtype=np.float32)
    cid = np.zeros((size, size), dtype=np.float32)
    for px, py, tone in pts:
        dx = np.abs(xx - px)
        dx = np.minimum(dx, 1.0 - dx)
        dy = np.abs(yy - py)
        dy = np.minimum(dy, 1.0 - dy)
        dist = np.sqrt(dx * dx + dy * dy)
        m1 = dist < d1
        d2 = np.where(m1, d1, np.minimum(d2, dist))
        d1 = np.where(m1, dist, d1)
        cid = np.where(m1, tone, cid)
    edge = np.clip((d2 - d1) * 48.0, 0.0, 1.0)
    noise = tileable_fbm(size, (6, 12, 24), seed=66)
    moss = np.clip((noise - 0.54) * 3.0, 0.0, 1.0) * (1.0 - edge * 0.65)
    stone = np.stack([
        136 + cid + (noise - 0.5) * 30,
        132 + cid * 0.9 + (noise - 0.5) * 28,
        126 + cid * 0.8 + (noise - 0.5) * 24,
    ], axis=-1)
    grout = np.array([58, 66, 56], dtype=np.float32)
    moss_col = np.array([82, 142, 68], dtype=np.float32)
    col = grout + (stone - grout) * np.clip(edge * 1.15, 0.0, 1.0)[..., None]
    col = col * (1.0 - moss[..., None] * 0.72) + moss_col * (moss[..., None] * 0.72)
    save_rgb(col, "anime_cobble.png")


def make_sanctuary_slate(size=512):
    noise = tileable_fbm(size, (4, 8, 16, 32), seed=71)
    yy, xx = np.mgrid[0:size, 0:size]
    grid_x = (xx % 64)
    grid_y = (yy % 64)
    grout = ((grid_x < 3) | (grid_y < 3)).astype(np.float32)
    # Offset alternate rows.
    ox = ((yy // 64) % 2) * 32
    gx2 = ((xx + ox) % 64)
    grout = ((gx2 < 3) | (grid_y < 3)).astype(np.float32)
    base = np.stack([
        38 + noise * 34,
        52 + noise * 42,
        88 + noise * 56,
    ], axis=-1)
    grout_col = np.array([18, 28, 56], dtype=np.float32)
    vein = np.clip(1.0 - np.abs(noise - 0.52) * 24.0, 0.0, 1.0)[..., None]
    glow_cyan = np.array([86, 224, 255], dtype=np.float32)
    col = base * (1.0 - grout[..., None]) + grout_col * grout[..., None]
    col = col * (1.0 - vein * 0.35) + glow_cyan * (vein * 0.35)
    save_rgb(col, "sanctuary_slate.png")


def make_magma_basalt(size=512):
    n = tileable_fbm(size, (4, 8, 16, 32), seed=91)
    n2 = tileable_fbm(size, (6, 12, 24), seed=92)
    crack = np.clip(1.0 - np.abs(n - 0.50) * 18.0, 0.0, 1.0)
    rock = np.stack([
        42 + n2 * 30,
        24 + n2 * 18,
        28 + n2 * 22,
    ], axis=-1)
    lava_mid = np.array([245, 76, 20], dtype=np.float32)
    lava_hot = np.array([255, 206, 84], dtype=np.float32)
    c1 = np.clip((crack - 0.25) / 0.75, 0.0, 1.0)[..., None]
    c2 = np.clip((crack - 0.68) / 0.32, 0.0, 1.0)[..., None]
    col = rock * (1.0 - c1) + lava_mid * c1
    col = col * (1.0 - c2) + lava_hot * c2
    save_rgb(col, "magma_basalt.png")


def make_timber_wood(size=512):
    n = tileable_fbm(size, (4, 16, 32), seed=33)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    grain = 0.5 + 0.5 * np.sin((yy * 0.14 + n * 18.0))
    plank = ((yy.astype(np.int32) % 64) < 3).astype(np.float32)
    col = np.stack([
        118 + grain * 36 + n * 16,
        74 + grain * 24 + n * 12,
        46 + grain * 14 + n * 8,
    ], axis=-1)
    col = col * (1.0 - plank[..., None] * 0.55)
    save_rgb(col, "anime_timber.png")


def make_roof_tiles(size=512):
    # Traditional dark indigo-slate curved Japanese roof tiles for Tempest buildings.
    yy, xx = np.mgrid[0:size, 0:size]
    row = yy // 32
    ry = (yy % 32) / 32.0
    rx = ((xx + (row % 2) * 16) % 32) / 32.0
    curve = np.sin(rx * math.pi)
    shade = 0.55 + 0.45 * curve - 0.28 * (1.0 - ry) ** 2
    seam = ((rx < 0.08) | (ry < 0.12)).astype(np.float32)
    n = tileable_fbm(size, (8, 16), seed=44)
    col = np.stack([
        38 * shade + n * 18,
        52 * shade + n * 20,
        82 * shade + n * 26,
    ], axis=-1)
    col = col * (1.0 - seam[..., None] * 0.55)
    save_rgb(col, "anime_roof.png")


def make_shoji_paper(size=256):
    img = Image.new("RGB", (size, size), (255, 224, 152))
    d = ImageDraw.Draw(img)
    # Warm radial lantern glow in center.
    arr = np.asarray(img, dtype=np.float32)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / size - 0.5
    rad = np.sqrt(xx * xx + yy * yy)
    glow = np.clip(1.0 - rad * 1.4, 0.45, 1.15)[..., None]
    arr = arr * glow
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")
    d = ImageDraw.Draw(img)
    frame = (78, 46, 30)
    for i in range(0, size + 1, size // 4):
        d.rectangle([i - 4, 0, i + 4, size], fill=frame)
        d.rectangle([0, i - 4, size, i + 4], fill=frame)
    img.save(os.path.join(OUT_DIR, "shoji_glow.png"))
    print("[TEX] shoji_glow.png")


def make_anime_face(name, skin_rgb, iris_top, iris_bot, brow_rgb, lip_rgb, eye_style="round", blush=True):
    """Generates a crisp 512x512 painted anime face UV texture centered at (0.5, 0.5)."""
    S = 512
    img = Image.new("RGB", (S, S), skin_rgb)
    d = ImageDraw.Draw(img, "RGBA")

    # Subtle cheek blush.
    if blush:
        for cx in (154, 358):
            for r in range(42, 6, -4):
                alpha = int(18 * (1.0 - r / 42.0))
                d.ellipse([cx - r, 296 - r * 0.65, cx + r, 296 + r * 0.65], fill=(248, 128, 138, alpha))

    # Draw symmetric expressive anime eyes!
    ey = 258
    for sgn, cx in ((-1, 174), (1, 338)):
        ew = 52
        eh = 46 if eye_style == "round" else (34 if eye_style == "sharp" else 42)
        # Sclera.
        d.ellipse([cx - ew, ey - eh, cx + ew, ey + eh], fill=(252, 252, 255, 255))
        # Subtle top sclera shadow.
        d.chord([cx - ew, ey - eh, cx + ew, ey + eh * 0.5], 180, 360, fill=(212, 218, 238, 255))
        # Large gradient iris.
        iw, ih = 34, eh - 4
        for iy in range(-ih, ih + 1):
            t = (iy + ih) / max(1, 2 * ih)
            r = int(iris_top[0] * (1 - t) + iris_bot[0] * t)
            g = int(iris_top[1] * (1 - t) + iris_bot[1] * t)
            b = int(iris_top[2] * (1 - t) + iris_bot[2] * t)
            hw = int(iw * math.sqrt(max(0.0, 1.0 - (iy / max(1, ih)) ** 2)))
            d.line([(cx - hw, ey + iy), (cx + hw, ey + iy)], fill=(r, g, b, 255))
        # Dark iris outline & deep pupil.
        d.ellipse([cx - iw, ey - ih, cx + iw, ey + ih], outline=(38, 26, 22, 255), width=4)
        d.ellipse([cx - 14, ey - 16, cx + 14, ey + 14], fill=(24, 18, 26, 255))
        # Crescent golden bottom glow inside iris.
        d.arc([cx - iw + 8, ey - ih + 12, cx + iw - 8, ey + ih - 5], 20, 160, fill=(255, 245, 188, 220), width=5)
        # Crisp dual anime eye specular glints!
        d.ellipse([cx - 22, ey - 24, cx - 2, ey - 4], fill=(255, 255, 255, 255))
        d.ellipse([cx + 10, ey + 10, cx + 22, ey + 22], fill=(255, 255, 255, 230))
        # Thick upper anime eyelash arch.
        d.arc([cx - ew - 4, ey - eh - 6, cx + ew + 4, ey + eh], 188, 352, fill=(28, 22, 32, 255), width=11)
        # Outer lash wing flick.
        wx = cx + sgn * (ew + 8)
        d.line([(cx + sgn * (ew - 4), ey - 10), (wx, ey - 24)], fill=(28, 22, 32, 255), width=6)
        # Lower soft lash hint.
        d.arc([cx - ew + 10, ey - 8, cx + ew - 10, ey + eh + 2], 32, 148, fill=(84, 58, 56, 170), width=3)
        # Expressive eyebrow.
        by = ey - eh - 30
        if eye_style == "sharp":
            d.line([(cx - sgn * 44, by + 12), (cx + sgn * 40, by - 8)], fill=(*brow_rgb, 255), width=6)
        else:
            d.arc([cx - 42, by - 12, cx + 42, by + 26], 195, 345, fill=(*brow_rgb, 255), width=5)

    # Delicate anime nose shadow dot.
    d.polygon([(256, 314), (249, 326), (260, 324)], fill=(max(0, skin_rgb[0] - 32), max(0, skin_rgb[1] - 36), max(0, skin_rgb[2] - 32), 180))
    # Gentle confident anime smile.
    d.arc([226, 336, 286, 372], 20, 160, fill=(*lip_rgb, 235), width=4)

    img = img.filter(ImageFilter.SMOOTH)
    path = os.path.join(OUT_DIR, name)
    img.save(path, optimize=True)
    print(f"[TEX] {name} (512x512 anime face)")


def main():
    make_anime_grass()
    make_anime_cobble()
    make_sanctuary_slate()
    make_magma_basalt()
    make_timber_wood()
    make_roof_tiles()
    make_shoji_paper()
    # Anime painted character face textures!
    make_anime_face("face_rimuru.png", (250, 224, 208), (222, 138, 22), (255, 218, 72), (76, 138, 188), (190, 108, 108), "round", True)
    make_anime_face("face_shuna.png", (252, 228, 216), (176, 62, 138), (248, 146, 198), (178, 86, 128), (212, 108, 128), "round", True)
    make_anime_face("face_benimaru.png", (242, 206, 182), (172, 26, 32), (252, 138, 42), (146, 32, 34), (168, 92, 82), "sharp", False)
    make_anime_face("face_gobta.png", (118, 182, 108), (64, 56, 38), (146, 124, 62), (46, 76, 42), (82, 96, 66), "round", False)
    print(f"All anime painted textures saved to {OUT_DIR}")


if __name__ == "__main__":
    main()
