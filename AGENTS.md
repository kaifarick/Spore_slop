# Working on Spore_slop

The active prototype is a four-player cooperative PC game on Steam. Its playtest follows mutation, reproduction and individual rebirth in one shared run. Use NetworkPlayer as the main gameplay scene. Keep isolated physics checks in temporary fixtures. The team owns design, priorities, feel and significant architectural trade-offs.

## Game design and references

- **PEAK** and **Spore** are the project's primary game references.
- Use the current [GDD](Docs/Prototype/SPEC.md) as the working baseline and take ownership of developing it as design and implementation work progresses. Draft concrete rules, examples and observable acceptance criteria. Update the GDD with routine refinements as you work.
- Ask the project owner focused questions when a choice materially affects core gameplay, player experience or prototype scope. Present the concrete choice and keep proposed rules marked [P] until agreed. Record significant decisions in [Decisions](Decisions.md).

## Start a task

1. For a named behavior or file, start at its implementation and closest test. For a milestone or handoff, start at [Progress](Docs/Prototype/Progress.md). For slice work, identify the relevant task in the [Roadmap](Docs/Prototype/Roadmap.md) and its requirement in the [SPEC](Docs/Prototype/SPEC.md). The historical sandbox phases have their own section in the roadmap.
2. When ownership is unclear, use the relevant row of [Architecture](Architecture.md). For a design change, read the cited section of [Decisions](Decisions.md) and check its status. Code and authored assets establish current behavior. The task defines the intended change. A [P] in SPEC is open. If a task depends on that choice or conflicts with an accepted ADR, bring the specific decision to the project owner before implementing that part.
3. Pick one playable change and an observable outcome. For example, after the player releases a prop, a second press of Interact can pick up that same prop. Explain the approach briefly for an ambiguous or architectural task. Carry routine implementation and verification through to the result.
4. Work in the existing checkout unless the task calls for isolation. Check the starting Git status and preserve other work. Search in the relevant part of `Assets/_Project` or `Docs` first. Use targeted reads for Unity YAML. Inspect generated directories, package caches or third-party code only for a specific dependency or diagnostic question. Let Unity regenerate its outputs.

## Gameplay boundaries

- Build small components by composition. The player acquires capabilities as the experiment needs them. A target exposes an action through a capability such as `Grabbable`. Keep detection, deciding what action to take, and applying physics identifiable in the code.
- For a new interaction, identify who owns the state, who reads it, and which transforms, Rigidbody settings or colliders change on entry and exit. Check normal release and any interruption the task can trigger, such as ragdoll or disabling the holder. Route those transitions through the responsible component.
- Keep input, gameplay state and presentation separable. Prefer direct references, explicit transitions and readable control flow. Introduce a shared abstraction when a concrete mechanic needs it. A focused rewrite is appropriate when it removes the cause of repeated fixes.
- Tune gameplay in serialized fields on the owning prefab or scene. Preserve authored defaults. When the slice introduces creature parameters, document which changes derive from genes or effects. Choose controlled physics when it improves reliability. Keep the rig, animations and level layout authored in Unity where appropriate.
- Work one milestone at a time. Use [ADR-015](Decisions.md#adr-015--windows-x64-steam-connectivity-spike) for the approved P0.4 configuration. Third-party dependencies require explicit approval. For a network interaction, identify who issues the command, who validates it, who may see the result and what happens on disconnect. The SPEC defines the limits of the slice.

## Unity and Blender assets and tools

- For character models, rigs, shape keys and FBX exports, start with [character instructions](Art/Characters/AGENTS.md) and the [character guide](Art/Characters/CharacterGuide.md). Create new forms from the linked template and verify them against the common rig before importing.

- Tell the project owner promptly when a task needs a tool you cannot access or when a different tool would materially improve the result. Name the tool, explain what it would improve or unblock, and say whether it needs installation, a connection, or access. Continue any useful work you can do with the tools already available.

- Use Rider's semantic tools for C# symbols, usages, inspections and refactoring when available. Check Unity's serialized links separately when renaming fields or changing components. Preserve existing Inspector values, using a field migration such as `FormerlySerializedAs` where applicable.
- Keep each Unity asset and its `.meta` together during moves and renames. Preserve GUIDs. Prefer a targeted Editor operation for scene and prefab edits. Inspect instance overrides before editing, applying or reverting them. Keep scene-specific references on the instance and reusable defaults on the prefab.
- Use **Unity MCP** and **Blender MCP** when available and relevant to the task. Use Unity MCP to inspect and verify live scenes, prefabs and assets in the Editor. Use Blender MCP to inspect or edit objects, meshes and rigs in the open Blender scene. Confirm the active Unity project or Blender scene before making changes.
- Use the relevant Unity CLI and Pipeline skills for live Editor tasks, including project-targeted commands and scripted verification. Run from the repository root and pass `--project-path "$PWD"` to Editor commands. Confirm the returned path before any write or test. For concurrent Editor sessions, open each checkout in its own Editor with its own writable `Library`. Coordinate concurrent edits to the same scene or prefab.
- Reproduce an unclear bug and inspect the failing transition first. Use Console, a focused test, Rider's debugger or a temporary prefixed log to capture the evidence. Ask the human to reproduce when it depends on their input, machine or assessment of feel. Remove diagnostic noise after verification.

## Verify the change

For C# changes, record the starting Console status, explicitly recompile and inspect the result. Auto Refresh can be disabled. For a mechanic, exercise the normal gameplay entry point and the relevant exit or interruption. Use an isolated PlayMode fixture for repeatable behavior and a short playtest for feel. For changes to serialized assets, verify the effective references and overrides in Unity and inspect the Git diff. For documentation-only changes, check the instructions and links against their targets.

Use the [Editor commands and filtered smoke test](Docs/Prototype/Testing.md) for live checks. Read the result summary first. Pull the relevant Console messages or failing test details when needed. State which checks actually ran.

## Handoff

Summarize files changed, behavior, checks actually run, how to reproduce, significant limitations and the next small task. Update [Progress](Docs/Prototype/Progress.md) after a meaningful milestone. Update [Architecture](Architecture.md) when ownership changes. Record actual test results in [Testing](Docs/Prototype/Testing.md). Record significant design decisions in [Decisions](Decisions.md) with their reason, trade-off and when to revisit. Preserve superseded entries and identify their replacement or the outcome of the experiment.
