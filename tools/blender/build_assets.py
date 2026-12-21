"""Headless Blender 5.3.1 generator for Tempest Origins Full 3D (.glb) assets.

Run: blender --background --python tools/blender/build_assets.py
Outputs crisp, beveled, multi-material .glb models to game/assets/models3d/.
All geometry is 100% original procedural art — offline, free, editable in Blender GUI.
"""
import bpy
import math
import os
import random
from mathutils import Vector, Euler

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUT_DIR = os.path.join(ROOT, "game", "assets", "models3d")
os.makedirs(OUT_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, color, metallic=0.0, roughness=0.65, emission=None, emission_strength=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*color, 1.0)
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if emission and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def assign(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)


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
    print(f"[EXPORT] {path} ({os.path.getsize(path)} bytes)")


def add_bevel(obj, width=0.04, segments=2):
    mod = obj.modifiers.new(name="Bevel", type="BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)


def build_cedar_tree():
    clear_scene()
    bark = make_mat("Bark", (0.24, 0.14, 0.10), roughness=0.92)
    leaf_dark = make_mat("LeafDark", (0.08, 0.28, 0.20), roughness=0.78)
    leaf_mid = make_mat("LeafMid", (0.14, 0.42, 0.28), roughness=0.74)
    leaf_tip = make_mat("LeafTip", (0.22, 0.56, 0.34), roughness=0.70)

    # Flared organic trunk.
    bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.42, radius2=0.16, depth=2.6, location=(0, 0, 1.3))
    trunk = bpy.context.active_object
    trunk.name = "Trunk"
    assign(trunk, bark)
    # Slight organic twist.
    for v in trunk.data.vertices:
        if v.co.z > 0.2:
            v.co.x += math.sin(v.co.z * 0.9) * 0.08

    # Root flares.
    for i in range(4):
        ang = i * (math.pi * 0.5) + 0.35
        bpy.ops.mesh.primitive_cone_add(
            vertices=6, radius1=0.22, radius2=0.05, depth=0.95,
            location=(math.cos(ang) * 0.30, math.sin(ang) * 0.30, 0.22),
            rotation=(math.sin(ang) * 1.15, -math.cos(ang) * 1.15, 0)
        )
        root = bpy.context.active_object
        root.name = f"Root_{i}"
        assign(root, bark)

    # 4 tiered scalloped foliage canopies.
    tiers = [
        (1.85, 1.75, 1.55, leaf_dark),
        (2.85, 1.48, 1.42, leaf_dark),
        (3.80, 1.15, 1.32, leaf_mid),
        (4.62, 0.78, 1.18, leaf_tip),
    ]
    for idx, (z, r, h, mat) in enumerate(tiers):
        bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=r, radius2=0.12, depth=h, location=(0, 0, z))
        c = bpy.context.active_object
        c.name = f"Canopy_{idx}"
        c.rotation_euler.z = idx * 0.31
        for i, v in enumerate(c.data.vertices):
            if v.co.z < 0 and i % 2 == 0:
                v.co.x *= 0.84
                v.co.y *= 0.84
                v.co.z -= 0.14
        assign(c, mat)

    export_glb("cedar_tree.glb")


def build_rune_arch():
    clear_scene()
    stone = make_mat("Stone", (0.16, 0.19, 0.28), roughness=0.72)
    trim = make_mat("StoneTrim", (0.28, 0.33, 0.45), roughness=0.62)
    rune = make_mat("RuneGlow", (0.45, 0.88, 1.0), emission=(0.45, 0.88, 1.0), emission_strength=4.0)

    for sgn in (-1, 1):
        # Plinth.
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(sgn * 2.1, 0, 0.25))
        base = bpy.context.active_object
        base.scale = (1.15, 1.15, 0.5)
        bpy.ops.object.transform_apply(scale=True)
        add_bevel(base, 0.05, 1)
        assign(base, trim)

        # Pillar shaft.
        bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.38, depth=4.0, location=(sgn * 2.1, 0, 2.4))
        col = bpy.context.active_object
        add_bevel(col, 0.03, 1)
        assign(col, stone)

        # Capital.
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(sgn * 2.1, 0, 4.45))
        cap = bpy.context.active_object
        cap.scale = (1.05, 1.05, 0.36)
        bpy.ops.object.transform_apply(scale=True)
        add_bevel(cap, 0.05, 1)
        assign(cap, trim)

        # Glowing rune inlay strip.
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(sgn * 2.1, -0.37, 2.4))
        strip = bpy.context.active_object
        strip.scale = (0.09, 0.06, 2.9)
        bpy.ops.object.transform_apply(scale=True)
        assign(strip, rune)

    # Curved overhead arch segments.
    segs = 7
    for i in range(segs):
        t = (i + 0.5) / segs
        ang = math.pi * t
        x = math.cos(ang) * 2.1
        z = 4.45 + math.sin(ang) * 1.45
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(x, 0, z), rotation=(0, -ang + math.pi * 0.5, 0))
        seg = bpy.context.active_object
        seg.scale = (0.86, 0.85, 0.58)
        bpy.ops.object.transform_apply(scale=True)
        add_bevel(seg, 0.04, 1)
        assign(seg, trim if i == segs // 2 else stone)

    export_glb("rune_arch.glb")


def build_crystal_cluster():
    clear_scene()
    rock = make_mat("BaseRock", (0.10, 0.12, 0.19), roughness=0.88)
    crys = make_mat("Crystal", (0.48, 0.25, 0.92), metallic=0.35, roughness=0.14,
                    emission=(0.55, 0.35, 1.0), emission_strength=2.2)

    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.65, location=(0, 0, 0.18))
    base = bpy.context.active_object
    base.scale = (1.3, 1.15, 0.45)
    bpy.ops.object.transform_apply(scale=True)
    assign(base, rock)

    spires = [
        ((0.0, 0.0, 1.05), (0.06, -0.05, 0.1), 0.30, 2.05),
        ((0.42, 0.16, 0.72), (0.28, 0.34, 0.4), 0.22, 1.45),
        ((-0.44, -0.10, 0.68), (-0.22, -0.42, -0.3), 0.20, 1.32),
        ((0.18, -0.38, 0.56), (-0.42, 0.12, 0.8), 0.17, 1.10),
        ((-0.22, 0.36, 0.52), (0.38, -0.25, -0.5), 0.16, 0.96),
    ]
    for idx, (loc, rot, rad, h) in enumerate(spires):
        bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=rad, depth=h * 0.78, location=loc, rotation=rot)
        shaft = bpy.context.active_object
        shaft.name = f"Spire_{idx}"
        assign(shaft, crys)
        # Tapered sharp crystal tip.
        tip_dir = Euler(rot).to_matrix() @ Vector((0, 0, h * 0.55))
        bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=rad, radius2=0.0, depth=h * 0.34,
                                        location=Vector(loc) + tip_dir, rotation=rot)
        tip = bpy.context.active_object
        tip.name = f"Tip_{idx}"
        assign(tip, crys)

    export_glb("crystal_cluster.glb")


def build_brazier():
    clear_scene()
    iron = make_mat("Iron", (0.14, 0.14, 0.18), metallic=0.85, roughness=0.38)
    ember = make_mat("Ember", (1.0, 0.36, 0.08), emission=(1.0, 0.42, 0.08), emission_strength=4.5)

    for i in range(3):
        ang = i * math.tau / 3.0
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=6, radius=0.07, depth=1.25,
            location=(math.cos(ang) * 0.36, math.sin(ang) * 0.36, 0.56),
            rotation=(math.sin(ang) * 0.25, -math.cos(ang) * 0.25, 0)
        )
        assign(bpy.context.active_object, iron)

    bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.52, depth=0.34, location=(0, 0, 1.18))
    bowl = bpy.context.active_object
    for v in bowl.data.vertices:
        if v.co.z < 0:
            v.co.x *= 0.62
            v.co.y *= 0.62
    add_bevel(bowl, 0.03, 1)
    assign(bowl, iron)

    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.32, location=(0, 0, 1.38))
    core = bpy.context.active_object
    core.scale = (1.1, 1.1, 0.72)
    bpy.ops.object.transform_apply(scale=True)
    assign(core, ember)

    export_glb("brazier.glb")


def build_tempest_gate():
    clear_scene()
    wood = make_mat("Timber", (0.42, 0.16, 0.13), roughness=0.68)
    dark = make_mat("DarkBeam", (0.14, 0.11, 0.13), roughness=0.72)
    lantern_glow = make_mat("Lantern", (1.0, 0.80, 0.38), emission=(1.0, 0.72, 0.25), emission_strength=3.6)

    for sgn in (-1, 1):
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(sgn * 1.9, 0, 0.22))
        b = bpy.context.active_object
        b.scale = (0.72, 0.72, 0.44)
        bpy.ops.object.transform_apply(scale=True)
        add_bevel(b, 0.04, 1)
        assign(b, dark)

        bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.22, depth=3.6, location=(sgn * 1.9, 0, 2.0))
        assign(bpy.context.active_object, wood)

        bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=8, radius=0.24, location=(sgn * 1.9, -0.42, 2.65))
        l = bpy.context.active_object
        l.scale = (0.85, 0.85, 1.25)
        bpy.ops.object.transform_apply(scale=True)
        assign(l, lantern_glow)

    # Lower beam (nuki).
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 3.05))
    nuki = bpy.context.active_object
    nuki.scale = (4.8, 0.28, 0.28)
    bpy.ops.object.transform_apply(scale=True)
    add_bevel(nuki, 0.03, 1)
    assign(nuki, wood)

    # Top curved crossbeam (kasagi).
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 3.85))
    top = bpy.context.active_object
    top.scale = (5.8, 0.56, 0.34)
    bpy.ops.object.transform_apply(scale=True)
    for v in top.data.vertices:
        v.co.z += (v.co.x ** 2) * 0.045
    add_bevel(top, 0.03, 1)
    assign(top, dark)

    export_glb("tempest_gate.glb")


def build_boulder():
    clear_scene()
    rock = make_mat("MossyRock", (0.19, 0.22, 0.26), roughness=0.90)
    rng = random.Random(77)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.85, location=(0, 0, 0.45))
    b = bpy.context.active_object
    for v in b.data.vertices:
        s = rng.uniform(0.84, 1.18)
        v.co.x *= s * 1.15
        v.co.y *= s
        v.co.z = max(0.0, v.co.z * s * 0.78)
    assign(b, rock)
    export_glb("boulder.glb")


def build_rimuru_human_3d():
    clear_scene()
    skin = make_mat("Skin", (0.96, 0.80, 0.70), roughness=0.55)
    hair = make_mat("SilverIceHair", (0.52, 0.80, 0.98), roughness=0.36)
    coat = make_mat("ObsidianCoat", (0.09, 0.12, 0.22), roughness=0.58)
    fur = make_mat("FurCollar", (0.86, 0.78, 0.66), roughness=0.85)
    scarf = make_mat("VioletScarf", (0.54, 0.36, 0.96), roughness=0.55)
    gold = make_mat("GoldTrim", (0.96, 0.78, 0.34), metallic=0.8, roughness=0.3)
    blade = make_mat("KatanaBlade", (0.82, 0.94, 1.0), metallic=0.95, roughness=0.14)
    mask_m = make_mat("Mask", (0.96, 0.96, 0.98), roughness=0.35)
    eye_m = make_mat("GoldEyes", (0.95, 0.65, 0.15), emission=(0.95, 0.65, 0.15), emission_strength=0.9)

    # Legs / boots.
    for idx, sgn in enumerate((-1, 1)):
        bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.11, depth=0.68, location=(sgn * 0.15, 0, 0.34))
        leg = bpy.context.active_object
        leg.name = f"Leg_{idx}"
        assign(leg, coat)

    # Flared Tempest trench coat body.
    bpy.ops.mesh.primitive_cone_add(vertices=14, radius1=0.46, radius2=0.26, depth=0.92, location=(0, 0, 0.88))
    torso = bpy.context.active_object
    torso.name = "Torso"
    assign(torso, coat)

    # Waist belt & gold buckle.
    bpy.ops.mesh.primitive_cylinder_add(vertices=14, radius=0.31, depth=0.09, location=(0, 0, 0.95))
    belt = bpy.context.active_object
    belt.name = "Belt"
    assign(belt, scarf)
    bpy.ops.mesh.primitive_cube_add(size=0.10, location=(0, -0.30, 0.95))
    assign(bpy.context.active_object, gold)

    # Fur collar.
    bpy.ops.mesh.primitive_torus_add(major_radius=0.25, minor_radius=0.09, location=(0, 0, 1.32))
    assign(bpy.context.active_object, fur)

    # Flowing violet scarf tail (named for dynamic sway!).
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.14, 0.38, 1.05), rotation=(0.45, 0.0, -0.2))
    tail = bpy.context.active_object
    tail.name = "ScarfTail"
    tail.scale = (0.18, 0.06, 0.72)
    bpy.ops.object.transform_apply(scale=True)
    assign(tail, scarf)

    # Arms.
    for idx, sgn in enumerate((-1, 1)):
        bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.085, depth=0.52,
                                            location=(sgn * 0.33, 0, 1.08), rotation=(0, sgn * 0.24, 0))
        arm = bpy.context.active_object
        arm.name = f"Arm_{idx}"
        assign(arm, coat)

    # Head.
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=12, radius=0.28, location=(0, 0, 1.62))
    head = bpy.context.active_object
    head.name = "Head"
    assign(head, skin)

    # Expressive amber eyes (positioned clearly in front of the head sphere).
    for sgn in (-1, 1):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.056,
                                             location=(sgn * 0.105, -0.275, 1.59))
        e = bpy.context.active_object
        e.scale = (1.0, 0.42, 1.25)
        bpy.ops.object.transform_apply(scale=True)
        assign(e, eye_m)

    # Sculpted flowing silver-ice hair cap (shifted slightly back so face & eyes read cleanly!) + strands.
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=0.31, location=(0, 0.10, 1.72))
    hcap = bpy.context.active_object
    assign(hcap, hair)
    for i in range(6):
        ang = (i - 2.5) * 0.34
        bpy.ops.mesh.primitive_cone_add(
            vertices=6, radius1=0.11, radius2=0.01, depth=0.72,
            location=(math.sin(ang) * 0.22, 0.20 + math.cos(ang) * 0.08, 1.38),
            rotation=(-0.18, ang * 0.25, 0)
        )
        assign(bpy.context.active_object, hair)

    # Brow mask (Shizu's keepsake!).
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=0.16, location=(0, -0.22, 1.82))
    msk = bpy.context.active_object
    msk.scale = (1.15, 0.42, 0.72)
    bpy.ops.object.transform_apply(scale=True)
    assign(msk, mask_m)

    # Katana sword at right hand!
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.56, -0.35, 1.02), rotation=(1.2, 0.0, -0.28))
    sword = bpy.context.active_object
    sword.name = "Sword"
    sword.scale = (0.04, 0.09, 1.28)
    bpy.ops.object.transform_apply(scale=True)
    assign(sword, blade)

    export_glb("rimuru_human_3d.glb")


def build_ifrit_3d():
    clear_scene()
    armor = make_mat("CrimsonArmor", (0.28, 0.06, 0.10), metallic=0.4, roughness=0.45)
    fire = make_mat("FireCore", (1.0, 0.38, 0.06), emission=(1.0, 0.44, 0.08), emission_strength=4.2)
    gold = make_mat("EmberGold", (1.0, 0.78, 0.22), emission=(1.0, 0.76, 0.2), emission_strength=2.8)
    horn_m = make_mat("ObsidianHorn", (0.10, 0.05, 0.08), metallic=0.3, roughness=0.35)

    # Tapered flaming spirit torso.
    bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=0.30, radius2=0.88, depth=1.8, location=(0, 0, 1.45))
    assign(bpy.context.active_object, armor)
    # Molten chest core.
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.42, location=(0, -0.35, 1.75))
    assign(bpy.context.active_object, fire)
    # Head.
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=10, radius=0.42, location=(0, 0, 2.72))
    assign(bpy.context.active_object, armor)
    # Flaming crown spikes.
    for i in range(5):
        ang = (i - 2) * 0.36
        bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.14, radius2=0.0, depth=0.68,
                                        location=(math.sin(ang) * 0.32, 0.02, 3.22),
                                        rotation=(0, -ang * 0.5, 0))
        assign(bpy.context.active_object, gold)
    # Massive curved horns.
    for sgn in (-1, 1):
        bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.16, radius2=0.02, depth=1.35,
                                        location=(sgn * 0.56, 0.12, 3.28),
                                        rotation=(0.15, -sgn * 0.55, 0))
        assign(bpy.context.active_object, horn_m)
        # Floating blazing gauntlets.
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.36, location=(sgn * 1.25, -0.25, 1.78))
        assign(bpy.context.active_object, fire)
        # Fiery eyes.
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.075, location=(sgn * 0.15, -0.38, 2.74))
        assign(bpy.context.active_object, gold)

    export_glb("ifrit_3d.glb")


def build_direwolf_3d():
    clear_scene()
    fur = make_mat("MidnightFur", (0.16, 0.19, 0.31), roughness=0.78)
    mane = make_mat("SilverMane", (0.68, 0.76, 0.90), roughness=0.72)
    horn = make_mat("StarHorn", (0.45, 0.92, 1.0), emission=(0.45, 0.92, 1.0), emission_strength=2.2)
    eye = make_mat("WolfEye", (1.0, 0.72, 0.22), emission=(1.0, 0.72, 0.22), emission_strength=1.8)

    # Torso.
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=10, radius=0.45, location=(0, 0, 0.78))
    body = bpy.context.active_object
    body.scale = (0.78, 1.55, 0.85)
    bpy.ops.object.transform_apply(scale=True)
    assign(body, fur)

    # Silver chest mane.
    bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=8, radius=0.44, location=(0, -0.45, 0.92))
    m = bpy.context.active_object
    m.scale = (0.86, 0.80, 0.88)
    bpy.ops.object.transform_apply(scale=True)
    assign(m, mane)

    # Head + snout.
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=10, radius=0.31, location=(0, -0.82, 1.18))
    assign(bpy.context.active_object, fur)
    bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.18, radius2=0.06, depth=0.45,
                                    location=(0, -1.16, 1.10), rotation=(math.pi * 0.52, 0, 0))
    assign(bpy.context.active_object, mane)

    # Star horn + ears + eyes.
    bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.09, radius2=0.0, depth=0.58,
                                    location=(0, -0.92, 1.54), rotation=(0.35, 0, 0))
    assign(bpy.context.active_object, horn)
    for sgn in (-1, 1):
        bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.10, radius2=0.0, depth=0.34,
                                        location=(sgn * 0.20, -0.74, 1.48), rotation=(-0.15, -sgn * 0.25, 0))
        assign(bpy.context.active_object, fur)
        bpy.ops.mesh.primitive_uv_sphere_add(segments=6, ring_count=5, radius=0.045, location=(sgn * 0.14, -1.04, 1.24))
        assign(bpy.context.active_object, eye)

    # 4 legs.
    for idx, (lx, ly) in enumerate([(-0.22, -0.42), (0.22, -0.42), (-0.22, 0.44), (0.22, 0.44)]):
        bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.09, depth=0.68, location=(lx, ly, 0.34))
        leg = bpy.context.active_object
        leg.name = f"Leg_{idx}"
        assign(leg, fur)

    # Swept billowing tail.
    bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.19, radius2=0.04, depth=0.92,
                                    location=(0, 0.92, 1.05), rotation=(-0.95, 0, 0))
    assign(bpy.context.active_object, mane)

    export_glb("direwolf_3d.glb")


def main():
    build_cedar_tree()
    build_rune_arch()
    build_crystal_cluster()
    build_brazier()
    build_tempest_gate()
    build_boulder()
    build_rimuru_human_3d()
    build_ifrit_3d()
    build_direwolf_3d()
    print(f"All 9 Blender 3D .glb assets exported to {OUT_DIR}")


if __name__ == "__main__":
    main()
