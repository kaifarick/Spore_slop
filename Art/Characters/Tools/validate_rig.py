"""Blender background check for one Plyukh body. Never saves the source file."""
import argparse
from pathlib import Path
import sys

import bpy
from mathutils import Matrix

ROOT = Path(__file__).resolve().parents[1]
REFERENCE = ROOT / "Shared" / "BaseRig.blend"
ANIMATED = ("Blink", "LookRight", "LookLeft", "LookUp", "LookDown",
            "Inhale", "GillLow", "GillMid", "GillHigh")
DEFAULT_MORPHS = ("ForearmL", "ForearmR", "Girth", "GillFan")


def arguments(*, export=False):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    if export:
        parser.add_argument("target", type=Path)
    parser.add_argument("--morphs", nargs="*", default=DEFAULT_MORPHS,
                        help="Replace the default mutation keys for a custom CreatureForm.")
    return parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])


def require(ok, message):
    if not ok:
        raise ValueError(message)


def close_matrix(a, b):
    return all(abs(x - y) <= 0.0001 for row, other in zip(a, b) for x, y in zip(row, other))


def check_armature(rig):
    # Append a reference off-scene so legacy local rigs can also be compared.
    with bpy.data.libraries.load(str(REFERENCE), link=False) as (_, data):
        data.objects = ["Plyukh Rig"]
    reference = data.objects[0]
    require(reference and len(reference.data.bones) == 65, "Invalid BaseRig.blend")
    require(close_matrix(rig.matrix_world, reference.matrix_basis),
            "Rig object transform differs from BaseRig (check Stature and applied scale)")
    bones = rig.data.bones
    require(len(bones) == 65, f"Expected 65 bones, found {len(bones)}")
    for expected in reference.data.bones:
        name = expected.name
        bone = bones.get(name)
        require(bone and bone.use_deform, f"Missing or non-deforming bone {name}")
        require((bone.parent and bone.parent.name) == (expected.parent and expected.parent.name),
                f"Wrong parent on {name}")
        require(close_matrix(bone.matrix_local, expected.matrix_local)
                and (bone.tail_local - expected.tail_local).length <= 0.0001,
                f"Rest pose or length differs on {name}")
        require(close_matrix(rig.pose.bones[name].matrix_basis, Matrix.Identity(4)),
                f"Clear the pose on {name} before export")
    bpy.data.batch_remove(ids=(reference, reference.parent, reference.data))


def check_skin(body, rig, morphs):
    mesh = body.data
    require(close_matrix(body.matrix_world, Matrix.Identity(4)), "Body transform differs from Template")
    require(len(body.modifiers) == 1 and body.modifiers[0].type == "ARMATURE"
            and body.modifiers[0].object == rig and body.modifiers[0].use_vertex_groups,
            "Keep one Armature modifier with vertex groups. Apply other geometry edits before export.")
    require(mesh.uv_layers.active and body.active_material and len(body.material_slots) == 1,
            "Expected UVs and one body material")
    require(len(mesh.polygons) > 0, "Empty mesh")
    indices = {g.index for g in body.vertex_groups if g.name in rig.data.bones}
    for v in mesh.vertices:
        weights = [g.weight for g in v.groups if g.group in indices and g.weight > 0]
        require(1 <= len(weights) <= 4, f"Vertex {v.index} has {len(weights)} bone weights (expected 1-4)")

    keys = mesh.shape_keys
    require(keys and keys.use_relative and keys.reference_key.name == "Basis", "Expected relative keys and Basis")
    basis = keys.reference_key
    for name in (*ANIMATED, *morphs):
        require(name in keys.key_blocks, f"Missing shape {name}")
    preview = []
    for key in list(keys.key_blocks)[1:]:
        require(key.relative_key == basis and not key.mute, f"{key.name} must be enabled and relative to Basis")
        require(any((p.co - q.co).length > 1e-6 for p, q in zip(key.data, basis.data)),
                f"Empty shape {key.name}")
        if key.value != 0:
            preview.append(key.name)
    if preview:
        print("Preview values will be reset in memory on export:", ", ".join(preview))


def load_body(args, *, load_ui=False):
    require(bpy.app.background, "Run this tool in a separate Blender background process")
    source = args.source.resolve(strict=True)
    require(source.suffix.lower() == ".blend", "Expected a .blend file")
    bpy.ops.wm.open_mainfile(filepath=str(source), load_ui=load_ui, use_scripts=False)
    scene = bpy.context.scene
    bpy.context.view_layer.update()
    units = scene.unit_settings
    require(units.system == "METRIC" and units.scale_length == 1, "Use metric units, scale 1")
    rig = scene.objects.get("Plyukh Rig")
    require(rig and rig.type == "ARMATURE" and not rig.data.is_missing, "Missing Plyukh Rig or linked armature")
    if rig.data.library:
        path = rig.data.library.filepath
        require(path.startswith("//") and Path(bpy.path.abspath(path)).resolve() == REFERENCE,
                "Link the armature with a relative path to Shared/BaseRig.blend")
    else:
        print("Local armature. Checking compatibility against BaseRig.")
    root = rig.parent
    require(root and root.name == "Stature" and root.get("height") == 1
            and close_matrix(root.matrix_world, Matrix.Identity(4)), "Reset Stature and set height to 1")
    bodies = [obj for obj in scene.objects if obj.type == "MESH" and obj.find_armature() == rig]
    require(len(bodies) == 1 and bodies[0].parent == root, "Expected one skinned body under Stature")
    body = bodies[0]
    check_armature(rig)
    check_skin(body, rig, args.morphs)
    print(f"PASS {source.name}: 65 bones, {len(body.data.vertices)} vertices, "
          f"{len(body.data.shape_keys.key_blocks) - 1} shapes")
    return rig, body


if __name__ == "__main__":
    load_body(arguments())
