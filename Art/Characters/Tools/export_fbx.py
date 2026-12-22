"""Validate and export just the selected Plyukh body and armature in a fresh Blender process."""
from pathlib import Path
import sys

import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from validate_rig import arguments, load_body, require


def main():
    args = arguments(export=True)
    target = args.target.resolve()
    require(target.suffix.lower() == ".fbx", "Expected an .fbx output path")
    require(not target.exists(), f"Refusing to overwrite {target}")
    rig, body = load_body(args)

    # Ignore preview poses and the studio setup. Leave the .blend on disk untouched.
    for key in body.data.shape_keys.key_blocks:
        key.value = 0
    body.show_only_shape_key = False
    bpy.ops.object.select_all(action="DESELECT")
    for obj in (rig, body):
        obj.hide_set(False)
        obj.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.context.view_layer.update()
    require(set(bpy.context.selected_objects) == {body, rig}, "Check the body and rig collection visibility")
    target.parent.mkdir(parents=True, exist_ok=True)
    result = bpy.ops.export_scene.fbx(
        filepath=str(target), use_selection=True, object_types={"ARMATURE", "MESH"},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_NONE",
        axis_forward="-Z", axis_up="Y", bake_space_transform=False,
        use_mesh_modifiers=False, add_leaf_bones=False, use_armature_deform_only=False,
        bake_anim=False, path_mode="STRIP", embed_textures=False,
    )
    require(result == {"FINISHED"} and target.is_file(), f"Failed to export {target}")
    print("Exported", target)


if __name__ == "__main__":
    main()
