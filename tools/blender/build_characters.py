"""Headless Blender 5.3.1 Anime Character Studio: rigged skeletal armatures,
sculpted anime hair/outfits, painted 512x512 face UVs, and baked NLA animations.

Run: "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" --background --python tools/blender/build_characters.py
Exports:
  - rimuru_human_3d.glb  (Idle, Run, Jump, Attack1, Attack2, Cast)
  - rimuru_slime_3d.glb  (Idle, Bounce)
  - direwolf_3d.glb      (Ranga: Idle, Run, Howl)
  - shuna_3d.glb         (Idle, Wave)
  - benimaru_3d.glb      (Idle, Ready)
  - gobta_3d.glb         (Idle, Wave)
  - ifrit_3d.glb         (Idle, Cast, Slam)
"""
import bpy
import math
import os
from mathutils import Vector, Euler

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUT_DIR = os.path.join(ROOT, "game", "assets", "models3d")
TEX_DIR = os.path.join(ROOT, "game", "assets", "textures3d")
os.makedirs(OUT_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = 30


def make_mat(name, color, metallic=0.0, roughness=0.58, emission=None, emission_strength=0.0, image_file=None):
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


def assign_mat(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)


def smooth(obj):
    if obj.type == "MESH":
        for p in obj.data.polygons:
            p.use_smooth = True


def apply_face_planar_uv(head_obj, radius=0.22):
    """Maps the painted 512x512 anime face PNG crisply onto the -Y front face hemisphere."""
    mesh = head_obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    uv_layer = mesh.uv_layers.active.data
    span = radius * 1.32
    for poly in mesh.polygons:
        is_front = poly.normal.y < -0.22
        for li in poly.loop_indices:
            v = mesh.vertices[mesh.loops[li].vertex_index].co
            if is_front and v.y < -0.04:
                u = 0.5 + (v.x / span)
                w = 0.5 + ((v.z + radius * 0.10) / span)
                if 0.0 <= u <= 1.0 and 0.0 <= w <= 1.0:
                    uv_layer[li].uv = (max(0.01, min(0.99, u)), max(0.01, min(0.99, w)))
                else:
                    uv_layer[li].uv = (0.04, 0.04)
            else:
                uv_layer[li].uv = (0.04, 0.04)


def make_armature(name, bones_def):
    """bones_def: list of (bone_name, head_xyz, tail_xyz, parent_name_or_None)."""
    arm_data = bpy.data.armatures.new(name + "_Data")
    arm_obj = bpy.data.objects.new(name, arm_data)
    bpy.context.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")
    created = {}
    for bname, head, tail, parent in bones_def:
        eb = arm_data.edit_bones.new(bname)
        eb.head = Vector(head)
        eb.tail = Vector(tail)
        if parent and parent in created:
            eb.parent = created[parent]
        created[bname] = eb
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in arm_obj.pose.bones:
        pb.rotation_mode = "XYZ"
    return arm_obj


def attach_to_bone(obj, arm_obj, bone_name):
    """Binds a mesh part rigidly to a single armature bone with clean glTF skin weights."""
    smooth(obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    vg = obj.vertex_groups.get(bone_name) or obj.vertex_groups.new(name=bone_name)
    all_verts = [v.index for v in obj.data.vertices]
    vg.add(all_verts, 1.0, "REPLACE")
    mod = obj.modifiers.new(name="Armature", type="ARMATURE")
    mod.object = arm_obj
    obj.parent = arm_obj


def add_nla_action(arm_obj, action_name, frame_end, keyframe_fn):
    """Creates a named Action, runs keyframe_fn(arm_obj), and pushes it as an NLA strip."""
    if not arm_obj.animation_data:
        arm_obj.animation_data_create()
    action = bpy.data.actions.new(name=action_name)
    arm_obj.animation_data.action = action
    # Reset pose.
    for pb in arm_obj.pose.bones:
        pb.location = (0, 0, 0)
        pb.rotation_euler = (0, 0, 0)
        pb.scale = (1, 1, 1)
    keyframe_fn(arm_obj, frame_end)
    track = arm_obj.animation_data.nla_tracks.new()
    track.name = action_name
    strip = track.strips.new(action_name, 1, action)
    strip.action_frame_start = 1
    strip.action_frame_end = frame_end
    arm_obj.animation_data.action = None


def rot_key(arm, bname, frame, rx=0.0, ry=0.0, rz=0.0):
    pb = arm.pose.bones.get(bname)
    if pb:
        pb.rotation_euler = (rx, ry, rz)
        pb.keyframe_insert(data_path="rotation_euler", frame=frame)


def loc_key(arm, bname, frame, lx=0.0, ly=0.0, lz=0.0):
    pb = arm.pose.bones.get(bname)
    if pb:
        pb.location = (lx, ly, lz)
        pb.keyframe_insert(data_path="location", frame=frame)


def add_anime_hair_lock(name, loc, rot, r_top, r_bot, length, mat, arm, bone, curve_y=0.06):
    # Note: in Blender primitive_cone_add, radius1 is BOTTOM (-Z / tip!), radius2 is TOP (+Z / root!).
    bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=r_bot, radius2=r_top, depth=length, location=loc, rotation=rot)
    lock = bpy.context.active_object
    lock.name = name
    for v in lock.data.vertices:
        t = (length * 0.5 - v.co.z) / max(0.01, length)  # 0 top root -> 1 bottom tip
        v.co.y += (t * t) * curve_y
        v.co.x *= 1.25
    assign_mat(lock, mat)
    attach_to_bone(lock, arm, bone)
    return lock


def export_glb(filename, with_anims=True):
    path = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.gltf(
        filepath=path,
        export_format="GLB",
        use_selection=False,
        export_apply=False,
        export_yup=True,
        export_materials="EXPORT",
        export_animations=with_anims,
        export_nla_strips=with_anims,
        export_animation_mode="NLA_TRACKS",
        export_force_sampling=True,
        export_skins=True,
    )
    print(f"[EXPORT-CHAR] {path} ({os.path.getsize(path)} bytes)")


def build_humanoid_rig(name="Armature", h_scale=1.0):
    s = h_scale
    bones = [
        ("Root", (0, 0, 0), (0, 0, 0.15 * s), None),
        ("Hips", (0, 0, 0.88 * s), (0, 0, 1.02 * s), "Root"),
        ("Spine", (0, 0, 1.02 * s), (0, 0, 1.24 * s), "Hips"),
        ("Chest", (0, 0, 1.24 * s), (0, 0, 1.44 * s), "Spine"),
        ("Neck", (0, 0, 1.44 * s), (0, 0, 1.54 * s), "Chest"),
        ("Head", (0, 0, 1.54 * s), (0, 0, 1.88 * s), "Neck"),
        ("HairBack", (0, 0.14 * s, 1.62 * s), (0, 0.24 * s, 1.18 * s), "Head"),
        ("Scarf", (0, 0.14 * s, 1.38 * s), (0, 0.34 * s, 0.96 * s), "Chest"),
        ("Arm_L", (-0.21 * s, 0, 1.38 * s), (-0.42 * s, 0, 1.06 * s), "Chest"),
        ("ForeArm_L", (-0.42 * s, 0, 1.06 * s), (-0.48 * s, -0.04 * s, 0.78 * s), "Arm_L"),
        ("Arm_R", (0.21 * s, 0, 1.38 * s), (0.42 * s, 0, 1.06 * s), "Chest"),
        ("ForeArm_R", (0.42 * s, 0, 1.06 * s), (0.48 * s, -0.04 * s, 0.78 * s), "Arm_R"),
        ("Leg_L", (-0.11 * s, 0, 0.86 * s), (-0.11 * s, 0, 0.44 * s), "Hips"),
        ("Shin_L", (-0.11 * s, 0, 0.44 * s), (-0.11 * s, -0.04 * s, 0.04 * s), "Leg_L"),
        ("Leg_R", (0.11 * s, 0, 0.86 * s), (0.11 * s, 0, 0.44 * s), "Hips"),
        ("Shin_R", (0.11 * s, 0, 0.44 * s), (0.11 * s, -0.04 * s, 0.04 * s), "Leg_R"),
    ]
    return make_armature(name, bones)


def add_standard_humanoid_anims(arm, is_hero=True):
    # IDLE (60 frames, gentle breathing + scarf/hair sway)
    def anim_idle(a, fe):
        for f, p in [(1, 0.0), (16, 0.5), (31, 1.0), (46, 0.5), (60, 0.0)]:
            s = math.sin(p * math.pi * 2.0)
            loc_key(a, "Hips", f, 0, 0, s * 0.025)
            rot_key(a, "Spine", f, s * 0.03, 0, 0)
            rot_key(a, "Chest", f, s * 0.04, 0, 0)
            rot_key(a, "Head", f, -s * 0.03, math.sin(p * math.pi) * 0.04, 0)
            rot_key(a, "HairBack", f, 0.06 + s * 0.06, 0, s * 0.05)
            rot_key(a, "Scarf", f, 0.14 + s * 0.10, 0, math.cos(p * math.pi * 2.0) * 0.08)
            rot_key(a, "Arm_L", f, 0.04 + s * 0.03, 0, -0.06)
            rot_key(a, "Arm_R", f, -0.04 - s * 0.03, 0, 0.06)
    add_nla_action(arm, "Idle", 60, anim_idle)

    if not is_hero:
        # NPC WAVE (45 frames)
        def anim_wave(a, fe):
            for f, rx, rz in [(1, 0.0, -0.10), (10, -0.4, -1.9), (20, -0.4, -2.35), (30, -0.4, -1.85), (45, 0.0, -0.10)]:
                rot_key(a, "Arm_R", f, rx, 0, rz)
                rot_key(a, "ForeArm_R", f, -0.25 if f in (10, 20, 30) else 0.0, 0, 0)
                rot_key(a, "Head", f, -0.05, 0.08 if f == 20 else 0.0, 0)
        add_nla_action(arm, "Wave", 45, anim_wave)
        return

    # RUN (24 frames, energetic anime sprint leaning forward)
    def anim_run(a, fe):
        for f, ph in [(1, 0.0), (7, 0.25), (13, 0.5), (19, 0.75), (24, 1.0)]:
            s = math.sin(ph * math.pi * 2.0)
            c = math.cos(ph * math.pi * 2.0)
            loc_key(a, "Hips", f, 0, 0, abs(s) * 0.06 - 0.02)
            rot_key(a, "Spine", f, -0.22, s * 0.12, 0)
            rot_key(a, "Chest", f, -0.12, s * 0.15, 0)
            rot_key(a, "Head", f, 0.24, -s * 0.12, 0)
            rot_key(a, "HairBack", f, 0.42 + abs(s) * 0.14, 0, s * 0.08)
            rot_key(a, "Scarf", f, 0.65 + c * 0.16, 0, s * 0.16)
            rot_key(a, "Leg_L", f, s * 0.85, 0, 0)
            rot_key(a, "Shin_L", f, -max(0.0, -c) * 0.95, 0, 0)
            rot_key(a, "Leg_R", f, -s * 0.85, 0, 0)
            rot_key(a, "Shin_R", f, -max(0.0, c) * 0.95, 0, 0)
            rot_key(a, "Arm_L", f, -s * 0.75, 0, 0.12)
            rot_key(a, "ForeArm_L", f, 0.55, 0, 0)
            rot_key(a, "Arm_R", f, s * 0.70, 0, -0.14)
            rot_key(a, "ForeArm_R", f, 0.42, 0, 0)
    add_nla_action(arm, "Run", 24, anim_run)

    # JUMP (20 frames, dynamic aerial tuck)
    def anim_jump(a, fe):
        for f, k in [(1, 0.0), (8, 1.0), (20, 0.8)]:
            rot_key(a, "Spine", f, -0.18 * k, 0, 0)
            rot_key(a, "Leg_L", f, 0.55 * k, 0, 0)
            rot_key(a, "Shin_L", f, -0.85 * k, 0, 0)
            rot_key(a, "Leg_R", f, -0.35 * k, 0, 0)
            rot_key(a, "Shin_R", f, -0.55 * k, 0, 0)
            rot_key(a, "Arm_L", f, -0.65 * k, 0, 0.4 * k)
            rot_key(a, "Arm_R", f, -0.65 * k, 0, -0.4 * k)
            rot_key(a, "Scarf", f, 0.78 * k, 0, 0)
    add_nla_action(arm, "Jump", 20, anim_jump)

    # ATTACK1 (18 frames, crisp horizontal anime katana slash!)
    def anim_atk1(a, fe):
        poses = [
            (1, 0.0, 0.0, 0.0, 0.0, 0.0),
            (5, 0.18, -0.55, -0.95, 0.45, -1.25),   # wind-up right back
            (10, -0.32, 0.65, 1.05, -0.55, 0.65),   # snap sweep across
            (14, -0.22, 0.50, 0.85, -0.35, 0.45),   # follow-through
            (18, 0.0, 0.0, 0.0, 0.0, 0.0),
        ]
        for f, sx, sy, arx, ary, arz in poses:
            rot_key(a, "Spine", f, sx, sy, 0)
            rot_key(a, "Chest", f, sx * 0.5, sy * 0.8, 0)
            rot_key(a, "Arm_R", f, arx, ary, arz)
            rot_key(a, "ForeArm_R", f, -0.25 if f == 10 else 0.25, 0, 0)
            rot_key(a, "Arm_L", f, 0.35, 0, 0.45)
            rot_key(a, "Leg_L", f, -0.35 if f == 10 else 0.0, 0, 0)
            rot_key(a, "Leg_R", f, 0.35 if f == 10 else 0.0, 0, 0)
            rot_key(a, "Scarf", f, 0.45, -sy * 0.8, 0)
    add_nla_action(arm, "Attack1", 18, anim_atk1)

    # ATTACK2 (18 frames, rising crescent slash)
    def anim_atk2(a, fe):
        poses = [
            (1, 0.0, 0.0, 0.0, 0.0),
            (5, -0.28, 0.48, 0.75, -0.4),
            (10, 0.24, -0.62, -1.65, -0.35),
            (18, 0.0, 0.0, 0.0, 0.0),
        ]
        for f, sx, sy, arx, arz in poses:
            rot_key(a, "Spine", f, sx, sy, 0)
            rot_key(a, "Arm_R", f, arx, 0, arz)
            rot_key(a, "Scarf", f, 0.62 if f == 10 else 0.2, 0, 0)
    add_nla_action(arm, "Attack2", 18, anim_atk2)

    # CAST (24 frames, Water Blade / Great Sage raise)
    def anim_cast(a, fe):
        for f, k in [(1, 0.0), (8, 1.0), (16, 1.0), (24, 0.0)]:
            rot_key(a, "Spine", f, 0.14 * k, 0, 0)
            rot_key(a, "Head", f, -0.16 * k, 0, 0)
            rot_key(a, "Arm_L", f, -1.35 * k, 0.3 * k, 0.25 * k)
            rot_key(a, "Arm_R", f, -1.35 * k, -0.3 * k, -0.25 * k)
            rot_key(a, "Scarf", f, 0.75 * k, 0, 0.2 * k)
            rot_key(a, "HairBack", f, 0.45 * k, 0, 0)
    add_nla_action(arm, "Cast", 24, anim_cast)


def build_rimuru_human():
    clear_scene()
    arm = build_humanoid_rig("RimuruArmature", 1.0)
    skin_face = make_mat("RimuruFace", (0.98, 0.88, 0.81), roughness=0.52, image_file="face_rimuru.png")
    hair_m = make_mat("IceSilverHair", (0.52, 0.84, 0.99), roughness=0.34, emission=(0.18, 0.42, 0.65), emission_strength=0.14)
    coat_m = make_mat("TempestNavy", (0.04, 0.08, 0.20), roughness=0.58)
    coat_trim = make_mat("VioletLining", (0.38, 0.22, 0.80), roughness=0.48)
    fur_m = make_mat("CreamFur", (0.82, 0.74, 0.62), roughness=0.88)
    boot_m = make_mat("DarkLeather", (0.10, 0.09, 0.14), roughness=0.44)
    gold_m = make_mat("GoldTrim", (0.98, 0.80, 0.32), metallic=0.85, roughness=0.25)
    mask_m = make_mat("ShizuMask", (0.96, 0.96, 0.99), roughness=0.30)
    blade_m = make_mat("KatanaSteel", (0.86, 0.95, 1.0), metallic=0.95, roughness=0.12, emission=(0.35, 0.78, 1.0), emission_strength=0.22)
    grip_m = make_mat("KatanaGrip", (0.16, 0.10, 0.28), roughness=0.6)

    # Legs & cuffed boots.
    for sgn, side in ((-1, "L"), (1, "R")):
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.072, depth=0.42, location=(sgn * 0.11, 0, 0.65))
        o = bpy.context.active_object; assign_mat(o, coat_m); attach_to_bone(o, arm, f"Leg_{side}")
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.068, depth=0.42, location=(sgn * 0.11, 0, 0.25))
        o = bpy.context.active_object; assign_mat(o, boot_m); attach_to_bone(o, arm, f"Shin_{side}")
        bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=8, radius=0.075, location=(sgn * 0.11, -0.055, 0.055))
        ft = bpy.context.active_object; ft.scale = (0.9, 1.45, 0.65); assign_mat(ft, boot_m); attach_to_bone(ft, arm, f"Shin_{side}")
        # Boot gold trim cuff.
        bpy.ops.mesh.primitive_torus_add(major_radius=0.072, minor_radius=0.015, location=(sgn * 0.11, 0, 0.44))
        c = bpy.context.active_object; assign_mat(c, gold_m); attach_to_bone(c, arm, f"Shin_{side}")

    # Flared Tempest long coat skirt panels.
    bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=0.38, radius2=0.17, depth=0.62, location=(0, 0.01, 0.72))
    skirt = bpy.context.active_object; skirt.scale = (1.06, 0.88, 1.0); assign_mat(skirt, coat_m); attach_to_bone(skirt, arm, "Hips")
    # Violet hem trim ring.
    bpy.ops.mesh.primitive_torus_add(major_radius=0.37, minor_radius=0.022, location=(0, 0.01, 0.43))
    hem = bpy.context.active_object; hem.scale = (1.05, 0.88, 1.0); assign_mat(hem, gold_m); attach_to_bone(hem, arm, "Hips")
    # Waist sash & gold medallion clasp.
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.185, depth=0.09, location=(0, 0, 0.99))
    belt = bpy.context.active_object; assign_mat(belt, coat_trim); attach_to_bone(belt, arm, "Hips")
    bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=8, radius=0.055, location=(0, -0.18, 0.99))
    cl = bpy.context.active_object; cl.scale = (1.1, 0.4, 1.1); assign_mat(cl, gold_m); attach_to_bone(cl, arm, "Hips")

    # Sculpted anime torso & chest mantle.
    bpy.ops.mesh.primitive_cylinder_add(vertices=14, radius=0.175, depth=0.26, location=(0, 0, 1.13))
    sp = bpy.context.active_object; sp.scale = (1.02, 0.82, 1.0); assign_mat(sp, coat_m); attach_to_bone(sp, arm, "Spine")
    bpy.ops.mesh.primitive_cone_add(vertices=14, radius1=0.19, radius2=0.22, depth=0.26, location=(0, 0, 1.33))
    ch = bpy.context.active_object; ch.scale = (1.12, 0.82, 1.0); assign_mat(ch, coat_m); attach_to_bone(ch, arm, "Chest")
    # Gold chevron chest buttons.
    for bz in (1.14, 1.24, 1.34):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.024, location=(0, -0.175, bz))
        b = bpy.context.active_object; assign_mat(b, gold_m); attach_to_bone(b, arm, "Chest")
    # Plush fur mantle collar around shoulders.
    for i in range(10):
        ang = i * math.tau / 10.0
        bpy.ops.mesh.primitive_uv_sphere_add(
            segments=10, ring_count=8, radius=0.092,
            location=(math.cos(ang) * 0.21, math.sin(ang) * 0.14 + 0.02, 1.43)
        )
        p = bpy.context.active_object; p.scale = (1.25, 1.05, 0.82); assign_mat(p, fur_m); attach_to_bone(p, arm, "Chest")

    # Flowing layered violet scarf down the back.
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.06, 0.22, 1.16), rotation=(0.28, 0, -0.14))
    sc1 = bpy.context.active_object; sc1.scale = (0.14, 0.032, 0.56); assign_mat(sc1, coat_trim); attach_to_bone(sc1, arm, "Scarf")
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(-0.08, 0.24, 1.20), rotation=(0.35, 0, 0.22))
    sc2 = bpy.context.active_object; sc2.scale = (0.11, 0.028, 0.44); assign_mat(sc2, coat_trim); attach_to_bone(sc2, arm, "Scarf")

    # Notice Blender cylinder/cone arm geometry sits cleanly closer to torso sides.
    for sgn, side in ((-1, "L"), (1, "R")):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=8, radius=0.072, location=(sgn * 0.21, 0, 1.36))
        sh = bpy.context.active_object; assign_mat(sh, coat_m); attach_to_bone(sh, arm, f"Arm_{side}")
        bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.064, depth=0.34, location=(sgn * 0.26, 0, 1.22), rotation=(0, sgn * 0.22, 0))
        ua = bpy.context.active_object; assign_mat(ua, coat_m); attach_to_bone(ua, arm, f"Arm_{side}")
        bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=8, radius=0.062, location=(sgn * 0.30, -0.01, 1.06))
        el = bpy.context.active_object; assign_mat(el, coat_m); attach_to_bone(el, arm, f"Arm_{side}")
        bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=0.076, radius2=0.054, depth=0.30, location=(sgn * 0.34, -0.02, 0.92), rotation=(0.10, sgn * 0.16, 0))
        fa = bpy.context.active_object; assign_mat(fa, coat_m); attach_to_bone(fa, arm, f"ForeArm_{side}")
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.052, location=(sgn * 0.37, -0.04, 0.77))
        hd = bpy.context.active_object; assign_mat(hd, boot_m); attach_to_bone(hd, arm, f"ForeArm_{side}")

    # Iconic Curved Anime Katana in right hand!
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.022, depth=0.26, location=(0.37, -0.10, 0.78), rotation=(1.42, 0, -0.08))
    hilt = bpy.context.active_object; hilt.name = "KatanaHilt"; assign_mat(hilt, grip_m); attach_to_bone(hilt, arm, "ForeArm_R")
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.062, depth=0.02, location=(0.38, -0.22, 0.80), rotation=(1.42, 0, -0.08))
    tsuba = bpy.context.active_object; assign_mat(tsuba, gold_m); attach_to_bone(tsuba, arm, "ForeArm_R")
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.41, -0.78, 0.91), rotation=(1.40, 0, -0.08))
    blade = bpy.context.active_object; blade.name = "Sword"; blade.scale = (0.016, 0.052, 1.15); assign_mat(blade, blade_m); attach_to_bone(blade, arm, "ForeArm_R")

    # Neck & Anime Head with crisp 512x512 painted eyes/brows/blush!
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.068, depth=0.14, location=(0, 0, 1.49))
    nk = bpy.context.active_object; assign_mat(nk, skin_face); attach_to_bone(nk, arm, "Neck")
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=18, radius=0.215, location=(0, 0, 1.69))
    head = bpy.context.active_object
    head.name = "Head"
    # Slightly oval anime face shape + subtle chin taper.
    for v in head.data.vertices:
        v.co.x *= 0.96
        v.co.y *= 0.94
        if v.co.z < -0.04:
            t = min(1.0, (-v.co.z - 0.04) / 0.18)
            v.co.x *= (1.0 - t * 0.24)
            v.co.y *= (1.0 - t * 0.12)
    apply_face_planar_uv(head, 0.215)
    assign_mat(head, skin_face)
    attach_to_bone(head, arm, "Head")

    # Crown hair cap sitting cleanly ABOVE brow & behind ears (face 100% open!).
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=14, radius=0.238, location=(0, 0.045, 1.77))
    hcap = bpy.context.active_object
    hcap.scale = (1.04, 1.04, 0.92)
    for v in hcap.data.vertices:
        if v.co.y < -0.10 and v.co.z < -0.02:
            v.co.z = max(v.co.z, -0.02)
            v.co.y *= 0.65
    assign_mat(hcap, hair_m); attach_to_bone(hcap, arm, "Head")

    # Swept anime forehead bangs tucked seamlessly under hair cap.
    for idx, (bx, ang_z, l) in enumerate([(-0.13, 0.22, 0.15), (-0.045, 0.07, 0.13), (0.045, -0.07, 0.13), (0.13, -0.22, 0.15)]):
        add_anime_hair_lock(f"Bang_{idx}", (bx, -0.17, 1.82), (0.24, ang_z, 0.0), 0.048, 0.006, l, hair_m, arm, "Head", curve_y=-0.02)

    # Delicate side-locks tucked cleanly inside temples, framing cheeks!
    for sgn in (-1, 1):
        add_anime_hair_lock(f"SideLock_{sgn}", (sgn * 0.195, -0.03, 1.56), (0.04, sgn * 0.06, 0), 0.046, 0.008, 0.42, hair_m, arm, "Head", curve_y=-0.02)

    # Iconic long waist-flowing silver-cyan anime back hair fan (attached to HairBack bone so it SWAYS!).
    for i in range(7):
        t = (i - 3.0) / 3.0
        add_anime_hair_lock(f"BackHair_{i}", (t * 0.20, 0.19 + abs(t) * -0.03, 1.38),
                            (-0.14, t * 0.18, 0), 0.088 - abs(t) * 0.012, 0.010, 0.74 - abs(t) * 0.14,
                            hair_m, arm, "HairBack", curve_y=0.14)

    # Shizu's iconic white mask tilted stylishly on the upper-right temple (NEVER covering the face!).
    bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=10, radius=0.125, location=(0.15, -0.12, 1.90), rotation=(0.35, 0.55, -0.35))
    msk = bpy.context.active_object; msk.scale = (0.95, 0.30, 1.05); assign_mat(msk, mask_m); attach_to_bone(msk, arm, "Head")
    bpy.ops.mesh.primitive_torus_add(major_radius=0.048, minor_radius=0.008, location=(0.17, -0.155, 1.91), rotation=(1.2, 0.5, -0.2))
    ring = bpy.context.active_object; assign_mat(ring, coat_trim); attach_to_bone(ring, arm, "Head")

    add_standard_humanoid_anims(arm, is_hero=True)
    export_glb("rimuru_human_3d.glb", with_anims=True)


def build_rimuru_slime():
    clear_scene()
    arm = make_armature("SlimeArm", [("Root", (0, 0, 0), (0, 0, 0.3), None), ("Body", (0, 0, 0.02), (0, 0, 0.75), "Root")])
    slime_m = make_mat("SlimeAqua", (0.14, 0.68, 0.98), roughness=0.08, emission=(0.12, 0.56, 0.95), emission_strength=0.25)
    eye_m = make_mat("SlimeEye", (0.04, 0.08, 0.22), roughness=0.25)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=28, ring_count=20, radius=0.52, location=(0, 0, 0.38))
    b = bpy.context.active_object
    b.scale = (1.14, 1.08, 0.78)
    for v in b.data.vertices:
        if v.co.z < -0.25:
            v.co.z = -0.25 - (v.co.z + 0.25) * 0.2
    assign_mat(b, slime_m); attach_to_bone(b, arm, "Body")
    for sgn in (-1, 1):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=8, radius=0.056, location=(sgn * 0.16, -0.52, 0.44))
        e = bpy.context.active_object; e.scale = (0.95, 0.35, 1.45); assign_mat(e, eye_m); attach_to_bone(e, arm, "Body")

    def idle(a, fe):
        for f, k in [(1, 0.0), (16, 1.0), (31, 0.0), (46, -0.6), (60, 0.0)]:
            loc_key(a, "Body", f, 0, 0, k * 0.06)
            pb = a.pose.bones["Body"]
            pb.scale = (1.0 - k * 0.06, 1.0 - k * 0.06, 1.0 + k * 0.08)
            pb.keyframe_insert(data_path="scale", frame=f)
    add_nla_action(arm, "Idle", 60, idle)
    export_glb("rimuru_slime_3d.glb", with_anims=True)


def build_ranga():
    clear_scene()
    arm = make_armature("RangaArm", [
        ("Root", (0, 0, 0), (0, 0, 0.2), None),
        ("Body", (0, 0.0, 0.86), (0, -0.35, 0.94), "Root"),
        ("Neck", (0, -0.52, 0.96), (0, -0.78, 1.24), "Body"),
        ("Head", (0, -0.78, 1.24), (0, -1.18, 1.22), "Neck"),
        ("Tail", (0, 0.62, 0.92), (0, 1.28, 1.25), "Body"),
        ("FL", (-0.24, -0.45, 0.72), (-0.24, -0.45, 0.04), "Body"),
        ("FR", (0.24, -0.45, 0.72), (0.24, -0.45, 0.04), "Body"),
        ("BL", (-0.24, 0.48, 0.72), (-0.24, 0.48, 0.04), "Body"),
        ("BR", (0.24, 0.48, 0.72), (0.24, 0.48, 0.04), "Body"),
    ])
    fur = make_mat("MidnightFur", (0.14, 0.18, 0.34), roughness=0.72)
    mane = make_mat("SilverMane", (0.68, 0.78, 0.95), roughness=0.68)
    star = make_mat("StarCyan", (0.36, 0.94, 1.0), emission=(0.36, 0.94, 1.0), emission_strength=2.2)
    eye = make_mat("WolfGoldEye", (1.0, 0.76, 0.20), emission=(1.0, 0.76, 0.20), emission_strength=1.8)

    # Athletic sculpted torso.
    bpy.ops.mesh.primitive_uv_sphere_add(segments=18, ring_count=14, radius=0.42, location=(0, 0.06, 0.88))
    b = bpy.context.active_object; b.scale = (0.76, 1.62, 0.82); assign_mat(b, fur); attach_to_bone(b, arm, "Body")
    # Lush layered spiky mane ruff!
    for i in range(10):
        ang = i * math.tau / 10.0
        bpy.ops.mesh.primitive_cone_add(
            vertices=6, radius1=0.22, radius2=0.02, depth=0.62,
            location=(math.cos(ang) * 0.28, -0.42 + math.sin(ang) * 0.16, 1.02 + math.sin(ang) * 0.18),
            rotation=(-0.95, 0, ang)
        )
        m = bpy.context.active_object; assign_mat(m, mane); attach_to_bone(m, arm, "Neck")
    # Cyan star emblem mark on forehead/shoulder.
    bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.095, radius2=0.0, depth=0.64, location=(0, -0.94, 1.56), rotation=(0.32, 0, 0))
    h = bpy.context.active_object; assign_mat(h, star); attach_to_bone(h, arm, "Head")
    # Head + fierce tapered snout + jaw.
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=12, radius=0.31, location=(0, -0.84, 1.24))
    hd = bpy.context.active_object; hd.scale = (0.94, 1.08, 0.92); assign_mat(hd, fur); attach_to_bone(hd, arm, "Head")
    bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.18, radius2=0.05, depth=0.52, location=(0, -1.20, 1.18), rotation=(1.60, 0, 0))
    sn = bpy.context.active_object; assign_mat(sn, mane); attach_to_bone(sn, arm, "Head")
    for sgn in (-1, 1):
        bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.11, radius2=0.0, depth=0.40, location=(sgn * 0.20, -0.76, 1.55), rotation=(-0.18, -sgn * 0.22, 0))
        er = bpy.context.active_object; assign_mat(er, fur); attach_to_bone(er, arm, "Head")
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.05, location=(sgn * 0.145, -1.08, 1.30))
        ey = bpy.context.active_object; ey.scale = (1.1, 0.5, 0.72); assign_mat(ey, eye); attach_to_bone(ey, arm, "Head")
    # Articulated tapered muscular legs with paws!
    for bn, lx, ly in [("FL", -0.24, -0.45), ("FR", 0.24, -0.45), ("BL", -0.24, 0.48), ("BR", 0.24, 0.48)]:
        bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=0.075, radius2=0.115, depth=0.70, location=(lx, ly, 0.40))
        lg = bpy.context.active_object; assign_mat(lg, fur); attach_to_bone(lg, arm, bn)
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.095, location=(lx, ly - 0.05, 0.07))
        pw = bpy.context.active_object; pw.scale = (0.95, 1.35, 0.65); assign_mat(pw, mane); attach_to_bone(pw, arm, bn)
    # Sweeping billowing tail plume.
    bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=0.22, radius2=0.03, depth=1.08, location=(0, 1.00, 1.15), rotation=(-0.98, 0, 0))
    tl = bpy.context.active_object; assign_mat(tl, mane); attach_to_bone(tl, arm, "Tail")

    def r_idle(a, fe):
        for f, s in [(1, 0.0), (16, 1.0), (31, 0.0), (46, -1.0), (60, 0.0)]:
            loc_key(a, "Body", f, 0, 0, s * 0.03)
            rot_key(a, "Tail", f, s * 0.08, 0, s * 0.28)
            rot_key(a, "Head", f, -s * 0.04, 0, 0)
    add_nla_action(arm, "Idle", 60, r_idle)

    def r_run(a, fe):
        for f, ph in [(1, 0.0), (7, 0.25), (13, 0.5), (19, 0.75), (24, 1.0)]:
            s = math.sin(ph * math.pi * 2.0)
            loc_key(a, "Body", f, 0, 0, abs(s) * 0.14)
            rot_key(a, "Body", f, s * 0.10, 0, 0)
            rot_key(a, "FL", f, s * 0.68, 0, 0)
            rot_key(a, "FR", f, s * 0.62, 0, 0)
            rot_key(a, "BL", f, -s * 0.72, 0, 0)
            rot_key(a, "BR", f, -s * 0.66, 0, 0)
            rot_key(a, "Tail", f, 0.2 + s * 0.16, 0, s * 0.18)
    add_nla_action(arm, "Run", 24, r_run)
    export_glb("direwolf_3d.glb", with_anims=True)


def build_shuna():
    clear_scene()
    arm = build_humanoid_rig("ShunaArm", 0.96)
    face = make_mat("ShunaFace", (0.99, 0.89, 0.85), roughness=0.52, image_file="face_shuna.png")
    red_r = make_mat("MikoCrimson", (0.68, 0.09, 0.18), roughness=0.58)
    white_r = make_mat("MikoWhite", (0.88, 0.86, 0.90), roughness=0.60)
    hair = make_mat("PinkHair", (0.86, 0.42, 0.64), roughness=0.40)
    horn_m = make_mat("IvoryHorn", (0.98, 0.92, 0.80), roughness=0.32)
    gold = make_mat("GoldBow", (0.96, 0.78, 0.28), metallic=0.75, roughness=0.3)

    # Pleated crimson hakama skirt.
    bpy.ops.mesh.primitive_cone_add(vertices=18, radius1=0.42, radius2=0.18, depth=0.92, location=(0, 0, 0.50))
    sk = bpy.context.active_object; assign_mat(sk, red_r); attach_to_bone(sk, arm, "Hips")
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.18, depth=0.12, location=(0, 0, 0.96))
    obi = bpy.context.active_object; assign_mat(obi, gold); attach_to_bone(obi, arm, "Hips")
    # Crisp white miko kimono torso + flared wide sleeves.
    bpy.ops.mesh.primitive_cone_add(vertices=14, radius1=0.18, radius2=0.21, depth=0.46, location=(0, 0, 1.21))
    tr = bpy.context.active_object; assign_mat(tr, white_r); attach_to_bone(tr, arm, "Chest")
    for sgn, side in ((-1, "L"), (1, "R")):
        bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=0.13, radius2=0.08, depth=0.44, location=(sgn * 0.34, 0, 1.15), rotation=(0, sgn * 0.58, 0))
        sl = bpy.context.active_object; assign_mat(sl, white_r); attach_to_bone(sl, arm, f"Arm_{side}")
    # Anime head + painted violet-pink eyes + bangs & wide side-locks!
    bpy.ops.mesh.primitive_uv_sphere_add(segments=22, ring_count=16, radius=0.205, location=(0, 0, 1.62))
    hd = bpy.context.active_object; apply_face_planar_uv(hd, 0.205); assign_mat(hd, face); attach_to_bone(hd, arm, "Head")
    bpy.ops.mesh.primitive_uv_sphere_add(segments=18, ring_count=12, radius=0.232, location=(0, 0.045, 1.70))
    hc = bpy.context.active_object; hc.scale = (1.06, 1.05, 0.94); assign_mat(hc, hair); attach_to_bone(hc, arm, "Head")
    for idx, (bx, ang_z, l) in enumerate([(-0.12, 0.22, 0.15), (-0.04, 0.06, 0.12), (0.04, -0.06, 0.12), (0.12, -0.22, 0.15)]):
        add_anime_hair_lock(f"SBang_{idx}", (bx, -0.18, 1.78), (0.26, ang_z, 0.0), 0.052, 0.008, l, hair, arm, "Head", -0.02)
    for i in range(5):
        t = (i - 2.0) / 2.0
        add_anime_hair_lock(f"SH_{i}", (t * 0.18, 0.18, 1.38), (-0.12, t * 0.18, 0), 0.088, 0.015, 0.62, hair, arm, "HairBack", 0.08)
    for sgn in (-1, 1):
        bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.042, radius2=0.008, depth=0.24, location=(sgn * 0.12, -0.08, 1.94), rotation=(0.35, sgn * 0.22, 0))
        hr = bpy.context.active_object; assign_mat(hr, horn_m); attach_to_bone(hr, arm, "Head")
        add_anime_hair_lock(f"SS_{sgn}", (sgn * 0.22, -0.05, 1.50), (0.06, sgn * 0.10, 0), 0.062, 0.012, 0.42, hair, arm, "Head", -0.02)

    add_standard_humanoid_anims(arm, is_hero=False)
    export_glb("shuna_3d.glb", with_anims=True)


def build_benimaru():
    clear_scene()
    arm = build_humanoid_rig("BenimaruArm", 1.08)
    face = make_mat("BeniFace", (0.95, 0.81, 0.72), roughness=0.52, image_file="face_benimaru.png")
    hair = make_mat("CrimsonHair", (0.76, 0.10, 0.12), roughness=0.40)
    haori = make_mat("SamuraiDark", (0.09, 0.05, 0.09), roughness=0.56)
    trim = make_mat("CrimsonTrim", (0.62, 0.09, 0.14), roughness=0.48)
    horn = make_mat("ObsidianHorn", (0.09, 0.07, 0.10), roughness=0.32)
    gold = make_mat("GoldArmor", (0.98, 0.76, 0.28), metallic=0.85, roughness=0.24)
    blade = make_mat("FlameOdachi", (0.98, 0.45, 0.18), metallic=0.6, roughness=0.2, emission=(1.0, 0.38, 0.08), emission_strength=0.9)

    for sgn, side in ((-1, "L"), (1, "R")):
        bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.08, depth=0.90, location=(sgn * 0.13, 0, 0.45))
        lg = bpy.context.active_object; assign_mat(lg, haori); attach_to_bone(lg, arm, f"Leg_{side}")
        bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=8, radius=0.14, location=(sgn * 0.34, 0, 1.50))
        pa = bpy.context.active_object; pa.scale = (1.1, 0.9, 0.65); assign_mat(pa, gold); attach_to_bone(pa, arm, "Chest")
        bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.075, depth=0.58, location=(sgn * 0.34, 0, 1.18), rotation=(0, sgn * 0.18, 0))
        ar = bpy.context.active_object; assign_mat(ar, haori); attach_to_bone(ar, arm, f"Arm_{side}")
    bpy.ops.mesh.primitive_cone_add(vertices=14, radius1=0.38, radius2=0.22, depth=0.66, location=(0, 0, 0.80))
    sk = bpy.context.active_object; assign_mat(sk, trim); attach_to_bone(sk, arm, "Hips")
    bpy.ops.mesh.primitive_cone_add(vertices=14, radius1=0.22, radius2=0.28, depth=0.54, location=(0, 0, 1.32))
    tr = bpy.context.active_object; assign_mat(tr, haori); attach_to_bone(tr, arm, "Chest")
    # Great Flame Odachi strapped diagonally on back!
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.28, 1.35), rotation=(0.0, 0.62, 0.0))
    sw = bpy.context.active_object; sw.scale = (0.045, 0.09, 1.65); assign_mat(sw, blade); attach_to_bone(sw, arm, "Chest")
    # Head + fierce spiky crimson hair + twin black oni horns!
    bpy.ops.mesh.primitive_uv_sphere_add(segments=22, ring_count=16, radius=0.22, location=(0, 0, 1.82))
    hd = bpy.context.active_object; apply_face_planar_uv(hd, 0.22); assign_mat(hd, face); attach_to_bone(hd, arm, "Head")
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=0.245, location=(0, 0.04, 1.90))
    hc = bpy.context.active_object; hc.scale = (1.06, 1.05, 0.90); assign_mat(hc, hair); attach_to_bone(hc, arm, "Head")
    for i in range(7):
        ang = (i - 3) * 0.34
        add_anime_hair_lock(f"BH_{i}", (math.sin(ang) * 0.18, 0.12, 2.02), (0.55, ang * 0.55, 0), 0.01, 0.088, 0.40, hair, arm, "Head", 0.06)
    for sgn in (-1, 1):
        bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.055, radius2=0.008, depth=0.38, location=(sgn * 0.16, -0.06, 2.15), rotation=(0.25, sgn * 0.42, 0))
        hr = bpy.context.active_object; assign_mat(hr, horn); attach_to_bone(hr, arm, "Head")

    add_standard_humanoid_anims(arm, is_hero=False)
    export_glb("benimaru_3d.glb", with_anims=True)


def build_gobta():
    clear_scene()
    arm = build_humanoid_rig("GobtaArm", 0.72)
    face = make_mat("GobtaFace", (0.46, 0.72, 0.42), roughness=0.62, image_file="face_gobta.png")
    skin = make_mat("GobtaSkin", (0.46, 0.72, 0.42), roughness=0.62)
    hair = make_mat("GobtaHair", (0.14, 0.14, 0.20), roughness=0.65)
    tunic = make_mat("LinenTunic", (0.82, 0.74, 0.58), roughness=0.80)
    wood = make_mat("SpearWood", (0.46, 0.28, 0.16), roughness=0.72)

    for sgn, side in ((-1, "L"), (1, "R")):
        bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.065, depth=0.58, location=(sgn * 0.09, 0, 0.30))
        lg = bpy.context.active_object; assign_mat(lg, skin); attach_to_bone(lg, arm, f"Leg_{side}")
        bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.055, depth=0.40, location=(sgn * 0.26, 0, 0.82), rotation=(0, sgn * 0.32, 0))
        ar = bpy.context.active_object; assign_mat(ar, skin); attach_to_bone(ar, arm, f"Arm_{side}")
    bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=0.28, radius2=0.17, depth=0.62, location=(0, 0, 0.72))
    tn = bpy.context.active_object; assign_mat(tn, tunic); attach_to_bone(tn, arm, "Hips")
    # Wooden practice spear standing cleanly upright at Gobta's right side.
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.02, depth=1.65, location=(0.34, 0.0, 0.85))
    sp = bpy.context.active_object; assign_mat(sp, wood); attach_to_bone(sp, arm, "Hips")
    # Head + pointed goblin ears + messy topknot.
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=14, radius=0.20, location=(0, 0, 1.24))
    hd = bpy.context.active_object; apply_face_planar_uv(hd, 0.20); assign_mat(hd, face); attach_to_bone(hd, arm, "Head")
    bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=10, radius=0.215, location=(0, 0.05, 1.32))
    hc = bpy.context.active_object; hc.scale = (1.02, 1.0, 0.86); assign_mat(hc, hair); attach_to_bone(hc, arm, "Head")
    add_anime_hair_lock("GobtaTail", (0, 0.24, 1.36), (-1.1, 0, 0), 0.06, 0.015, 0.34, hair, arm, "Head", 0.06)
    for sgn in (-1, 1):
        bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.055, radius2=0.008, depth=0.24, location=(sgn * 0.26, 0.0, 1.25), rotation=(0, -sgn * 1.4, 0))
        er = bpy.context.active_object; assign_mat(er, skin); attach_to_bone(er, arm, "Head")

    add_standard_humanoid_anims(arm, is_hero=False)
    export_glb("gobta_3d.glb", with_anims=True)


def build_ifrit():
    clear_scene()
    arm = make_armature("IfritArm", [
        ("Root", (0, 0, 0), (0, 0, 0.2), None),
        ("Core", (0, 0, 1.45), (0, 0, 2.25), "Root"),
        ("Head", (0, 0, 2.48), (0, 0, 3.05), "Core"),
        ("Hand_L", (-1.38, -0.25, 1.85), (-1.52, -0.52, 1.85), "Core"),
        ("Hand_R", (1.38, -0.25, 1.85), (1.52, -0.52, 1.85), "Core"),
        ("Halo", (0, 0.55, 2.35), (0, 0.65, 2.85), "Core"),
    ])
    armor = make_mat("ObsidianArmor", (0.16, 0.05, 0.08), metallic=0.55, roughness=0.38)
    magma = make_mat("MoltenMagma", (1.0, 0.36, 0.05), emission=(1.0, 0.40, 0.06), emission_strength=3.6)
    gold = make_mat("InfernoGold", (1.0, 0.78, 0.18), emission=(1.0, 0.74, 0.18), emission_strength=2.6)
    horn_m = make_mat("CharredHorn", (0.08, 0.04, 0.06), metallic=0.35, roughness=0.30)

    # Tapered blazing spirit mantle.
    bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=0.22, radius2=0.82, depth=1.95, location=(0, 0, 1.42))
    t = bpy.context.active_object; t.scale = (1.18, 0.78, 1.0); assign_mat(t, armor); attach_to_bone(t, arm, "Core")
    # Glowing molten ribs / furnace core!
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.44, location=(0, -0.34, 1.78))
    c = bpy.context.active_object; assign_mat(c, magma); attach_to_bone(c, arm, "Core")
    for sgn in (-1, 1):
        # Armored spiked shoulder pauldrons.
        bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.46, radius2=0.14, depth=0.68, location=(sgn * 0.88, 0, 2.30), rotation=(0, -sgn * 0.75, 0))
        sp = bpy.context.active_object; assign_mat(sp, armor); attach_to_bone(sp, arm, "Core")
        bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.12, radius2=0.0, depth=0.58, location=(sgn * 1.12, 0.0, 2.66), rotation=(0, -sgn * 0.45, 0))
        pk = bpy.context.active_object; assign_mat(pk, gold); attach_to_bone(pk, arm, "Core")
        # Floating blazing clawed gauntlets!
        hb = f"Hand_{'L' if sgn < 0 else 'R'}"
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.38, location=(sgn * 1.38, -0.25, 1.85))
        gt = bpy.context.active_object; assign_mat(gt, magma); attach_to_bone(gt, arm, hb)
        for ci in (-1, 0, 1):
            bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.09, radius2=0.0, depth=0.48, location=(sgn * 1.38 + ci * 0.14, -0.58, 1.78), rotation=(1.65, 0, 0))
            cl = bpy.context.active_object; assign_mat(cl, armor); attach_to_bone(cl, arm, hb)
    # Sculpted masked head + blazing eyes + crown + sweeping curved horns.
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=12, radius=0.42, location=(0, 0, 2.75))
    hd = bpy.context.active_object; hd.scale = (0.95, 1.0, 1.18); assign_mat(hd, armor); attach_to_bone(hd, arm, "Head")
    for sgn in (-1, 1):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.078, location=(sgn * 0.15, -0.37, 2.76))
        ey = bpy.context.active_object; ey.scale = (1.5, 0.45, 0.55); assign_mat(ey, gold); attach_to_bone(ey, arm, "Head")
        bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.17, radius2=0.02, depth=1.55, location=(sgn * 0.58, 0.14, 3.35), rotation=(0.18, -sgn * 0.52, 0))
        hr = bpy.context.active_object; assign_mat(hr, horn_m); attach_to_bone(hr, arm, "Head")
    for i in range(5):
        ang = (i - 2) * 0.36
        bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.13, radius2=0.0, depth=0.72, location=(math.sin(ang) * 0.30, 0.02, 3.32), rotation=(0, -ang * 0.45, 0))
        cr = bpy.context.active_object; assign_mat(cr, gold); attach_to_bone(cr, arm, "Head")
    # Orbiting obsidian-ember halo shards behind Ifrit!
    for i in range(8):
        ang = i * math.tau / 8.0
        bpy.ops.mesh.primitive_cone_add(vertices=5, radius1=0.14, radius2=0.0, depth=0.62,
                                        location=(math.cos(ang) * 1.48, 0.62, 2.38 + math.sin(ang) * 1.18),
                                        rotation=(0, -ang + math.pi * 0.5, 0))
        sh = bpy.context.active_object; assign_mat(sh, gold if i % 2 == 0 else magma); attach_to_bone(sh, arm, "Halo")

    def i_idle(a, fe):
        for f, s in [(1, 0.0), (16, 1.0), (31, 0.0), (46, -1.0), (60, 0.0)]:
            loc_key(a, "Core", f, 0, 0, s * 0.18)
            loc_key(a, "Hand_L", f, 0, 0, -s * 0.14)
            loc_key(a, "Hand_R", f, 0, 0, s * 0.14)
            rot_key(a, "Halo", f, 0, f / 60.0 * math.tau, 0)
    add_nla_action(arm, "Idle", 60, i_idle)

    def i_cast(a, fe):
        for f, k in [(1, 0.0), (12, 1.0), (24, 1.0), (36, 0.0)]:
            loc_key(a, "Hand_L", f, -0.35 * k, -0.25 * k, 0.72 * k)
            loc_key(a, "Hand_R", f, 0.35 * k, -0.25 * k, 0.72 * k)
            rot_key(a, "Head", f, -0.22 * k, 0, 0)
    add_nla_action(arm, "Cast", 36, i_cast)
    export_glb("ifrit_3d.glb", with_anims=True)


def main():
    build_rimuru_human()
    build_rimuru_slime()
    build_ranga()
    build_shuna()
    build_benimaru()
    build_gobta()
    build_ifrit()
    print(f"All 7 rigged & animated anime characters exported to {OUT_DIR}")


if __name__ == "__main__":
    main()
