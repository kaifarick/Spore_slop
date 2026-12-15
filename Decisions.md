# Architectural Decisions

ADR-001 through ADR-012 record the local Prototype0 experiments. References to numbered phases in those entries refer to the sandbox history in the [roadmap](Docs/Prototype/Roadmap.md). Use the status and scope of each entry when planning changes. Accepted entries describe the current design. Superseded entries preserve what was tried and why it was removed. When a playtest changes a decision, record the outcome and the condition for revisiting it. The [architecture map](Architecture.md) identifies today's component owners.

---

## ADR-001: Third-Person Camera — Cinemachine

**Status:** Accepted

Phase 1 introduced a third-person camera to test movement feel. The current rig uses Look-driven yaw. Soft recentering toward the character during forward movement remains a possible experiment. [Phase 1 roadmap](Docs/Prototype/Roadmap.md)

**Decision:** Use **Cinemachine** (`com.unity.cinemachine`) instead of a custom orbit camera script.

**Why install it:**

- Official Unity package, not a third-party dependency
- Phase 1 goal explicitly includes **camera feel** — Cinemachine is faster to tune in the Inspector (distance, damping, FOV, collision avoidance)
- Built-in **camera collision** (avoid clipping through walls) — painful to implement reliably in a custom script
- Ragdoll (Phase 4) and carry (Phase 5) will change player transform unpredictably — Cinemachine handles follow targets better than a minimal custom script
- Less project-owned camera code to maintain while movement/interaction systems are still changing

**Alternative rejected for now:** Custom `ThirdPersonCamera.cs` — viable for a bare-minimum prototype, but shifts time from movement tuning to camera bugs (smoothing, collision, edge cases).

The project pins Cinemachine in the [package manifest](Packages/manifest.json).

**Setup (look-driven yaw — current):**

- `CinemachineCamera` with **Third Person Follow** + **Pan Tilt**
- Follow target: `CameraTarget` (~1.6m). **Yaw = Look Pan** via `CameraTargetLookYaw` so TPF sits behind the camera heading (player stays framed). Ragdoll only moves `CameraTarget` position (hips); yaw stays look-driven.
- `CinemachinePanTilt` **ReferenceFrame = World**. Pan recentering **off** — camera yaw only from Look (strafe turns Visual, not the camera).
- `PlayerMovement` uses **live camera world yaw** for camera-relative move.
- `PlayerCameraInput`: Look → Pan/Tilt; **disarmed** until `sceneLoaded` + cursor lock + settled Look delta (Play/load spike guard). Cursor lock on by default.
- Rig distance/shoulder: Inspector. Do not use **Third Person Aim** for basic sandbox movement (keep disabled).

**Do not:**
- Drive `CameraTarget` from Visual while Pan is World — Aim and TPF disagree → player leaves frame
- Clear `CameraTarget` rotation during ragdoll while Look still writes Pan

**Optional later:** soft recenter Pan toward Visual only while moving mostly forward (not on strafe).

---

## ADR-004: No Hack Fixes — Debug First

**Status:** Accepted

**Context:** During Phase 1 camera debugging, a script overwrote Cinemachine Inspector settings every Play to mask misconfiguration. This was a symptom-level workaround, not a root-cause fix.

Fix the cause in the layer that owns the behavior. When the cause is unclear, reproduce the failing transition and inspect its state in the debugger or Unity Console. Add a temporary diagnostic log if a needed value is missing. Request a human reproduction when the issue requires their input. [Agent workflow](AGENTS.md)

**Examples of hacks to avoid:** runtime Inspector overrides, hidden forced defaults, disabling components from code instead of fixing prefabs/scenes, unrelated "fix-all" logic.

**Exception:** Small bridge scripts with a clear single responsibility (e.g. feeding Look input into Pan/Tilt) are fine. They must not silently re-configure unrelated systems.

---

## ADR-002: Player Movement — CharacterController (Phase 1)

**Status:** Accepted

**Context:** Phase 1 needs reliable walk, run, jump, fall, respawn. Ragdoll is Phase 4.

**Decision:** Use `CharacterController` for Phase 1 movement.

**Why:**

- Predictable control for feel iteration
- Simple ground check and jump
- Ragdoll not required yet

**Trade-off:** Will likely require refactor or hybrid (CC ↔ Rigidbody) when ragdoll is added in Phase 4. Keep movement logic isolated in `PlayerMovement` so camera and respawn are unaffected.

**When to revisit:** Start of Phase 4 (Ragdoll). → Revisited in **ADR-008**.

---

## ADR-003: Respawn — Y Threshold

**Status:** Accepted for Prototype0. Network rebirth has a separate identity and lifecycle under R09.

**Context:** Phase 1 needs fall + respawn without extra systems.

**Decision:** `PlayerRespawn` teleports player when `position.y < fallThresholdY`. Spawn point is a scene Transform.

**Why:** Simplest working solution. Kill-zone triggers can be added later if level design requires them.

**When to revisit:** When building complex vertical levels (post Phase 1).

---

## ADR-005: Object Detection — Facing + Body-Height Box

**Status:** Accepted

**Context:** Phase 2 needs reliable "object in front of player" detection. Player root does not rotate; Visual child faces movement. Camera can free-orbit away from the character.

**Decision:** `PlayerInteraction` detects along the **Visual** (facing) forward, not camera look direction. Uses an `OverlapBox` in front of the player, vertically sized to span the player's own `CharacterController` height (+ a small margin), and selects the nearest `Grabbable`.

**Why:**

- Matches readable body facing for co-op physical play
- Avoids grabbing things behind the character while looking around
- Capability-based (`Grabbable`), not object-type checks
- **Vertical span matches the player's own height, not one fixed detection height** — a single narrow band (e.g. capsule at chest height) geometrically cannot reach short ground objects like food/resources. Debugged during Phase 2 step 1: a `0.35`-radius capsule at chest height missed a `0.6m`-tall test box no matter where it was placed, because the box's top never entered the capsule's narrow reachable band. Root cause was detection geometry, not object placement.

**When to revisit:** If camera-aim grab feels better after throw / ranged interactions exist, or if the box needs independent per-entity tuning (e.g. reaching tall NPCs vs. small items) beyond player-height + margin.

---

## ADR-006: Hold — Kinematic + Reparent (not a Joint)

**Status:** Accepted (Phase 2 step 2, playtested)

**Context:** Phase 2 needs a reliable "hold a grabbed object in front of the player" behavior. Options considered: (a) physics joint (`FixedJoint`/`ConfigurableJoint`) connecting the object to a hold anchor, or (b) directly parenting the object to a `HoldPoint` transform and making its `Rigidbody` kinematic while held.

**Decision:** `PlayerGrab` sets the `Grabbable`'s `Rigidbody.isKinematic = true`, disables its `Collider`s, and reparents it under `HoldPoint` (a child of `Visual`, so it follows body facing). Reversed on release.

**Why:**

- Fully predictable position/rotation while held — no jitter, no joint overshoot, no fighting the `CharacterController`'s non-physical movement
- Disabling colliders while held avoids the held object pushing the player (or being pushed) through unrelated physics contacts
- Matches AGENTS.md: "gameplay reliability and fun are more important than physical purity"
- Simplest version that still lets Phase 3 (dragging) or a later physics-driven carry replace this per-capability, without redesigning `Grabbable`/`PlayerInteraction`

**Trade-off:** No physical resistance/weight feedback while held, and the object can currently be "held" through walls/other geometry (no collision while carried). Acceptable for a Phase 2 test; revisit if carrying interacts badly with level geometry or other players in later phases.

**When to revisit:** Phase 3 (Dragging) or Phase 5 (Living Entities / carrying) if a physics-driven hold (joint-based) is needed for weight/momentum feel.

---

## ADR-007: Drag — Runtime ConfigurableJoint (Spring Drive) to a Kinematic Anchor

**Status:** Superseded / removed from Prototype 0 (2026-09-29)

**Context:** Phase 3 validated physical dragging of heavy props (`Draggable` + `PlayerDrag` + spring `ConfigurableJoint` to `DragAnchor`). Playtested; FixedJoint jitter led to spring drive.

**Why removed:** Prop-drag fought CharacterController (climb-on / clip-into box). Real drag target for the prototype is Phase 5 — drag an injured/ragdolled player by a limb, where that CC↔box conflict does not apply. Hold (`Grabbable`) stays.

**Decision now:** `PlayerDrag` / `Draggable` deleted. `HeavyProp` remains as inert scenery (no drag capability). Spring-joint lessons may inform Phase 5 player-drag later.

**When to revisit:** Phase 5 — drag ragdolled / injured entity.

---

## ADR-008: Ragdoll — CharacterController ↔ Humanoid Bone Ragdoll

**Status:** Accepted for Prototype0 (revised 2026-09-29). Network ragdoll is outside the Steam slice.

**Context:** Phase 4 needs enter ragdoll → physics tumble → recover. After Mixamo X Bot, a single root capsule Rigidbody looked like a stiff prop (“fell like a rock”), not a ragdoll.

**Decision:** `PlayerRagdoll` + `PlayerRagdollBody`:

1. **Normal:** only `CharacterController` on the player root; bone RBs kinematic, bone colliders off; Animator on
2. **Ragdoll:** CC off; Animator off; bone rigidbodies / capsule-box colliders / `CharacterJoint`s active (built once from humanoid bones); tip linear + angular impulse on hips
3. **Recover:** bone physics off; root snapped to hips ground position; Animator plays **GettingUp**; input returns when the clip finishes (or `RecoverImmediate` for respawn)

Enter: debug **R**, or hard landing. Auto get-up after `autoRecoverDelay` (default 2.5 s); **R** during ragdoll starts GettingUp early; **R** during GettingUp skips to control. `CameraTarget` follows hips while tumbling (world-upright). Grab force-release on enter.

**Why:** Bone joints give readable limb tumble; matches the skinned placeholder and future Phase 5 “drag by a limb”.

**Trade-off:** Recover blends ragdoll pose into Mixamo GettingUp (~0.45s) and lifts the mesh to the floor while the clip plays (lying frames sit lower than the standing root). Visual yaw is kept from before the fall — deriving yaw from hips while lying caused a hard spin. A dedicated face-down clip can come later.

**GettingUp height (2026-09-30):** Mixamo Getting Up stores stand-up rise in Root Transform Position (Y). Red **Loop Match** dots on that channel are normal for a one-shot clip (start on floor ≠ end standing) — not an import error. Do **not** apply root motion onto `Visual/Model` and transfer Y at exit (caused upward jerk). Instead bake Root Y/XZ/Rotation into pose via `SporeSlop → Setup Player Animation`, keep `applyRootMotion = false`, and exit with `IsGettingUp = false` only.

**When to revisit:** Separate face-up / face-down get-up clips; joint limit tuning; incapacitated/rescue (Phase 5).

---

## ADR-009: Character Animation — Model under Visual, Animator Driven One-Way

**Status:** Accepted for Prototype0. Subsequent carry and recovery playtests are recorded in [Testing](Docs/Prototype/Testing.md).

**Context:** Phase 4 needs a get-up animation, which requires a skinned character. Placeholder: Mixamo X Bot + Mixamo clips (Humanoid, one Avatar shared by all clips). Movement stays CharacterController-based (ADR-002); ragdoll is bone physics (ADR-008).

**Decision:** The model is a child (`Visual/Model`) of the existing `Visual`; the capsule mesh renderer is disabled. `Animator` has `applyRootMotion = false` — movement stays owned by `PlayerMovement` / ragdoll physics. `PlayerAnimation` only **reads** gameplay state and writes Animator parameters (`Speed`, `IsGrounded`, `IsHolding`); it never drives movement or ragdoll. While ragdolled, Animator is disabled so clips cannot fight bone physics. The controller and prefab wiring are produced by an idempotent Editor tool (`SporeSlop → Setup Player Animation`).

**Why:**

- Visual/physics separation (AGENTS.md: Input → Gameplay State → Physics / Visual Representation) keeps future networking possible
- No changes to movement logic just to show animation; the model can be swapped without touching gameplay code
- Humanoid + shared Avatar lets any Mixamo/other humanoid clip be reused

Foot sliding is possible until the Speed thresholds are tuned. The initial prototype snapped from ragdoll to Idle. ADR-008 documents the implemented GettingUp pose blend and handoff back to locomotion.

**When to revisit:** GettingUp blend; if final creatures are not humanoid.

---

## ADR-010 — Getting up while held

**Status:** Accepted and implemented in Prototype0, sandbox Phase 5.

A ragdolled character stays in ragdoll for the duration of a character grab. Both a player request to get up and expiry of the automatic recovery delay must leave the held character in ragdoll. This keeps bone physics active while another character is holding the body.

`PlayerRagdoll.BeginGettingUp` checks the incoming hold on the ragdoll body. Both manual and timed requests reach this transition. The prototype keeps the original timer deadline. After release, a manual request or expired deadline can start get-up once the body lands. A manual request made in free fall after release stays pending. The recovery probe requires a walkable surface below the lowered pelvis, near-contact at a bone collider, and low pelvis speed normal to the surface. The get-up animation follows that support. Forced respawn has its own recovery path.

The [PlayMode tests](Assets/_Project/Tests/PlayMode/HeldRagdollRecoveryTests.cs) exercise these paths independently with the Player prefab, an actual grab, and keyboard and gamepad input. They check that bone physics stay active during the hold and that control returns after get-up.

## ADR-011 — Local control is a per-instance component

**Status:** Accepted and implemented for local input. Network ownership remains open.

`LocalPlayerInput` reads the devices and dispatches a character's movement, grab and ragdoll commands. A passive character keeps its gameplay components and can fall, be picked up and recover independently. This gives the prototype a second character for local experiments. Revisit device pairing and command authority when multiple input sources are needed.

## ADR-012 — Support a carried ragdoll at the waist and upper back

**Status:** Accepted and implemented for Prototype0. Revisit for a future body-carry experiment.

The single position-locked hip joint allowed free rotation and pulled the pelvis towards the hand even when a wall blocked the limbs. A wall-pressure PlayMode reproduction measured 11.5 cm of overlap and 32 consecutive physics steps above 3 cm.

A standing player can still grab a fallen character by any reachable body collider. The waist and shoulder blades settle across the rescuer's arms. Each support yields under load. A bounded angular drive gives the pelvis a preferred orientation. The carry reference moves through physics, and its reach is clipped against obstacles. The rescuer allows space for the carried body when stepping towards a wall. Bone rotation is damped during the lift and each body returns to its previous damping on release. The skull, palms and feet have collision shapes attached to the existing bone bodies. Normal release and interruption remove both supports together. ADR-010 still governs recovery.

This keeps falling, limb motion and contact with the ground physical. The lift offset is measured in the rescuer’s frame. Loaded turns are limited to 180 degrees per second. Each physical support and its humanoid hand IK use the same point on the carried bone. The lower point is on the back surface of the pelvis collider. The upper point is behind the shoulder blades at a depth proportional to shoulder width. Both points are cached in bone space when the ragdoll is built. At pickup the carry pose accounts for the rescuer’s arm lengths and reserves some elbow bend. A torque-limited acceleration drive controls pelvic rotation across body sizes. Body presets can tune pelvic thickness and back depth on `PlayerRagdollBody`. After the lift, losing more than 0.65 m of waist reach releases both supports. A pickup that cannot bring the body into reach also ends.

Unity 6.3 references for the drive limits, limb contacts and local solver settings are [Configurable Joint](https://docs.unity3d.com/6000.3/Documentation/Manual/class-ConfigurableJoint.html), [Joint and Ragdoll stability](https://docs.unity3d.com/6000.3/Documentation/Manual/RagdollStability.html), [Speculative CCD](https://docs.unity3d.com/6000.3/Documentation/Manual/speculative-ccd.html) and [Character Controller](https://docs.unity3d.com/6000.3/Documentation/Manual/class-CharacterController.html).

## ADR-013 — Four-player Steam slice and preserved physics sandbox

**Accepted, 2026-12-03.** The active prototype tests whether visible traits and private inherited alleles change how four Steam players explore, choose partners and continue a shared run across individual deaths. Preserve Prototype0, its working interactions and its regression tests. Architecture.md and Decisions.md stay at the repository root. [ADR-019](#adr-019--networkplayer-as-the-main-gameplay-scene) supersedes the requirement to keep the separate scene.

The prior roadmap put rescue before networking. Reusing the controller, rig, camera, interaction query and ordinary prop hold lets the team test the genetic loop earlier. Keeping bone ragdoll and body carry in the local sandbox preserves their playtest value and avoids making networked bone simulation a dependency of the slice. Revisit that boundary if a later approved experiment depends on physical rescue. [Scope and acceptance](Docs/Prototype/SPEC.md)

## ADR-014 — Networking candidate for the Steam spike

**Superseded by [ADR-015](#adr-015--windows-x64-steam-connectivity-spike), 2026-12-03.** The audit proposed Netcode for GameObjects, Steamworks.NET and the Unity community SteamNetworkingSockets adapter for the existing GameObject project.

The community adapter declares Unity 2020.3. Its maintainers give no compatibility guarantee for future NGO releases. The P0.3 comparison also considered Mirror with FizzySteamworks. The team selected the Raybel adapter for its documented Windows x64 test on a nearby Unity 6.3 patch. [Community adapter manifest](https://github.com/Unity-Technologies/multiplayer-community-contributions/blob/main/Transports/com.community.netcode.transport.steamnetworkingsockets/package.json) · [Maintenance policy](https://github.com/Unity-Technologies/multiplayer-community-contributions)

## ADR-015 — Windows x64 Steam connectivity spike

**Accepted for P0.4, 2026-12-03.** Target Windows x64 on the project's Unity `6000.3.19f1`. Use Netcode for GameObjects (NGO) `2.13.1` for replication, Steamworks.NET `2025.164.1` for Steam API access, and Raybel Steam Network Transport `0.1.3` for Steam Networking Sockets. The game manages Steam initialization and callbacks, private lobby invitations, readiness and admission. [Raybel package manifest](https://github.com/RaybelGames/Steam-Network-Transport-for-NGO/blob/v0.1.3/package.json) · [Steam lobbies](https://partner.steamgames.com/doc/features/multiplayer/matchmaking)

One trusted playing host runs the simulation and applies each validated client request once. A four-player session has three remote connections. Clients display confirmed state. Losing the game host ends the session even if Steam transfers lobby ownership. This topology fits a short cooperative run and makes the hosting player trusted with private state.

NGO fits the existing GameObject components. Raybel's authors report real-account tests on Windows x64 with this NGO and Steamworks.NET pair on Unity `6000.3.21f1`. Raybel is a third-party, pre-1.0 dependency. Revisit the choice if the approved versions fail to build on the project Editor, or if the real-account runs cannot reproduce the required behavior. The [P0.4 test plan](Docs/Prototype/Testing.md#p04--windows-x64-steam-test-plan) defines the evidence needed before integrating gameplay over Steam. The team brought the isolated NGO pickup check forward while Steam access is pending. [Local P1.2 run](Docs/Prototype/Testing.md#p12--network-pickup-on-loopback) [Raybel tested versions and limitations](https://github.com/RaybelGames/Steam-Network-Transport-for-NGO/blob/v0.1.3/README.md)

## ADR-016 — Held item on client exit

**Accepted for P1, 2026-12-03.** When a client holding an item leaves and the playing host stays, exactly one instance of that item remains in the world with its original ID and no holder. Another player can pick it up. This keeps the shared resource available and requires its lifetime to be independent of the departing player. Verify the transition across processes in T08. [Requirement R12](Docs/Prototype/SPEC.md) · [Test matrix](Docs/Prototype/Testing.md#steam-slice-acceptance-matrix)

## ADR-017 — Playing host and independent server simulation

**Accepted for the prototype, 2026-12-04.** Use a trusted playing host for the four-player Steam run. The server validates gameplay requests and owns shared state. The host's player uses the same request and validation path as remote players. The server can process those requests without a local player, input, camera or UI. Keep Steam lobby integration and transport configuration in session setup. [Steam configuration](#adr-015--windows-x64-steam-connectivity-spike) · [Implementation boundaries](Architecture.md#boundaries-for-the-planned-steam-slice)

The playing host lets the team test cooperative gameplay without operating server infrastructure. The host is trusted with private state, and losing it ends the run. Revisit hosting if the remaining players need to continue after the host quits or if the game needs an authority independent of all players. Moving to a dedicated server would require server startup and deployment and a compatible transport. Raybel 0.1.3 covers playing-host sessions. [Raybel limitations](https://raw.githubusercontent.com/RaybelGames/Steam-Network-Transport-for-NGO/v0.1.3/README.md)

## ADR-018 — Local player progress and fresh runs

**Accepted for the prototype, 2026-12-04.** The playing host runs the shared world. Each player keeps their own progress in a local profile on their device. The client records progress as it receives confirmation from the host, so entries already saved survive the host leaving and carry over when the player joins a different host. The team will decide which progress goes into the profile before implementation. [Playing host](#adr-017--playing-host-and-independent-server-simulation) · [Session requirements](Docs/Prototype/SPEC.md#r01--сессия-steam)

When the host leaves or loses its connection, the run ends and clients return to the menu with a reason. Any participant can host a fresh run with a new world and their existing local profile. Host migration is deferred.

Local profiles let players retain personal progress without a shared backend and let each new run start with a fresh world. An interrupted group loses the shared run and each client retains the progress it saved before the interruption. Revisit hosting if playtests show that losing an ongoing run is too disruptive. [Acceptance case T15](Docs/Prototype/Testing.md#steam-slice-acceptance-matrix)

## ADR-019 — NetworkPlayer as the main gameplay scene

**Accepted, 2026-12-04.** Use NetworkPlayer as the main gameplay scene and the default scene in shared build settings. Retire the separate Prototype0 scene now that the network scene exercises the shared player, map, prop and HUD.

Run scene-level gameplay checks through the NetworkPlayer host and use a separate process for another participant. Keep focused checks for shared prop rules and the retained local ragdoll code in their temporary fixtures. If a later approved feature needs authored rescue geometry, create a fixture for that feature. [Testing](Docs/Prototype/Testing.md#networkplayer-scene-tests)

## ADR-020 — Multiple creature models on shared player physics

**Accepted, 2026-12-15.** Author several base creature prefabs and apply visible mutations to each. Keep the shared rig, controller, collision dimensions and interaction rules from R02. This lets artists vary silhouettes while a single movement and item simulation serves the group. Gameplay modifiers come from expressed traits or effects. [Character requirements](Docs/Prototype/SPEC.md#r02--базовые-модели-и-управление)

The shared skeleton limits limb proportions. Check foot placement, hand contact and mutation attachments on two different silhouettes first. Revisit the constraint if an approved creature design needs different contact points or traversal. Base selection and inheritance remain open.

## ADR-021 — One-press teammate rescue after a ledge impact

**Playtest experiment, 2026-12-15.** A strong push toward a drop gives the player a brief chance to recover, then costs them their cargo and starts a timed hang. A teammate can spend one Interact with free hands to pull them back. The same player can cause the problem and fix it. Keeping deliberate jumps free preserves control over the route.

The host guides both controllers through the pull. This briefly limits steering and allows a common hand contact pose on the shared rig without synchronizing ragdoll joints. Revisit after a group tries the timing under latency, particularly if a rescuer cannot stop in time or the automatic backstep makes the choice feel too easy.

**Weight experiment, 2026-12-15.** Keep the one-press lift for equal or lighter partners. A heavier partner can drag the rescuer over unless they pull inland. This makes the choice of rescuer matter and lets a player react to a bad choice. The test switch affects rescue only and leaves the first inherited trait open. Check whether people can identify the inland direction from the gameplay camera before changing the timing or adding another input.

## ADR-022 — Partial ragdoll on each displayed character

**Playtest experiment, 2026-12-15.** The playing host still resolves contact and movement. Each peer simulates the spine, neck, upper arms, forearms and shins from its displayed pose. Endpoint velocities, gravity, damped springs, fixed segment lengths and angular limits produce follow-through on impact. Static scenery can deflect free limbs. A single weight on the shared rig controls the blend.

This preserves hand targets and controller authority without synchronizing bone bodies. The full local ragdoll retains its exclusive physics and get-up phases under ADR-008. Small pose differences between peers are expected. Contact probes can miss thin edges or start inside a collider. Revisit before assigning gameplay effects to free limb contacts or using markedly different rig proportions.

## ADR-023 — Faceted creature art direction

**Accepted direction, 2026-12-16.** The owner selected option A after reviewing the first creature. Use low-poly forms, restrained faces and expressive movement. Prioritize readable hands, backs and mutation silhouettes at third-person camera distance. Strong planes can make joints look rigid and earth tones can blend into rock. Revisit after a pass and rescue with one replacement skin on the existing rig. The [visual study](Docs/Prototype/ArtDirection.md) illustrates possible environments and traits. Their mechanics and inheritance remain open. Plyukh stays available as the comparison model.

## ADR-024 — Preview local shape changes and stature separately

**Playtest experiment, 2026-12-16.** The owner wants both local scaling and whole-creature growth in addition to cosmetic traits. For the art test, use independent mesh channels for the forearms, abdomen and gills. Uniform scale belongs at the rig's foot origin. Preserve the shared character controller and default physical dimensions under ADR-020. This allows rapid comparisons and keeps the existing hand targets, but a larger or smaller visual rig can miss contacts or clip geometry. Revisit grip, ledge clearance, capsule resizing, recovery and network authority before connecting growth to gameplay. The Inspector ranges are preview limits only.
