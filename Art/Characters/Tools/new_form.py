"""Make a local, editable copy of Template with a portable shared armature link."""
import argparse
from pathlib import Path
import re
import sys

import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from validate_rig import DEFAULT_MORPHS, REFERENCE, ROOT, load_body, require


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("name", help="Folder and Blender object name, e.g. Reef")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    name = args.name
    require(re.fullmatch(r"[A-Za-z][A-Za-z0-9_-]{0,62}", name), "Use a short file name starting with a letter")
    folder = ROOT / "Creatures" / name
    require(not folder.exists(), f"Already exists: {folder}")
    args.source = ROOT / "Shared" / "Template.blend"
    args.morphs = DEFAULT_MORPHS
    rig, body = load_body(args, load_ui=True)
    require(rig.data.library, "Template must link BaseRig")
    body.name = body.data.name = body.active_material.name = name
    image = bpy.data.images["Template"]
    image.name = name
    image.filepath_raw = f"//{name}.png"
    for packed in image.packed_files:
        packed.filepath = image.filepath_raw
    rig.data.library.filepath = bpy.path.relpath(str(REFERENCE), start=str(folder)).replace("\\", "/")
    args.source = folder / f"{name}.blend"
    folder.mkdir()
    result = bpy.ops.wm.save_as_mainfile(filepath=str(args.source), compress=True, relative_remap=False)
    require(result == {"FINISHED"}, "Could not save new form")
    load_body(args)
    print("Created", args.source)


if __name__ == "__main__":
    main()
