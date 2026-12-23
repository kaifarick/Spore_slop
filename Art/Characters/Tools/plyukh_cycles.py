"""Bake two original, in-place cycles on the linked template. No source clip or mesh is exported."""
from math import cos, sin, sqrt, radians, tau
from pathlib import Path
import sys

import bpy
from mathutils import Quaternion, Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from validate_rig import arguments, load_body, require


def rotate(axis, degrees):
    return Quaternion({"X": (1, 0, 0), "Y": (0, 1, 0), "Z": (0, 0, 1)}[axis], radians(degrees))


def arc(t, keys):
    """Cubic Hermite keys (time in cycles, value, derivative per cycle)."""
    for (a, y, v), (b, z, w) in zip(keys, keys[1:]):
        if t <= b:
            u = (t - a) / (b - a)
            return y + (z - y) * u*u*(3 - 2*u) + (b - a)*u*(1 - u)*(v*(1 - u) - w*u)
    return keys[-1][1]


def paw(t, run):
    # Armature space in centimetres. The planted paw travels at exactly belt speed.
    # Roll onto the toe, fold the hock, pass the other leg and reach for contact.
    if run:
        travel = 403 * 19 / 30
        z = arc(t, [(0, 30, -travel), (.30, 30 - .30*travel, -travel),
                    (.415, -60, 0), (.67, -13, 332), (.89, 46, 0), (1, 30, -travel)])
        y = arc(t, [(0, 10.5, 0), (.22, 10.5, 0), (.34, 20, 125),
                    (.49, 40, 0), (.77, 25, -54), (.92, 17, -76), (1, 10.5, 0)])
        pitch = arc(t, [(0, 0, 0), (.22, 0, 0), (.39, 61, 190),
                        (.53, 78, 0), (.77, 19, -210), (.92, -7, 0), (1, 0, 0)])
    else:
        travel = 170 * 31 / 30
        z = arc(t, [(0, 36, -travel), (.46, 36 - .46*travel, -travel),
                    (.56, -54, 0), (.76, -6, 355), (.94, 41, 0), (1, 36, -travel)])
        y = arc(t, [(0, 11, -22), (.05, 10.5, 0), (.395, 10.5, 0), (.51, 17, 81),
                    (.64, 25, 0), (.84, 15, -28), (.95, 14, -30), (1, 11, -22)])
        pitch = arc(t, [(0, -6, 120), (.06, 0, 0), (.395, 0, 0),
                        (.58, 52, 0), (.84, -5, -112), (.94, -13, 0), (1, -6, 120)])
    # The visible sole on the gameplay rig sits 2.9 cm higher than the
    # template contact after Humanoid retargeting. Keep the swing apex.
    contact = min(1, max(0, (21 - y) / 10.5))
    return y - 2.9 * contact**2 * (3 - 2*contact), z, pitch


def channels(rig):
    # Absolute rotations relative to the bind pose, independent of bone roll.
    # X points to the character's left, Y up, Z forward.
    bones = rig.pose.bones
    delta = {}

    def bone(name):
        return bones["mixamorig:" + name]

    def orient(name, q):
        p = bone(name)
        rest = p.bone.matrix_local.to_quaternion()
        parent = delta.get(p.parent.name, Quaternion()) if p.parent else Quaternion()
        local = rest.inverted() @ parent.inverted() @ q @ rest
        if local.dot(p.rotation_quaternion) < 0:
            local.negate()
        p.rotation_quaternion = local
        delta[p.name] = q
        p.keyframe_insert("rotation_quaternion", group=p.name)

    return bone, orient, delta


def pose(rig, t, run):
    bone, orient, delta = channels(rig)
    phase = tau*t
    # In a walk the hip rises over support. In a run the high point moves
    # into flight. The chin settles a little later than the chest.
    load = cos(2 * (phase - (0.75 if run else 0.39)))
    sweep = cos(phase - .10)
    pelvis = rotate("Y", -(8 if run else 5)*sweep) @ rotate("Z", 2*sin(phase))
    hip = Vector((0, (90 - 4.7*load) if run else (96 - 2.6*load), -2 if run else 0))
    root = bone("Hips")
    root.location = root.bone.matrix_local.to_quaternion().inverted() @ (hip - root.bone.head_local)
    root.keyframe_insert("location", group=root.name)
    orient("Hips", pelvis)
    lean = (24 if run else 9) + (3 if run else 1.6)*load
    counter = (9 if run else 4) * cos(phase - .26)
    for name, part in (("Spine", .53), ("Spine1", .91), ("Spine2", 1.12)):
        orient(name, rotate("X", lean*part) @ rotate("Y", counter*part))
    orient("Neck", rotate("X", lean*.78) @ rotate("Y", counter*.4))
    orient("Head", rotate("X", 2 + 2*cos(2*phase - 1.8)) @ rotate("Y", counter*.18))

    for name, side in (("Left", 1), ("Right", -1)):
        step = (t if side == 1 else t + .5) % 1
        y, z, pitch = paw(step, run)
        ankle = Vector((side*(11 if run else 13), y, z))
        thigh = bone(name+"UpLeg").bone
        shin = bone(name+"Leg").bone
        socket = hip + pelvis @ (thigh.head_local - root.bone.head_local)
        reach = ankle - socket
        axis = reach.normalized()
        d = min(reach.length, thigh.length + shin.length - .04)
        along = .5 * (d + (thigh.length**2 - shin.length**2)/d)
        pole = Vector((side*.14, 0, 1))
        bend = (pole - axis*axis.dot(pole)).normalized()
        knee = axis*along + bend*sqrt(max(0, thigh.length**2 - along**2))
        orient(name+"UpLeg", (thigh.tail_local - thigh.head_local).rotation_difference(knee))
        orient(name+"Leg", (shin.tail_local - shin.head_local).rotation_difference(axis*d - knee))
        orient(name+"Foot", rotate("Y", side*6) @ rotate("X", pitch))
        orient(name+"ToeBase", rotate("Y", side*6) @ rotate("X", pitch*.48))

        # Low, loose mitts on the walk. Elbows trail on the bound, paws curl
        # under the muzzle. Delay the wrist instead of aiming it at the ankle.
        upper = (33 if run else 11) + side*(31 if run else 21)*cos(phase - .12)
        lower = (-52 if run else -13) + side*(35 if run else 21)*cos(phase - .50)
        out = (23 if run else 16) + side*3*sin(phase)
        down = rotate("Z", side*(out - 90))
        orient(name+"Shoulder", delta[bone("Spine2").name])
        orient(name+"Arm", rotate("X", upper) @ down)
        orient(name+"ForeArm", rotate("X", lower) @ rotate("Z", -side*87))
        orient(name+"Hand", rotate("X", .65*lower + 7) @ rotate("Z", -side*92))


def bake(rig, target, name, frames, evaluate, loop=False):
    # Stature is an identity preview parent. The gameplay Avatar starts at the hips.
    rig.parent = None
    target.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    rig.hide_set(False)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    scene = bpy.context.scene
    scene.render.fps = 60
    scene.render.fps_base = 1
    scene.frame_start = 0
    scene.frame_end = frames + 5
    rig.animation_data_clear()
    # An armature-only FBX needs a neutral reference before the first
    # contact. Unity uses frame 0 for the Avatar. Two guard samples
    # either side of the clip keep the reference out of the seam tangents.
    scene.frame_set(0)
    for joint in rig.pose.bones:
        joint.rotation_quaternion = Quaternion()
        joint.keyframe_insert("rotation_quaternion", group=joint.name)
    hips = rig.pose.bones["mixamorig:Hips"]
    hips.location = (0, 0, 0)
    hips.keyframe_insert("location", group=hips.name)
    for i in range(-2, frames + 3):
        scene.frame_set(i + 3)
        sample = i % frames if loop else min(frames, max(0, i))
        evaluate(rig, sample / frames)
    rig.animation_data.action.name = name
    scene.frame_set(0)
    result = bpy.ops.export_scene.fbx(
        filepath=str(target / (name + ".fbx")), use_selection=True, object_types={"ARMATURE"},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_NONE",
        axis_forward="-Z", axis_up="Y", bake_space_transform=False, add_leaf_bones=False,
        bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0, path_mode="STRIP")
    require(result == {"FINISHED"}, f"Export failed for {name}")


def main():
    args = arguments(export=True)
    target = args.target.resolve()
    require(not target.exists(), f"Choose a fresh output directory instead of {target}")
    rig, _ = load_body(args)
    for name, frames in (("PlyukhWalk", 62), ("PlyukhRun", 38)):
        bake(rig, target, name, frames, lambda body, t: pose(body, t, name == "PlyukhRun"), loop=True)


if __name__ == "__main__":
    main()
