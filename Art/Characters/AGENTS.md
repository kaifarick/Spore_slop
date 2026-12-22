# Character sources

Read [CharacterGuide.md](CharacterGuide.md) before changing a character, skeleton, shape key or export. Check [BodyForms](../../Docs/Prototype/BodyForms.md) for gameplay and [ArtDirection](../../Docs/Prototype/ArtDirection.md) for the current visual experiment. Follow the [project instructions](../../AGENTS.md) for live scenes and Unity checks.

- Start a new body with [new_form.py](Tools/new_form.py) or Blender Save As from [Template.blend](Shared/Template.blend) with relative path remapping. Work in `Creatures/<Name>/`. Keep scratch exports in `Builds/Characters/`.
- [BaseRig.blend](Shared/BaseRig.blend) is shared by reference. Preserve its 65 bones, hierarchy, bind pose, transforms and contacts. Edit the local mesh, weights, keys and material. Keep independent cosmetic parts in `Shared/Parts/`. The two shipped sources still contain compatible local rigs.
- Use [validate_rig.py](Tools/validate_rig.py) and [export_fbx.py](Tools/export_fbx.py) in a separate background Blender process. For changes to the common rig or tools, check the template, a fresh copy, Ochre and Grebnik. Compare against the current Unity FBX files before replacing assets.
- Distinguish a visual experiment from a playable form. A style study can stay in Blender. For a playable form check all nine loci, contact, movement and network visibility in Unity. Report what ran and what still needs human review.
