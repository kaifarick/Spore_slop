"""Two in-place jumps on the shared template, sampled from takeoff to first contact."""
from pathlib import Path
import sys

from mathutils import Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from plyukh_cycles import arc, bake, channels, rotate
from validate_rig import arguments, load_body, require


def jump(rig, t, running):
    # The controller moves the centre of mass. Only animate the shape around it.
    bone, orient, delta = channels(rig)
    height = arc(t, [(0, 94, 30), (.14, 100, 0), (.49, 93, -5), (.83, 98, 0), (1, 96, -16)])
    split = arc(t, [(0, 0, 0), (.4, 1, 0), (.64, .85, -1), (1, .2, 0)])
    pelvis = rotate("Y", -(11 if running else 5) * split) @ rotate("Z", 5 * split)
    root = bone("Hips")
    hip = Vector((0, height, -2 if running else 0))
    root.location = root.bone.matrix_local.to_quaternion().inverted() @ (hip - root.bone.head_local)
    root.keyframe_insert("location", group=root.name)
    orient("Hips", pelvis)

    # The cheeks lag behind the chest at liftoff. Look towards the landing on descent.
    lean = arc(t, [(0, 17, -80), (.16, -3, 0), (.49, 13, 0), (.78, 4, -26), (1, 7, 40)])
    if running:
        lean += 10 - 5 * split
    turn = (15 if running else 9) * split
    for name, part in (("Spine", .45), ("Spine1", .84), ("Spine2", 1)):
        orient(name, rotate("X", lean * part) @ rotate("Y", turn * part) @ rotate("Z", -3 * split))
    orient("Neck", rotate("X", .57 * lean) @ rotate("Y", .3 * turn))
    nod = arc(t, [(0, 8, 0), (.21, -11, 0), (.52, 1, 38), (.83, 12, 0), (1, 8, -18)])
    orient("Head", rotate("X", nod) @ rotate("Y", .15 * turn))

    for name, side in (("Left", 1), ("Right", -1)):
        # Angles are measured from the downward vertical. The leading knee opens
        # while the trailing heel is still rising. Keep the final left contact forward.
        if side > 0:
            thigh = arc(t, [(0, 23, 0), (.12, 27, 194), (.41, 96 if running else 76, 0),
                            (.63, 72 if running else 57, -120), (1, 23, -32)])
            shin = arc(t, [(0, 4, 0), (.22, 38, 0), (.46, 6 if running else 23, -29),
                           (.77, -15, 0), (1, -3, 58)])
            foot = arc(t, [(0, 15, 0), (.19, 51, 0), (.52, 12, -105), (.82, -11, 0), (1, -3, 40)])
            upper = arc(t, [(0, 34, 0), (.32, 63 if running else 44, 0), (.62, 42, -105), (1, 14, -30)])
            lower = arc(t, [(0, 14, 0), (.31, 26, 0), (.65, -12, -151), (1, -42, -18)])
        else:
            thigh = arc(t, [(0, 3, 0), (.16, -21 if running else -8, 0),
                            (.58, 18 if running else 45, 0), (1, 7, 0)])
            shin = arc(t, [(0, 22, 0), (.13, 26, 90), (.51, 97 if running else 72, 0),
                           (.77, 59, -201), (1, 21, -55)])
            foot = arc(t, [(0, 23, 0), (.25, 82, 0), (.54, 74, -49), (1, 14, -39)])
            upper = arc(t, [(0, 26, -140), (.3, -52 if running else -36, 0),
                            (.53, -33, 99), (1, 4, 32)])
            lower = arc(t, [(0, -25, -136), (.32, -122 if running else -109, 0),
                            (.62, -82, 176), (1, -46, 20)])

        for part, angle in (("UpLeg", -thigh), ("Leg", shin)):
            rest = bone(name + part).bone
            direction = rotate("X", angle) @ Vector((side * .075, -1, 0))
            orient(name + part, (rest.tail_local - rest.head_local).rotation_difference(direction))
        orient(name + "Foot", rotate("Y", side * 8) @ rotate("X", foot))
        orient(name + "ToeBase", rotate("Y", side * 8) @ rotate("X", foot * .72))

        # Carry the arm swing along the path of travel. Soften the wrist on the way down.
        opening = arc(t, [(0, 19, 0), (.38, 29, 0), (.77, 36, 0), (1, 21, -38)])
        orient(name + "Shoulder", delta[bone("Spine2").name])
        orient(name + "Arm", rotate("X", upper) @ rotate("Z", side * (opening - 90)))
        orient(name + "ForeArm", rotate("X", lower) @ rotate("Z", -side * 82))
        orient(name + "Hand", rotate("X", .73 * lower + 4) @ rotate("Z", -side * 86))


if __name__ == "__main__":
    args = arguments(export=True)
    target = args.target.resolve()
    require(not target.exists(), f"Choose a fresh output directory instead of {target}")
    rig, _ = load_body(args)
    for name, moving in (("PlyukhJump", False), ("PlyukhLeap", True)):
        bake(rig, target, name, 42, lambda body, t: jump(body, t, moving))
