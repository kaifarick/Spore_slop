"""Plyukh rolls up from its back, plants both paws and pushes off one palm."""
from math import sqrt
from pathlib import Path
import sys

from mathutils import Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from plyukh_cycles import arc, bake, channels, rotate
from validate_rig import arguments, load_body, require


def rise(rig, t):
    bone, orient, delta = channels(rig)

    def chain(upper, lower, start, end, pole):
        a, b = bone(upper).bone, bone(lower).bone
        direction = (end - start).normalized()
        distance = min((end - start).length, a.length + b.length - .08)
        along = .5 * (distance + (a.length**2 - b.length**2) / distance)
        bend = (pole - direction * direction.dot(pole)).normalized()
        joint = direction * along + bend * sqrt(max(0, a.length**2 - along**2))
        orient(upper, (a.tail_local - a.head_local).rotation_difference(joint))
        orient(lower, (b.tail_local - b.head_local).rotation_difference(direction * distance - joint))

    # Keys in centimetres, degrees and fractions of a two-second action.
    # First rock onto the shoulder blades. Draw the heels in on staggered beats.
    height = arc(t, [(0, 12, 0), (.19, 17, 0), (.37, 12, 0), (.51, 22, 115),
                     (.67, 55, 222), (.87, 100, 78), (.92, 102, 0), (1, 100, 0)])
    depth = arc(t, [(0, -4, 0), (.21, -16, -24), (.38, -20, 0), (.53, -15, 70),
                    (.70, -5, 37), (.87, 1, 0), (1, 0, 0)])
    pelvis = arc(t, [(0, -86, 0), (.21, -96, 0), (.43, -30, 278), (.61, 20, 0),
                     (.79, 10, -70), (.95, -2, 0), (1, 0, 0)])
    trunk = arc(t, [(0, -79, 0), (.12, -68, 140), (.31, -32, 230), (.52, 33, 155),
                    (.62, 42, 0), (.79, 20, -145), (.94, 1, 0), (1, 4, 0)])
    chin = arc(t, [(0, -74, 0), (.15, -29, 215), (.39, 18, 123), (.55, 29, 0),
                   (.70, 19, -46), (.91, -5, 0), (1, 1, 0)])
    lean = arc(t, [(0, 0, 0), (.25, 4, 0), (.48, 10, 0), (.7, -4, 0), (1, 0, 0)])
    hip = Vector((-lean * .27, height, depth))
    root = bone("Hips")
    root.location = root.bone.matrix_local.to_quaternion().inverted() @ (hip - root.bone.head_local)
    root.keyframe_insert("location", group=root.name)
    orient("Hips", rotate("X", pelvis))
    for name, mix in (("Spine", .53), ("Spine1", .86), ("Spine2", 1)):
        orient(name, rotate("Z", lean * mix) @ rotate("X", pelvis + mix * (trunk - pelvis)))
    orient("Neck", rotate("X", .5 * (trunk + chin)))
    orient("Head", rotate("X", chin) @ rotate("Y", -.6 * lean))

    def point(name):
        p = bone(name)
        if p == root:
            return hip
        return point(p.parent.name.split(":")[-1]) + delta[p.parent.name] @ (
            p.bone.head_local - p.parent.bone.head_local)

    for name, side in (("Left", 1), ("Right", -1)):
        s = min(1, max(0, t + .025 * side))
        foot_z = arc(s, [(0, 89, 0), (.22, 47, -230), (.43, 13, -60), (.55, 6, 0), (1, 6, 0)])
        foot_y = arc(s, [(0, 8, 0), (.20, 30, 0), (.36, 13, -123), (.46, 7.5, 0), (1, 7.5, 0)])
        pitch = arc(s, [(0, -77, 0), (.24, -45, 93), (.46, 0, 0), (1, 0, 0)])
        width = arc(s, [(0, 13, 0), (.27, 21, 0), (.48, 16, 0), (1, 16, 0)])
        ankle = Vector((side * width, foot_y, foot_z + 4 * side))
        pole = Vector((side * .42, max(0, 1 - t*1.6), .25 + t))
        chain(name+"UpLeg", name+"Leg", point(name+"UpLeg"), ankle, pole)
        orient(name+"Foot", rotate("Y", side*10) @ rotate("X", pitch))
        orient(name+"ToeBase", rotate("Y", side*10) @ rotate("X", pitch))

        # One palm trails behind the hips while the opposite arm swings past the knee.
        orient(name+"Shoulder", delta[bone("Spine2").name])
        s = min(1, max(0, t + side*.065))
        y = arc(s, [(0, 8, 0), (.29, 6, 0), (.42, 7, 0), (.58, 48, 275),
                    (.72, 81, 80), (.86, 88, 0), (1, 86, 0)])
        z = arc(s, [(0, 7, 0), (.24, -28, 0), (.41, -26, 34), (.62, 56, 233),
                    (.72, 66, 0), (.90, 14, -165), (1, 6, 0)])
        x = arc(s, [(0, 49, 0), (.23, 36, 0), (.42, 37, 42), (.57, 48, 0), (1, 32, 0)])
        wrist = Vector((side*x, y, z))
        chain(name+"Arm", name+"ForeArm", point(name+"Arm"), wrist, Vector((side*.8, .23, -1)))
        pitch = arc(s, [(0, 75, 0), (.42, 83, 0), (.62, 15, 0), (.81, 32, 0), (1, 0, 0)])
        orient(name+"Hand", rotate("X", -pitch) @ rotate("Z", -side*88))


if __name__ == "__main__":
    args = arguments(export=True)
    target = args.target.resolve()
    require(not target.exists(), f"Choose a fresh output directory instead of {target}")
    armature, _ = load_body(args)
    bake(armature, target, "PlyukhBackRise", 120, rise)
