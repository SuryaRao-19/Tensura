"""Headless Blender 5.3.1 Next-Gen Anime World & Architecture Studio.

Exports cohesive, beveled, smooth-shaded stylized .glb props & buildings to game/assets/models3d/:
  - anime_tree.glb          (lush clustered puff canopy, Studio Ghibli / Genshin silhouette!)
  - tempest_house.glb       (Japanese-fantasy timber cottage w/ glowing shoji windows & curved tiled roof)
  - tempest_shrine_hall.glb (Grand Great Hall pavilion w/ sweeping eaves, lanterns & violet Tempest banners)
  - lantern_post.glb        (Carved wooden streetlamp with warm hanging paper lantern)
  - stone_bridge.glb        (Arched timber-and-stone footbridge)
  - mountain_ridge.glb      (Stylized jagged peak ring for breathtaking horizons)
  - magma_pillar.glb        (Volcanic basalt spire with glowing lava fissures)
  - rune_arch.glb           (Upgraded ornate Storm Dragon sanctuary arch)
  - crystal_cluster.glb     (Layered faceted amethyst-cyan sealing crystals)
  - tempest_gate.glb        (Grand vermilion Torii gate with rope shimenawa & lanterns)
  - brazier.glb             (Ornate iron fire bowl)
  - boulder.glb             (Stylized mossy anime boulder)
  - bush_flower.glb         (Clustered stylized shrub with glowing hipokute blossoms)
"""
import bpy
import math
import os
import random
from mathutils import Vector, Euler

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUT_DIR = os.path.join(ROOT, "game", "assets", "models3d")
TEX_DIR = os.path.join(ROOT, "game", "assets", "textures3d")
os.makedirs(OUT_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, color, metallic=0.0, roughness=0.65, emission=None, emission_strength=0.0, image_file=None):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*color, 1.0)
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if image_file:
            img_path = os.path.join(TEX_DIR, image_file)
            if os.path.exists(img_path):
                img = bpy.data.images.load(img_path, check_existing=True)
                tex = nt.nodes.new("ShaderNodeTexImage")
                tex.image = img
                nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
        if emission and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def assign(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)


def smooth(obj):
    if obj.type == "MESH":
        for p in obj.data.polygons:
            p.use_smooth = True


def add_bevel(obj, width=0.04, segments=2):
    mod = obj.modifiers.new(name="Bevel", type="BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)


def box_uv(obj, scale=0.5):
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    uv_layer = mesh.uv_layers.active.data
    for poly in mesh.polygons:
        nx, ny, nz = abs(poly.normal.x), abs(poly.normal.y), abs(poly.normal.z)
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            if nz >= nx and nz >= ny:
                uv_layer[li].uv = (co.x * scale, co.y * scale)
            elif nx >= ny:
                uv_layer[li].uv = (co.y * scale, co.z * scale)
            else:
                uv_layer[li].uv = (co.x * scale, co.z * scale)


def export_glb(filename):
    path = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.gltf(
        filepath=path,
        export_format="GLB",
        use_selection=False,
        export_apply=True,
        export_yup=True,
        export_materials="EXPORT",
    )
    print(f"[EXPORT-WORLD] {path} ({os.path.getsize(path)} bytes)")


def build_anime_tree():
    """Fluffy clustered Studio Ghibli / Genshin anime foliage tree with flared roots & branches."""
    clear_scene()
    bark = make_mat("Bark", (0.28, 0.17, 0.11), roughness=0.88)
    leaf_d = make_mat("LeafDeep", (0.10, 0.34, 0.19), roughness=0.72)
    leaf_m = make_mat("LeafMid", (0.18, 0.50, 0.24), roughness=0.68)
    leaf_s = make_mat("LeafSun", (0.34, 0.68, 0.30), roughness=0.64)

    bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=0.46, radius2=0.18, depth=3.2, location=(0, 0, 1.55))
    tr = bpy.context.active_object
    for v in tr.data.vertices:
        v.co.x += math.sin(v.co.z * 0.7) * 0.14
    smooth(tr); assign(tr, bark)

    for i in range(4):
        ang = i * math.tau / 4.0 + 0.4
        bpy.ops.mesh.primitive_cone_add(vertices=7, radius1=0.26, radius2=0.06, depth=1.1,
                                        location=(math.cos(ang) * 0.34, math.sin(ang) * 0.34, 0.25),
                                        rotation=(math.sin(ang) * 1.12, -math.cos(ang) * 1.12, 0))
        r = bpy.context.active_object; smooth(r); assign(r, bark)

    # Organic clustered foliage puffs (NOT boring cones!).
    puffs = [
        ((0.0, 0.0, 4.15), (1.75, 1.65, 1.28), leaf_m),
        ((0.95, 0.55, 3.45), (1.35, 1.25, 0.98), leaf_d),
        ((-1.05, 0.38, 3.38), (1.30, 1.20, 0.94), leaf_d),
        ((0.35, -0.92, 3.55), (1.28, 1.18, 0.92), leaf_m),
        ((-0.55, -0.78, 3.75), (1.15, 1.12, 0.88), leaf_m),
        ((0.28, 0.18, 5.05), (1.18, 1.10, 0.92), leaf_s),
        ((-0.45, 0.25, 4.82), (0.98, 0.95, 0.82), leaf_s),
    ]
    rng = random.Random(303)
    for idx, (loc, sc, mat) in enumerate(puffs):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1.0, location=loc)
        p = bpy.context.active_object
        for v in p.data.vertices:
            j = rng.uniform(0.88, 1.14)
            v.co.x *= sc[0] * j
            v.co.y *= sc[1] * j
            v.co.z *= sc[2] * (0.85 if v.co.z < 0 else 1.08) * j
        smooth(p); assign(p, mat)

    export_glb("anime_tree.glb")
    # Also overwrite cedar_tree.glb so legacy refs immediately get lush anime trees!
    export_glb("cedar_tree.glb")


def build_tempest_house():
    clear_scene()
    stone = make_mat("Foundation", (0.28, 0.30, 0.36), roughness=0.82)
    wall = make_mat("PlasterWall", (0.90, 0.86, 0.78), roughness=0.72)
    wood = make_mat("Timber", (0.38, 0.22, 0.13), roughness=0.70, image_file="anime_timber.png")
    roof = make_mat("TiledRoof", (0.16, 0.22, 0.36), roughness=0.58, image_file="anime_roof.png")
    shoji = make_mat("ShojiGlow", (1.0, 0.86, 0.56), emission=(1.0, 0.78, 0.36), emission_strength=2.2, image_file="shoji_glow.png")
    gold = make_mat("GoldCap", (0.96, 0.76, 0.28), metallic=0.82, roughness=0.28)

    # Raised stone foundation plinth.
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0.35))
    fn = bpy.context.active_object; fn.scale = (5.2, 4.4, 0.7); bpy.ops.object.transform_apply(scale=True)
    add_bevel(fn, 0.05, 1); assign(fn, stone)

    # Plaster timber-framed walls.
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 2.05))
    wl = bpy.context.active_object; wl.scale = (4.7, 3.8, 2.8); bpy.ops.object.transform_apply(scale=True)
    assign(wl, wall)

    # Timber corner & frame beams.
    for sx in (-2.38, 0.0, 2.38):
        for sy in (-1.92, 1.92):
            bpy.ops.mesh.primitive_cube_add(size=1.0, location=(sx, sy, 2.05))
            bm = bpy.context.active_object; bm.scale = (0.24, 0.24, 2.9); bpy.ops.object.transform_apply(scale=True)
            box_uv(bm, 0.5); assign(bm, wood)
    for bz in (0.76, 2.08, 3.42):
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, -1.94, bz))
        hz = bpy.context.active_object; hz.scale = (5.0, 0.22, 0.20); bpy.ops.object.transform_apply(scale=True)
        box_uv(hz, 0.5); assign(hz, wood)

    # Glowing warm Japanese shoji doorway & side windows!
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, -1.92, 1.48))
    dr = bpy.context.active_object; dr.scale = (1.35, 0.08, 1.52); bpy.ops.object.transform_apply(scale=True)
    box_uv(dr, 0.75); assign(dr, shoji)
    for sx in (-1.55, 1.55):
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(sx, -1.92, 2.52))
        wn = bpy.context.active_object; wn.scale = (0.95, 0.08, 0.78); bpy.ops.object.transform_apply(scale=True)
        box_uv(wn, 1.0); assign(wn, shoji)

    # Sweeping curved Japanese gable roof!
    for sgn in (-1, 1):
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, sgn * 1.48, 4.12), rotation=(sgn * 0.54, 0, 0))
        rf = bpy.context.active_object; rf.scale = (6.1, 3.35, 0.28); bpy.ops.object.transform_apply(scale=True)
        for v in rf.data.vertices:
            v.co.z += (abs(v.co.x) / 3.1) ** 2 * 0.28
        box_uv(rf, 0.45); smooth(rf); assign(rf, roof)

    # Ornate ridge beam with gold endcaps.
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.22, depth=6.3, location=(0, 0, 5.02), rotation=(0, math.pi * 0.5, 0))
    rg = bpy.context.active_object; assign(rg, stone)
    for sgn in (-1, 1):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=8, radius=0.26, location=(sgn * 3.18, 0, 5.05))
        cp = bpy.context.active_object; assign(cp, gold)

    export_glb("tempest_house.glb")


def build_tempest_shrine_hall():
    clear_scene()
    stone = make_mat("HallStone", (0.24, 0.26, 0.34), roughness=0.78)
    wood = make_mat("HallWood", (0.48, 0.16, 0.14), roughness=0.62)
    wall = make_mat("HallWall", (0.94, 0.90, 0.84), roughness=0.72)
    roof = make_mat("HallRoof", (0.14, 0.19, 0.35), roughness=0.52, image_file="anime_roof.png")
    shoji = make_mat("HallGlow", (1.0, 0.88, 0.62), emission=(1.0, 0.80, 0.42), emission_strength=2.5, image_file="shoji_glow.png")
    banner = make_mat("TempestBanner", (0.48, 0.26, 0.92), emission=(0.48, 0.26, 0.92), emission_strength=0.4)
    gold = make_mat("HallGold", (0.98, 0.78, 0.26), metallic=0.88, roughness=0.24)

    # Grand two-tier stone dais + entrance stairs.
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0.45))
    b1 = bpy.context.active_object; b1.scale = (10.2, 6.8, 0.9); bpy.ops.object.transform_apply(scale=True)
    add_bevel(b1, 0.06, 1); assign(b1, stone)
    for i in range(4):
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, -3.55 - i * 0.42, 0.72 - i * 0.18))
        st = bpy.context.active_object; st.scale = (3.6, 0.46, 0.22); bpy.ops.object.transform_apply(scale=True)
        assign(st, stone)

    # Main hall walls & pillars.
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0.3, 2.55))
    wl = bpy.context.active_object; wl.scale = (8.2, 5.2, 3.3); bpy.ops.object.transform_apply(scale=True)
    assign(wl, wall)
    for x in (-4.4, -2.0, 2.0, 4.4):
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.26, depth=3.6, location=(x, -2.5, 2.65))
        assign(bpy.context.active_object, wood)
    # Glowing shoji entrance screen.
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, -2.35, 2.25))
    gl = bpy.context.active_object; gl.scale = (3.4, 0.1, 2.6); bpy.ops.object.transform_apply(scale=True)
    box_uv(gl, 0.6); assign(gl, shoji)

    # Hanging violet Tempest heraldic banners.
    for x in (-3.2, 3.2):
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(x, -2.62, 2.55))
        bn = bpy.context.active_object; bn.scale = (0.72, 0.05, 1.85); bpy.ops.object.transform_apply(scale=True)
        assign(bn, banner)

    # Sweeping double-tiered pagoda roofs!
    for lvl, (w, d, z) in enumerate([(12.2, 8.6, 4.75), (8.2, 6.2, 7.15)]):
        for sgn in (-1, 1):
            bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, sgn * d * 0.24, z), rotation=(sgn * 0.44, 0, 0))
            rf = bpy.context.active_object; rf.scale = (w, d * 0.56, 0.34); bpy.ops.object.transform_apply(scale=True)
            for v in rf.data.vertices:
                v.co.z += (abs(v.co.x) / (w * 0.5)) ** 2 * 0.62
            box_uv(rf, 0.35); smooth(rf); assign(rf, roof)
        if lvl == 0:
            bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0.3, 6.05))
            up = bpy.context.active_object; up.scale = (6.4, 4.2, 1.8); bpy.ops.object.transform_apply(scale=True)
            assign(up, wall)

    bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.28, depth=8.6, location=(0, 0, 8.55), rotation=(0, math.pi * 0.5, 0))
    assign(bpy.context.active_object, gold)

    export_glb("tempest_shrine_hall.glb")


def build_lantern_post():
    clear_scene()
    wood = make_mat("PostWood", (0.28, 0.16, 0.12), roughness=0.72)
    glow = make_mat("PaperLantern", (1.0, 0.84, 0.44), emission=(1.0, 0.78, 0.30), emission_strength=3.8)
    cap = make_mat("CapSlate", (0.14, 0.18, 0.26), roughness=0.58)

    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.11, depth=3.4, location=(0, 0, 1.7))
    assign(bpy.context.active_object, wood)
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.35, 0, 3.2))
    arm = bpy.context.active_object; arm.scale = (0.9, 0.14, 0.14); bpy.ops.object.transform_apply(scale=True)
    assign(arm, wood)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=10, radius=0.24, location=(0.68, 0, 2.75))
    lt = bpy.context.active_object; lt.scale = (0.9, 0.9, 1.25); bpy.ops.object.transform_apply(scale=True)
    smooth(lt); assign(lt, glow)
    bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.34, radius2=0.05, depth=0.22, location=(0.68, 0, 3.04))
    assign(bpy.context.active_object, cap)
    export_glb("lantern_post.glb")


def build_mountain_ridge():
    clear_scene()
    rock = make_mat("PeakRock", (0.20, 0.24, 0.36), roughness=0.92)
    snow = make_mat("PeakMist", (0.58, 0.64, 0.82), roughness=0.85)
    rng = random.Random(909)
    for i, (x, r, h) in enumerate([(-6.5, 5.2, 13.5), (-1.2, 6.4, 18.0), (5.0, 5.6, 15.0)]):
        bpy.ops.mesh.primitive_cone_add(vertices=9, radius1=r, radius2=0.35, depth=h, location=(x, 0, h * 0.48))
        pk = bpy.context.active_object
        for v in pk.data.vertices:
            if v.co.z < h * 0.4:
                v.co.x *= rng.uniform(0.84, 1.18)
                v.co.y *= rng.uniform(0.75, 1.15)
        assign(pk, rock)
        bpy.ops.mesh.primitive_cone_add(vertices=9, radius1=r * 0.34, radius2=0.12, depth=h * 0.36, location=(x, 0, h * 0.82))
        sn = bpy.context.active_object; assign(sn, snow)
    export_glb("mountain_ridge.glb")


def build_magma_pillar():
    clear_scene()
    basalt = make_mat("Basalt", (0.14, 0.08, 0.10), roughness=0.86, image_file="magma_basalt.png")
    lava = make_mat("LavaVein", (1.0, 0.38, 0.06), emission=(1.0, 0.42, 0.08), emission_strength=3.6)
    bpy.ops.mesh.primitive_cone_add(vertices=7, radius1=1.35, radius2=0.38, depth=6.2, location=(0, 0, 3.0))
    p = bpy.context.active_object; box_uv(p, 0.35); assign(p, basalt)
    bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.65, radius2=0.12, depth=2.8, location=(0.95, 0.3, 1.4), rotation=(0.15, 0.25, 0))
    s = bpy.context.active_object; assign(s, basalt)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.42, location=(0, 0, 6.0))
    c = bpy.context.active_object; assign(c, lava)
    export_glb("magma_pillar.glb")


def build_bush_flower():
    clear_scene()
    leaf = make_mat("BushLeaf", (0.14, 0.44, 0.22), roughness=0.72)
    blossom = make_mat("HipokuteGlow", (0.42, 0.94, 1.0), emission=(0.42, 0.94, 1.0), emission_strength=2.4)
    gold = make_mat("SunPetal", (1.0, 0.86, 0.36), emission=(1.0, 0.82, 0.28), emission_strength=1.5)
    for loc, r in [((0, 0, 0.36), 0.52), ((0.42, 0.14, 0.28), 0.38), ((-0.40, -0.10, 0.28), 0.36)]:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=r, location=loc)
        p = bpy.context.active_object; p.scale = (1.1, 1.0, 0.78); smooth(p); assign(p, leaf)
    for i, (fx, fy, fz) in enumerate([(-0.18, -0.35, 0.52), (0.28, -0.26, 0.48), (0.04, 0.08, 0.72), (-0.42, 0.04, 0.42)]):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=6, ring_count=5, radius=0.075, location=(fx, fy, fz))
        assign(bpy.context.active_object, blossom if i % 2 == 0 else gold)
    export_glb("bush_flower.glb")


def build_stone_bridge():
    clear_scene()
    wood = make_mat("BridgeWood", (0.44, 0.24, 0.14), roughness=0.74, image_file="anime_timber.png")
    rail = make_mat("BridgeRail", (0.64, 0.18, 0.16), roughness=0.60)
    gold = make_mat("RailGold", (0.96, 0.78, 0.28), metallic=0.82, roughness=0.28)
    segs = 11
    for i in range(segs):
        t = (i / (segs - 1)) - 0.5
        x = t * 6.4
        z = math.cos(t * math.pi) * 0.92
        pitch = math.sin(t * math.pi) * 0.42
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(x, 0, z), rotation=(0, pitch, 0))
        pl = bpy.context.active_object; pl.scale = (0.68, 2.55, 0.22); bpy.ops.object.transform_apply(scale=True)
        box_uv(pl, 0.6); assign(pl, wood)
        if i % 2 == 0:
            for sgn in (-1, 1):
                bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.08, depth=0.95, location=(x, sgn * 1.18, z + 0.52))
                assign(bpy.context.active_object, rail)
                bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.10, location=(x, sgn * 1.18, z + 1.02))
                assign(bpy.context.active_object, gold)
    export_glb("stone_bridge.glb")


def build_crystal_cluster_grand():
    clear_scene()
    rock = make_mat("BaseRock", (0.10, 0.13, 0.24), roughness=0.86)
    crys_a = make_mat("CrystalViolet", (0.48, 0.26, 0.94), metallic=0.35, roughness=0.16,
                      emission=(0.48, 0.30, 1.0), emission_strength=1.45)
    crys_b = make_mat("CrystalCyan", (0.20, 0.78, 0.98), metallic=0.35, roughness=0.16,
                      emission=(0.24, 0.84, 1.0), emission_strength=1.35)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.85, location=(0, 0, 0.22))
    base = bpy.context.active_object; base.scale = (1.35, 1.2, 0.45); bpy.ops.object.transform_apply(scale=True); assign(base, rock)
    spires = [
        ((0.0, 0.0, 1.55), (0.04, -0.04, 0.1), 0.36, 3.0, crys_a),
        ((0.55, 0.20, 1.05), (0.26, 0.32, 0.4), 0.26, 2.15, crys_b),
        ((-0.58, -0.14, 0.98), (-0.22, -0.40, -0.3), 0.24, 1.95, crys_a),
        ((0.24, -0.48, 0.82), (-0.42, 0.12, 0.8), 0.20, 1.62, crys_b),
        ((-0.26, 0.48, 0.76), (0.38, -0.24, -0.5), 0.19, 1.48, crys_a),
    ]
    for loc, rot, rad, h, mat in spires:
        bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=rad, depth=h * 0.74, location=loc, rotation=rot)
        assign(bpy.context.active_object, mat)
        tip_dir = Euler(rot).to_matrix() @ Vector((0, 0, h * 0.54))
        bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=rad, radius2=0.0, depth=h * 0.38, location=Vector(loc) + tip_dir, rotation=rot)
        assign(bpy.context.active_object, mat)
    export_glb("crystal_cluster.glb")


def main():
    build_anime_tree()
    build_tempest_house()
    build_tempest_shrine_hall()
    build_lantern_post()
    build_mountain_ridge()
    build_magma_pillar()
    build_bush_flower()
    build_stone_bridge()
    build_crystal_cluster_grand()
    print(f"All next-gen world architecture & nature .glb assets exported to {OUT_DIR}")


if __name__ == "__main__":
    main()
