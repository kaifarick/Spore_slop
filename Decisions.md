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

**2026-12-23 · Ground contact refinement.** A step onto a fallen cone lifted the forward box above its top. Keep the primary facing query. Only after a miss, test the front of the grounded controller footprint for a visible loose prop. This adds a second small overlap on empty scans and keeps the pickup range, throw and buffered catch unchanged. An approaching pass takes priority over this extra target. Revisit if players pick the wrong object from a pile or an incoming prop repeatedly prevents an intentional pickup. [Results](Docs/Prototype/Testing.md#pickup-and-push-camera)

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

**Accepted for the prototype, 2026-12-04.** The playing host runs the shared world. Each player keeps their own progress in a local profile on their device. The client records progress as it receives confirmation from the host, so entries already saved survive the host leaving and carry over when the player joins a different host. The original question of which progress to keep was resolved in [ADR-030](#adr-030--characters-and-lineage-across-sessions). [Playing host](#adr-017--playing-host-and-independent-server-simulation) · [Session requirements](Docs/Prototype/SPEC.md#r01--сессия-steam)

When the host leaves or loses its connection, the run ends and clients return to the menu with a reason. Any participant can host a fresh run with a new world and their existing local profile. Host migration is deferred.

Local profiles let players retain personal progress without a shared backend and let each new run start with a fresh world. An interrupted group loses the shared run and each client retains the progress it saved before the interruption. Revisit hosting if playtests show that losing an ongoing run is too disruptive. [Acceptance case T15](Docs/Prototype/Testing.md#steam-slice-acceptance-matrix)

## ADR-019 — NetworkPlayer as the main gameplay scene

**Accepted, 2026-12-04.** Use NetworkPlayer as the main gameplay scene and the default scene in shared build settings. Retire the separate Prototype0 scene now that the network scene exercises the shared player, map, prop and HUD.

Run scene-level gameplay checks through the NetworkPlayer host and use a separate process for another participant. Keep focused checks for shared prop rules and the retained local ragdoll code in their temporary fixtures. If a later approved feature needs authored rescue geometry, create a fixture for that feature. [Testing](Docs/Prototype/Testing.md#networkplayer-scene-tests)

## ADR-020 — Multiple creature models on shared player physics

**Accepted, 2026-12-15.** Author several base creature prefabs and apply visible mutations to each. Keep the shared rig, controller, collision dimensions and interaction rules from R02. This lets artists vary silhouettes while a single movement and item simulation serves the group. Gameplay modifiers come from expressed traits or effects. [Character requirements](Docs/Prototype/SPEC.md#r02--базовые-модели-и-управление)

The shared skeleton limits limb proportions. Check foot placement, hand contact and mutation attachments on two different silhouettes first. Revisit the constraint if an approved creature design needs different contact points or traversal. [ADR-041](#adr-041--founder-choice-and-inherited-body-form) resolves the previously open selection and inheritance questions.

## ADR-021 — One-press teammate rescue after a ledge impact

**Playtest experiment, 2026-12-15.** A strong push toward a drop gives the player a brief chance to recover, then costs them their cargo and starts a timed hang. A teammate can spend one Interact with free hands to pull them back. The same player can cause the problem and fix it. Keeping deliberate jumps free preserves control over the route.

The host guides both controllers through the pull. This briefly limits steering and allows a common hand contact pose on the shared rig without synchronizing ragdoll joints. Revisit after a group tries the timing under latency, particularly if a rescuer cannot stop in time or the automatic backstep makes the choice feel too easy.

**Weight experiment, 2026-12-15.** Keep the one-press lift for equal or lighter partners. A heavier partner can drag the rescuer over unless they pull inland. This makes the choice of rescuer matter and lets a player react to a bad choice. The test switch affects rescue only and leaves the first inherited trait open. Check whether people can identify the inland direction from the gameplay camera before changing the timing or adding another input.

**Owner direction, 2026-12-22 · deferred for research.** Pause further work on automatic ledge grabs and teammate pulls. Keep the existing experiment available. First find an activity that people want to repeat together, then study whether either part earns its place in that activity. Compare the current rescue, a simpler assist and an ordinary fall. Remove unnecessary steps or retire the mechanic if it adds no meaningful decisions or memorable cooperation. Preserve ordinary movement, object pickup and passing. Revisit before making a route depend on rescue. [Review plan](Docs/Prototype/CoreLoop.md#судьба-спасения) · [Roadmap](Docs/Prototype/Roadmap.md#first-playable-outing--iteration-order)

**Owner decision, 2026-12-23 · disabled, source retained.** Supersedes the instruction to leave the experiment available in normal play. Turn off `LedgeRescue` on the shared Player prefab. The current outing is traversable without a pull. A shove still causes the usual stagger and can lead to a fall. It no longer forces a grip, a cargo drop or a wait for another player. Normal fall, ragdoll and respawn rules still apply. Keep the implementation and opt-in fixtures for comparison. When the group activity is settled, decide whether to resume the experiment. **If development stops, remove its code and integrations** using the [R02 cleanup task](Docs/Prototype/Roadmap.md#first-playable-outing--iteration-order).

## ADR-022 — Partial ragdoll on each displayed character

**Playtest experiment, 2026-12-15.** The playing host still resolves contact and movement. Each peer simulates the spine, neck, upper arms, forearms and shins from its displayed pose. Endpoint velocities, gravity, damped springs, fixed segment lengths and angular limits produce follow-through on impact. Static scenery can deflect free limbs. A single weight on the shared rig controls the blend.

This preserves hand targets and controller authority without synchronizing bone bodies. The full local ragdoll retains its exclusive physics and get-up phases under ADR-008. Small pose differences between peers are expected. Contact probes can miss thin edges or start inside a collider. Revisit before assigning gameplay effects to free limb contacts or using markedly different rig proportions.

## ADR-023 — Faceted creature art direction

The character shape direction was superseded by [ADR-044](#adr-044--keep-the-current-soft-forms). The camera readability goals remain in effect.

**Accepted direction, 2026-12-16.** The owner selected option A after reviewing the first creature. Use low-poly forms, restrained faces and expressive movement. Prioritize readable hands, backs and mutation silhouettes at third-person camera distance. Strong planes can make joints look rigid and earth tones can blend into rock. Revisit after a pass and rescue with one replacement skin on the existing rig. The [visual study](Docs/Prototype/ArtDirection.md) illustrates possible environments and traits. Their mechanics and inheritance remain open. Plyukh stays available as the comparison model.

## ADR-024 — Preview local shape changes and stature separately

**Playtest experiment, 2026-12-16.** The owner wants both local scaling and whole-creature growth in addition to cosmetic traits. For the art test, use independent mesh channels for the forearms, abdomen and gills. Uniform scale belongs at the rig's foot origin. Preserve the shared character controller and default physical dimensions under ADR-020. This allows rapid comparisons and keeps the existing hand targets, but a larger or smaller visual rig can miss contacts or clip geometry. Revisit grip, ledge clearance, capsule resizing, recovery and network authority before connecting growth to gameplay. The Inspector ranges are preview limits only.

## ADR-025 — Show prop weight without delaying possession

**Playtest experiment, 2026-12-16.** To keep quick passes and interrupted pickups responsive, the server grants and releases the prop on the existing input and reach checks. The wrists, body and visible mesh share a local lift and throw pose. The prop's physics root still follows HoldPoint under ADR-006 and the network rules above. Only the starting pose and release kind travel with a holder change. This lets a heavier prop settle lower without delaying the throw or streaming bones. The mesh can briefly differ from the collider during release, especially on an immediate throw. Revisit before making the lift interruptible by other players, using reach to clear tight obstacles, or introducing asymmetric cargo.

## ADR-026 — First heritable mutation

**Playtest experiment, 2026-12-16.** The owner delegated the first effect and inheritance model for a trial. In NetworkPlayer a change from 5 to 7.5 m/s moved first ground contact from 2.84 to 4.71 m beyond the release point. A 1.2 to 1.8 m jump also worked, but needs a route designed around the new clearance. Start with the throw so two players can repeat a familiar exchange. The prepared catch can still succeed at short range.

Start each trial locus with two recessive copies. Replacing one with the dominant variant immediately expresses the trait. Each parent supplies a random copy per locus. Resolve effects afresh on the server. Use the strongest contribution per visible shape and multiply speed factors, capped at 0.5–2 times the prefab speed. Only the owner receives the two bits per locus, sorted by stable ID. Both ends must use the same authored set. The shared collider, reach and rescue weight stay independent of these three genes under ADR-020 and ADR-024.

One predictable spore makes repeat measurements possible. Revisit after a human pair tries the same delivery twice, before adding random outcomes, and before deciding harmful variants, physical growth or inheritance at birth.

## ADR-027 — Random spores

**Playtest experiment, 2026-12-16.** The owner requested random outcomes and an occasional strictly harmful mutation. This supersedes the predictable live source in [ADR-026](#adr-026--first-heritable-mutation). Its one-copy rule and the fixed dose for isolated tests remain. No change to physical size, rescue weight, reproduction or temporary effects.

Place five shared sources along the NetworkPlayer approach. The host chooses uniformly among allowed traits the recipient has yet to express. A first draw can grant stronger arms, fan gills, running fins, reef plates or a heavy belly. The belly lowers sprint speed and jump height without compensation. The main route remains walkable. Each player rolls independently. The [values and route](Docs/Prototype/Mutations.md) are trial settings.

Avoiding duplicates guarantees visible feedback and lets one player test all combinations in a run. It also makes the last draw predictable and guarantees the downside for anyone taking all five. Revisit the odds and source count after observing whether pairs choose to share, change roles or avoid the remaining spores. Hidden recessive defects remain a separate decision.

## ADR-028 — Express a visible mutation on the displayed rig

**Playtest experiment, 2026-12-21.** The owner wants each transformation to have a physical response, a voice and a persistent way of moving. Keep the existing host decision and stat timing. Let the displayed rig react once to a new visible trait. Use the same public weights to derive the lasting posture, swing-foot arc and sound character. A late join gets the current gait immediately. A hidden copy cannot generate a public cue through this path.

The weight shift precedes foot IK. The upper body moves before the free limbs simulate. This gives follow-through without moving the controller or adding network messages. Hands, support and impacts take priority. A later impact may cut off a mutation sound and another mutation can replace the inspection. The local timing and voice pitch may differ slightly between peers. Revisit if multiple traits are granted at once, if the roster adds a rig with different proportions, or if players miss the onset during movement.

## ADR-029 — Up to four players

**Owner clarification, 2026-12-21.** The co-op group has up to four people including the host. A pair, trio or full party can play. Each new run can have a different host and a different set of friends. Four accounts remain the full-capacity acceptance case in [ADR-013](#adr-013--four-player-steam-slice-and-preserved-physics-sandbox). This keeps play possible when some friends are unavailable.

[ADR-018](#adr-018--local-player-progress-and-fresh-runs) still applies. Changing the next roster leaves late join and host migration outside the slice. Solo start and continuation alone after a disconnect are open. Check pair compatibility before P4. The proposal to carry characters across sessions was accepted in [ADR-030](#adr-030--characters-and-lineage-across-sessions).

## ADR-030 — Characters and lineage across sessions

**Accepted by the project owner, 2026-12-21.** Only player characters and their family trees persist between sessions. A returning player can bring the same creature, with its appearance, genetic traits and ancestry, to a different host or group. Each run creates a fresh world even when everyone returns. Switching creatures within a run leaves that world intact.

This resolves the scope of [ADR-018](#adr-018--local-player-progress-and-fresh-runs). A family can continue without access to the previous host or the presence of the original group. Players give up continuity of shared stores, nest state and population viability. The same authored terrain can be reused.

Before implementing the lifecycle, decide how many playable characters a profile can hold and how to handle offspring awaiting assignment. Revisit the boundary if playtests show that losing the shared nest prevents players from continuing a family. [GDD](Docs/Prototype/SPEC.md#персонажи-и-родословная-между-сессиями) · [Acceptance check](Docs/Prototype/Testing.md#host-exit-and-local-player-progress)

## ADR-031 — Guest movement under packet loss

**Playtest experiment, 2026-12-21.** In NetworkPlayer a delayed stop left the previous sprint active. When the first outgoing datagram after release was dropped, a 0.52 s sprint sometimes covered over 10 m. Keep the playing host in [ADR-017](#adr-017--playing-host-and-independent-server-simulation) authoritative. Send a reliable change and echo the latest input on the next two ticks independently of the reliable queue. Sequence movement and jump edges separately so a late command cannot undo braking or add another jump. Use NGO unreliable deltas for player position and facing. Keep object transfers and rescue decisions reliable.

A running guest saw x = 15.26 m before a lip at 16 m. The host received that jump at x = 16.75 m with 167 ms RTT, just outside the original grace period. On the host, allow half its measured RTT for a guest press, capped at one extra ledge grace period (100 ms on this prefab). Use the most recent support once. A late successful jump starts from the actual height already reached. It can land farther down the trail.

Allow the owning guest to show up to 24 cm of the first step and 31 cm of lift. Replicated motion, timeout, impact or a rescue clears this offset. The extra traffic and possible short visual correction buy a faster first response. Braking and contact still depend on the host. Use matching builds on every peer. Revisit if players misjudge the lip, collide through each other or see a second takeoff during a [latency playtest](Docs/Prototype/Testing.md#guest-movement-and-loss--2026-12-21).

## ADR-032 — Any two players can form a pair

**Accepted, 2026-12-21.** Remove mechanical sex from R08, the founder profile, offspring, network messages and eligibility. Any two distinct players at the nest can pair with mutual consent. A player can later customise their creature's appearance independently. This supersedes the former R08 requirement for two opposite sexes and the proposed lobby selection.

Friends can continue their own characters across sessions without needing a substitute founder or changing appearance to form a pair. This removes one source of population pressure. Revisit how the group makes interesting decisions about pairing after testing inherited traits with two friends. [Growth, succession and the cost of leaving a parent](Docs/Prototype/Offspring.md) are separate decisions.

## ADR-033 — Conceal the result of conception

**Current experiment, 2026-12-21.** Stop the playable test at mutual consent and inheritance. Roll once at confirmation on the host. A later change of either parent leaves the record intact. Only show the number of conceptions, with no preview of the child or its abilities. This makes the inheritance outcome robust to later parental mutations and preserves the risk in choosing a partner.

An earlier proposal showed the child to both parents before succession. They could then discard every inconvenient outcome. Concealment also removes a chance to bond with the child. Discuss a voluntary commitment before revealing the new body, reasons to give up a successful adult, repeated attempts and who gets to continue a lineage. Age, sacrifice, care, NPC children and assignment are still proposals. Revisit with [the first two-player observations](Docs/Prototype/Offspring.md).

## ADR-034 — Finite lifespan and inherited longevity

**Accepted by the project owner, 2026-12-21.** A creature that survives other hazards eventually dies of old age. Longevity is heritable. Players can extend a living creature’s remaining lifespan, but repeated extensions cannot keep it alive indefinitely. A new world or a different host cannot reset the lifetime of a saved creature. [ADR-030](#adr-030--characters-and-lineage-across-sessions) still defines the save boundary.

With purely voluntary retirement, groups that obtained their ideal traits could stop experimenting with inheritance. Finite lives give even a successful pair a reason to plan for descendants. The cost is eventually losing a favourite creature. Extension gives the group a reason to help that creature live longer. Revisit the pacing if players avoid playing older characters with friends or feel obliged to spend every outing extending their lives.

This supersedes optional mortality in the [earlier ageing proposal](Docs/Prototype/Aging.md) and resolves the age question in [ADR-033](#adr-033--conceal-the-result-of-conception). The current build still stops at conception. The clock, lifespan distribution, genetic model, ways to extend life, early retirement and [succession without an available child](Docs/Prototype/SPEC.md#если-нет-доступного-потомка) remain open.

## ADR-035 — One offspring per conception and a new lineage on death without an heir

**Accepted by the project owner, 2026-12-21.** Each successful conception creates exactly one offspring with two parents. Only one player can take control of that individual. If a player dies and cannot continue as their own offspring, they return as a new first-generation Plyukh while the run continues. The founder has a fresh identity and no parents. The previous family history stays intact. A child of another pair stays with that pair.

This resolves the fallback left open in [ADR-034](#adr-034--finite-lifespan-and-inherited-longevity). It supersedes the shared queue and adoption proposals. Players can keep playing together without taking another pair’s offspring. The trade-off is that if both parents die with only one available child, one player must start a new line. Revisit priority between parents if this leads to a race to die first. [GDD and acceptance cases](Docs/Prototype/SPEC.md#если-нет-доступного-потомка)

## ADR-036 — Personal ownership and voluntary rebirth

**Accepted by the project owner, 2026-12-21.** A successful invitation creates exactly one offspring for the person who sent it. Both creatures are genetic parents. Before agreeing, the recipient sees who will own the egg. The recipient can make a separate invitation for their own egg. Each owner decides when to use their egg while their current creature is alive. No other player can activate it. The owner’s decision precedes disclosure of the offspring’s traits. “Egg” is a working name.

If the owner dies before choosing rebirth, that opportunity is lost. No automatic hatch, posthumous choice or reassignment takes place. While the run continues, that player starts a new lineage with a founder. The other player’s eggs remain theirs. Consent, ownership and use are separate, so the order of deaths never decides who gets a shared child.

This replaces the shared entitlement and priority question in [ADR-035](#adr-035--one-offspring-per-conception-and-a-new-lineage-on-death-without-an-heir) and resolves the early transition question in [ADR-034](#adr-034--finite-lifespan-and-inherited-longevity). It preserves one child per conception and the founder fallback. Two friends need two successful invitations to prepare for both players. Check that recipients understand whom they are helping. Revisit the invitation wording if anyone expects a second egg. [GDD](Docs/Prototype/SPEC.md#личное-перерождение)

## ADR-037 — Unlimited eggs within a session

**Accepted by the project owner, 2026-12-21.** Each accepted invitation adds one personal egg to the sender’s stock under [ADR-036](#adr-036--personal-ownership-and-voluntary-rebirth). There is no gameplay limit on how many eggs a player can hold in a run. At the end of the session all unused eggs expire. Every player starts the next run with zero eggs, even with the same host and group. A character already acquired through confirmed rebirth and their lineage persist under [ADR-030](#adr-030--characters-and-lineage-across-sessions).

This replaces the proposed one-egg storage limit. Players can cooperate with several partners in a single run. Each new group has a reason to cooperate again. Watch for players feeling pressured to change creatures just before quitting. Revisit the session boundary if that pressure regularly drives rebirth. [GDD](Docs/Prototype/SPEC.md#личное-перерождение)

## ADR-038 — World eggs and individual rebirth at the nest

**Accepted by the project owner, 2026-12-21.** Each egg stays in the world at the nest. The sender’s living creature can inspect and select its eggs, each ready immediately. Only that player can confirm the transition at the nest. The new creature cannot use any of its predecessor’s other eggs. This clarifies [ADR-037](#adr-037--unlimited-eggs-within-a-session) and [ADR-036](#adr-036--personal-ownership-and-voluntary-rebirth). Both genetic parents remain in the lineage. Neither consent nor rebirth costs a shared life in this test.

Choosing a pairing can matter even when the roll remains a surprise. The prototype shows the shell number, parent codes and generation. [ADR-033](#adr-033--conceal-the-result-of-conception) keeps the child’s appearance and genes hidden until commitment. On transition the chosen shell disappears and unused shells of the former individual darken. Death without commitment closes every choice for that individual. A departing partner leaves the sender’s choice intact. With no reconnect in the LAN test, the departing player’s own eggs become inactive. End of run clears every shell.

This trades advance planning across multiple generations for a reason to cooperate again after each hatch. Revisit the presentation if people miss the warning about losing alternatives, or mistake a spent shell for a usable one. [Rules and controls](Docs/Prototype/SPEC.md#личное-перерождение)

## ADR-039 — One living creature and an archive of past lines

**Accepted by the project owner, 2026-12-21.** Each player has one living creature. A new founder has no ancestors. A successful hatch continues the lineage through both genetic parents. Death before rebirth moves the old line to a read-only archive and starts a fresh founder. Neither a former individual nor an archived line can be selected to play. This resolves the profile-size question in [ADR-030](#adr-030--characters-and-lineage-across-sessions).

Players can follow a long but bounded succession in the UI. The first implementation shows the nearest 32 generations along a branch. It retains the full parent graph on disk, including shared ancestors. The archive stays local. Only the active body and its ancestry go to a new trusted host. An ancestor supplies identity and parent links without contributing a private allele list to the record.

This keeps the consequences of death meaningful while allowing players to revisit earlier families. Reassess the 32-generation display and the size of the active graph after longer playtests. Steam identity and cloud synchronization remain separate from this local LAN check. [GDD](Docs/Prototype/SPEC.md#персонажи-и-родословная-между-сессиями)

## ADR-040 — Active aging and a shared fruit

**Implemented experiment, 2026-12-21.** The owner asked for the first clock and extension method to be selected after research. [ADR-034](#adr-034--finite-lifespan-and-inherited-longevity) remains binding. The owner paused passive hunger until food exists and reserved gene balance for separate research. The adjustment is a NetworkPlayer variant override. The general starvation simulation and manual tests still work.

[The timing comparison](Docs/Prototype/Aging.md#выбор-темпа-для-networkplayer) puts a neutral lifespan at 120 active minutes, usually reaching a third meeting in a model of 30–60 minute sessions. The host pauses age after 90 seconds of inactivity. A ten-minute warning is also visible before joining. The host applies death once even with simultaneous zero HP. The two longevity copies are independent of spore loci. Old local profiles retain identity and receive neutral longevity.

One shared serving from the far shore buys another 30 minutes once per body. The player holding the fruit can pass it or spend the juice. The seed remains playable. A new world replenishes the juice and preserves the personal limit. This gives a solo player a way to gain time and friends a reason to cooperate. It also lets a fast player spend the only serving. Revisit after observing who drinks, how many players return with very little time and how many lose their line despite trying to prepare. The figures remain [P]. [GDD](Docs/Prototype/SPEC.md#старость-и-долголетие)

## ADR-041 — Founder choice and inherited body form

**Accepted, 2026-12-22.** The player chooses each new founder's base. At conception the host picks one parent's whole base with equal probability. Matching parents guarantee that form. Each egg keeps the result privately alongside its genes until the owner's committed rebirth. A choice in the menu cannot change a living body or an existing egg. This resolves the open part of [ADR-020](#adr-020--multiple-creature-models-on-shared-player-physics) and preserves the commitment in [ADR-038](#adr-038--world-eggs-and-individual-rebirth-at-the-nest).

An immediately playable founder gives each participant a recognizable silhouette. An unpredictable child gives the pair a reason to compare lineages. Stats still come from genes. A named base and a public mask of expressed loci select skinned meshes, morphs and optional bone chains on one controller. The first implementation lets players choose the next founder in the menu before a run. Revisit the timing if players die without realizing which form will appear. Revisit the rig when a desired body needs different hands, ground contacts or physical reach. [Examples and acceptance plan](Docs/Prototype/BodyForms.md)

## ADR-042 — Visual proportions

**Accepted, 2026-12-22.** The owner wants changes to arm and leg length, head size and build to affect appearance and motion only in this test. Preserve the same gameplay capabilities at equal values of the original five traits. This resolves the gameplay boundary for local proportions in [ADR-024](#adr-024--preview-local-shape-changes-and-stature-separately). Uniform stature is still an Inspector preview.

Each new trait is inherited separately. All four use the same spore, conception, private allele and public expression paths as the original traits. Four cosmetic outcomes in a nine-trait pool reduce the odds of each existing outcome. Revisit the weighting after observing whether people still notice enough changes to the group's plans across five shared spores.

The display uses a separate pose after IK and physical recovery. When a hand or foot is constrained, preserving its contact takes priority over exact length. This keeps collision, throws, ledge rescues, mass and jump timing consistent. The trade-off is that an enlarged silhouette may intersect scenery. Revisit before making physical size or reach heritable. [Examples](Docs/Prototype/BodyForms.md#пропорции-в-движении)

## ADR-043 — Opposing proportions

**Accepted, 2026-12-22.** The owner chose a random visible winner when a child receives opposing variants of one proportion. The other copy remains available to future children. Roll once at conception so inspecting the egg, joining another host or opening the profile cannot reroll the winner. Keep both copies private to the authority and the owner. The egg still conceals the result. This extends [ADR-042](#adr-042--visual-proportions) and supersedes the two-variant rule of ADR-026 for the four proportions alone.

**Trial settings [P].** Keep nine equally weighted eligible loci. A spore on a fresh proportion rolls either direction equally. One active copy gives a medium change. Two matching variants give a stronger change. Two opposed variants give the medium grade of one direction with equal odds. Store that winner first in the existing ordered pair. Parent IDs keep their original order in the lineage. Neither hidden copies nor stronger proportions add physical effects. [Values](Docs/Prototype/BodyForms.md#степени-выраженности)

This makes a grandchild's appearance less predictable. The visible grade can suggest two matching variants. A single visible dose cannot distinguish a hidden alternative from a neutral copy. Review after pairs try to identify the stronger grade in motion and explain an unexpected grandchild. Revisit the encoding before tracking which parent contributed each copy.

## ADR-044 — Keep the current soft forms

**Accepted for the prototype, 2026-12-22.** Keep Plyukh, Longsnout and Stout as they appear in the [Unity capture](Docs/Prototype/Art/Minimal/NetworkPlayer.png). The owner found their simple, slightly baffled expressions funny. The [paintover](Docs/Prototype/Art/Minimal/Nest.png) remains an exploration. All five founder options and inheritance rules stay unchanged.

This replaces the faceted character shape preference in [ADR-023](#adr-023--faceted-creature-art-direction). Simple faces put more weight on posture, gaze and hand movement. Revisit if players struggle to tell partners apart or read their actions during the [pass and rescue check](Docs/Prototype/ArtDirection.md#сравнение-в-networkplayer).

## ADR-045 — Fresh playtest runs

**Accepted temporarily, 2026-12-22.** The owner wants repeated clean tests without deleting profiles. NetworkPlayer defaults to an in-memory character and family. The five founder choices are available before hosting or joining. On death only the affected player chooses again. If the last living body dies before anyone returns, the host resets the outing and gives everyone a fresh choice on the same connection. Anyone can confirm first. Voluntary rebirth remains a separate transition.

This suspends cross-session loading and saving from [ADR-030](#adr-030--characters-and-lineage-across-sessions) for these tests. It also defers automatic founder replacement until confirmation. Every profile already on disk stays intact. A group using this mode cannot test long-term aging across sessions. Use the explicit persistent mode on all peers for those tests. Revisit before a longitudinal family playtest or release. [Checks](Docs/Prototype/Testing.md#fresh-runs-and-mutation-lab)

## ADR-046 — Three selectable forms

**Accepted temporarily, 2026-12-23.** After comparing the forms in PlyukhDebug, the owner chose the minimalist family for play. Offer Plyukh, Longsnout and Stout in that order on keys 1–3. This updates the five choices in ADR-044 and ADR-045. The narrower selection keeps silhouettes comparable while the team evaluates motion.

Mark Ochre and Grebnik as archived in their CreatureForm assets. Keep both models, portraits, modules and stable IDs so an existing family still loads. A living creature can pass its form to a child as in ADR-041. Only new founder choices and the local preview use the shorter list. Revisit when comparing another family of silhouettes. Keep all peers on the same roster because the post-death menu sends a choice index.

## ADR-047 — Evolutionary sandbox and local goals

**Accepted direction, 2026-12-23.** The owner chose a cooperative evolutionary sandbox. Players experiment with mutations, each other and the environment. Hunger and gathering give the group reasons to explore, choose a route and try a new use for a trait or a find. Leave a campaign objective open for later. The existing population loss rule in R13 still applies.

A local need can bring friends together, but frequent upkeep can interrupt the experiments they came to try. During the [outing test](Docs/Prototype/CoreLoop.md#зачем-выходить-из-гнезда), note whether a group invents a second use for a find and whether food interrupts that attempt. Revisit the pressure if everyone repeats one supply route or routinely abandons experiments to eat. Specific abilities, resources and timings remain proposals. Keep passive hunger paused until food is playable under [ADR-040](#adr-040--active-aging-and-a-shared-fruit).

## ADR-048 — Sneeze and spring tail trial

**Accepted trial, 2026-12-23.** The owner chose Sneeze and Spring Tail as the first active mutations to implement and test together and through inheritance. Each is a separate dominant binary locus on every form. One active copy grants the action. A second improves transmission only. Conception samples the two independently and fixes the result in the private egg with the other traits.

For the trial give one copy on demand through F2 in a fresh run or select the actions in PlyukhDebug. This keeps both actions available for comparing a pair with a single descendant without changing the existing spore pool or granting genes to persistent characters. The spring launches a loose item or helps a teammate who initiates a jump. Test a joint pass, then let players choose their next activity. Revisit acquisition, timing and controls after the [pair trial](Docs/Prototype/ActiveMutations.md). Sail and other actions remain proposals.

## ADR-049 — A snack and a collector

**Accepted trial, 2026-12-23.** The owner asked for the salt nut bushes, food, empty shell and collector crab together. This expands the [original experiment](Docs/Prototype/SaltBayNature.md) through the trip back to the den. The test is whether the group chooses to play with the remains of a meal. One shell can change hands several times. Picking it up before the claws close leaves the crab empty-handed. A slower player can always retrieve it at the den.

The first version uses one host-controlled route on the lower shelf. This keeps the outcome of a contested pickup consistent and limits where players can attract the crab. Hunger stays paused while the map has only one kind of ordinary food. Timing, catch radius, the limit on loose shells and nutrition are provisional. Revisit after observing a pair recover a shell with and without active mutations, before adding upkeep or other species. [Verification](Docs/Prototype/Testing.md#salt-bay-food-and-collector)

## ADR-050 — A free-roaming collector

**Accepted trial, 2026-12-23.** The owner asked for free movement along the shore and reactions to players and their mutations. This replaces the fixed route in [ADR-049](#adr-049--a-snack-and-a-collector). Retain the single physical shell, the window to intercept it, and protection during carriage. Let curiosity draw the collector toward a visible offering. Close feet take priority. A gust can interrupt one approach, after which the crab persists. Its hop leaves the spring available for the group.

The host samples the existing dry lower beach and uses short walks, rest stops and paths around the den. One level surface keeps the behaviour predictable on a small map. Revisit navigation if wildlife needs ramps, moving terrain or other elevations. Distances and reaction timings are trial values. Watch whether two players invent ways to lure or distract the animal, and whether a late collector is still easy to find. [Checks](Docs/Prototype/Testing.md#free-roaming-collector)

## ADR-051 — Cooperative boulder push

**Accepted trial, 2026-12-23.** The owner requested heavy object pushing with several players on one boulder and visible effort. Start with one free boulder by the first nut bush. Reuse normal movement toward the stone with grounded feet and empty hands. A player can join, turn, oppose or leave without negotiating possession. [The physical sandbox study](Docs/Prototype/PhysicalSandbox.md) describes the next experiments.

The playing host combines one contribution per player per physics step. The stone keeps its own mass, rotation, damping and collisions. A partner can press from a different side. Contact ends with movement away, loss of support, interrupted movement, a held prop or despawn. Preserve the existing one-holder carry rule. Body proportions still have equal reach and push force. A spherical collider and procedural palm placement make the result repeatable at the cost of some sliding over the visual facets. Revisit reach, steering and the speed limit after friends try to turn it together and try to hold it back. The target course and shared lifting remain open. [Verification](Docs/Prototype/Testing.md#cooperative-boulder-push)

## ADR-052 — Downhill interception

**[P] Playable trial, 2026-12-23.** The owner suggested rolling impacts, slopes and a body stop. Extend [ADR-051](#adr-051--cooperative-boulder-push) on the first existing climb. A grounded, stationary player facing the incoming boulder with free hands can hold it. Stepping aside releases the path. Forward movement becomes an uphill push. A back or side impact or a player holding something receives one speed-dependent reaction per encounter. Keep the existing edge risk and allow the player to steer. No damage, forced drop, extra button or stun loop.

A controller previously stopped a stone even with its back turned, without a visible response. Detect incoming speed before the physics solver, keep gravity and rolling friction, and remove only the component pressing into the guard. Aim a push along the player's input up to a 40° deviation from the contact normal so joining the same course off-centre does not steer the stone over the edge. A single prepared player can hold continuously, including against a partner. This simplifies the first trial. Revisit if groups can block each other indefinitely or miss the difference between standing ready and walking forward. [Checks](Docs/Prototype/Testing.md#downhill-boulder)

## ADR-053 — Movable cones

**[P] Playable trial, 2026-12-23.** Test the [third sandbox step](Docs/Prototype/PhysicalSandbox.md#три-шишки) on the existing flat beside the first nut bush. Three upright cones let friends choose a target, rearrange it after a roll, or use the same prop for a throw or a gust. Repeated attempts cost no food. Keep the open route and current grab, release and throw inputs. Each cone has one holder. A full outing reset restores the triangle. Replacing a single player leaves it in play.

A plain rigidbody wedged the first cone between the sphere and sand. On contact the host gives a moving boulder a short deflection response on the cone, proportional to approach speed with capped lift. Ground contacts and stationary stones receive no special kick. Ordinary release can stand a cone on flat sand, but does not guarantee placement on a slope. Revisit if friends struggle to reset the layout, cannot steer glancing hits or leave immediately after the first roll. [Checks](Docs/Prototype/Testing.md#movable-cones)

## ADR-054 — Two-level harvest

**[P] Playable trial, 2026-12-23.** The owner requested interactive bushes, impacts and mutation reactions. Extend [ADR-049](#adr-049--a-snack-and-a-collector) at both rosettes. Keep a freely rolling nut for the first taste and reserve a second one on a flexible branch. Either fruit becomes one shell after eating. Reserve room in the existing eight-item limit while fruit grows. Holding, passing or losing a whole nut never grows a replacement.

An entirely automatic crop gives partners little reason to aim or catch. Requiring a hit for every meal can hide the existing crab encounter. A hand shake keeps the upper fruit available to a solo founder. The same branch rewards an aimed throw, a sprint, a rolling boulder or a gust. A spring tail can redirect the loose nut. A fixed sensor and two visual pivots give a readable impact without a networked joint chain. Revisit the crop size and trajectory if players overlook the branch, always shake and catch alone or run out of loose props. [Comparison and field check](Docs/Prototype/SaltBayNature.md#почему-два-плода)

## ADR-055 — Shore vegetation

**[P] Playable trial, 2026-12-23.** The owner requested motion through coastal plants, boulder impacts and mutation reactions. Extend [the orchard trial](#adr-054--two-level-harvest) to the batched fronds, flower stalks and distant crown. Keep the existing edible crop, route clearance, player capsule and boulder path. Reef plates slightly increase visible brush reach and pressure. A directional sneeze or an actual spring launch can signal a disturbance without anyone crossing the patch.

Derive movement from each peer's replicated bodies. The host supplies mutation origins and directions. Leaves recover locally, so interpolation can shift the exact frame of the motion or puff. A late join sees current pressure and wind without replaying old tracks. This avoids separate triggers and network messages per plant. Revisit if tracks become gameplay evidence for AI, if a new mesh changes the separation of buds and stems or if larger biomes make updating combined meshes too expensive. [Rules and observation](Docs/Prototype/SaltBayNature.md#живые-заросли)

**2026-12-24 · Wind implementation.** A breeze alone kept the three CPU mesh batches active during most of the outing. Use a vertex shader for ambient wind, including the depth and shadow passes. Keep contacts, springs, sound and pollen on the CPU. Two extra vertex attributes on the temporary meshes let the shader fade out as a plant bends. CPU queries now see contact bends only. Revisit bandwidth and spatial subdivision if much larger patches make contact uploads or GPU time significant. [Measurements](Docs/Prototype/Testing.md#shore-wind-on-the-gpu)

## ADR-056 — Sand impressions

**[P] Playable trial, 2026-12-24.** Extend [shore vegetation](#adr-055--shore-vegetation) with a short visual history of footsteps, landings and a rolling stone. A player looking back at a fork can follow the other player's toes or see where the stone rolled even after the stems recover. Use the existing sand palette cell on the walkable surface and leave rock bare. Keep movement, friction, damage and crab decisions independent of the marks.

Each peer draws its displayed stride and local stone contacts. Reuse the shore reset message. This keeps step traffic off the network but gives slightly different footprints and timings on each peer. Late arrivals start with a clean beach. Revisit if tracking becomes necessary to solve a task, if a new terrain replaces the fixed palette or if players mistake the groove for a physical rut. [Field check](Docs/Prototype/SaltBayNature.md#следы-на-песке)

## ADR-057 — Arch beach art trial

**[P] Playable trial, 2026-12-24.** Keep the [soft founders](#adr-044--keep-the-current-soft-forms), current grass and folded leaves. Try a more natural trunk, fruit, stone, sand and local light at the arch. Repeating the founder's stripes on the trunk and the rolling stone's bands on fixed rocks made the beach feel like a set of toys. Give each surface its own evidence of growth or wear. The same edible nut travels between locations, so both trees use the new fruit and matching empty husk.

This adds a sand material, one extra ground draw per applicable pass and one local light without a second shadow map. Preserve the [sand classification](#adr-056--sand-impressions) separately in UV2. Revisit after checking a catch with a mutated partner, following tracks near the wet edge and profiling the scene before extending the look beyond the first beach. [Study and comparison](Docs/Prototype/ArtDirection.md#берег-у-арки)

## ADR-058 — Open water and coastal light

**[P] Playable trial, 2026-12-24.** Extend the [beach study](#adr-057--arch-beach-art-trial) to the view from the nest. Repeated pillars closed the skyline behind the founder. Leave a channel of open water and use the offshore rock window as a landmark. Keep the character shapes, playable ground, fall rules and water level. A low sun and blue skylight separate the warm founder from distant cliffs.

The water uses a moving mesh surface, sampled ripple slopes and a static shoreline field. Baking contact distance and projected shadows avoids a second camera. Moving props do not cast into the field. Rebuild it when the coast or sun direction changes. Offshore geometry stays outside the camera physics scene. Revisit after a catch against the glare and GPU profiling on Windows, or before trying dynamic daylight or a generated coast. [Views and checks](Docs/Prototype/ArtDirection.md#море-за-гнездом)

## ADR-059 — Nest and terraces

**[P] Playable trial, 2026-12-24.** Continue the [coastal light trial](#adr-058--open-water-and-coastal-light) inland. Preserve the three intertwined trunks, three hanging seed shapes and the direction of the route markers. Warm wood and a low woven rim identify home. Pale shell fragments mark the leap in each direction. Small flat stones lead out along the lower path.

Keep the 2.6 m gap and the contact planes on Ground. Put the chipped faces and plants on Shingle so that decorative relief cannot catch a foot, block a throw or add a new handhold. This keeps the takeoff straight and the physical silhouette simpler than the rendered one. Retain the camera queries for Arch and Waymarks. Revisit after two players try the shortcut and recovery shelf without coaching, and check cost on the target PC before extending the treatment to larger areas. [Comparison](Docs/Prototype/ArtDirection.md#гнездо-и-уступы)

## ADR-060 — Wildlife and player invention

**Owner clarification, 2026-12-24.** Wildlife belongs in the world. The owner wants players to invent situations together, with the world providing opportunities. This extends [ADR-047](#adr-047--evolutionary-sandbox-and-local-goals). Prefer interactions players can put to different uses over a detailed explanation of the world's history. Mutations need no particular ecological origin.

This leaves room for surprising combinations but gives players less explicit direction. [Observe what friends invent](Docs/Prototype/WorldDirections.md#что-игроки-придумают-сами) once they understand an animal's response. Revisit the cues and opportunities if they watch once and move on. No specific species, setting or change to [R07](Docs/Prototype/SPEC.md#r07--эволюцигены) was selected.

## ADR-061 — Bodun and shore reactions

**Owner selected the animal and physical reactions for a trial, 2026-12-24.** This is the first playable experiment under [ADR-060](#adr-060--wildlife-and-player-invention). Keep the exact cue, timing and contact rules [P]. [Three outcomes](Docs/Prototype/Art/SaltBay/Bodun.mp4)

The host resolves a real landing on an authored surface. An empty shell can interest the collector below or start a single rush above. The upper plate also accepts a cone. Fixing the point at impact gives another player time to move a target or get in the way without being pursued. A direct interception costs no health or grip. The rock and loose props retain their ordinary physics after the first push.

This trades general navigation and solid-body animal collisions for a predictable trial on one flat patch. Keep the two animals' rules separate behind one local dispatcher. Revisit warning length and legibility if an uncoached partner cannot see a way to intervene. Revisit navigation before moving this animal onto slopes or through obstacles.

## ADR-062 — Bodun contact

**Owner requested a physical reaction, 2026-12-24.** Extends [ADR-061](#adr-061--bodun-and-shore-reactions). Replaces the stationary interception in the first experiment. The animal still stops on the first obstacle. Strength, reach and the trait mapping remain [P]. [Five examples](Docs/Prototype/Art/SaltBay/BodunContact.mp4)

Scare each exposed player once per warning. Preserve steering, catches and jumping. Recheck the first contact during the rush. Give a grounded character an outward step on a grazing hit and a small arc on a direct hit with enough run-up. Keep the ordinary controller, gravity and landing instead of handing control over to full ragdoll. Retain the grip, health and lineage. No new item or ability is required.

Use the expressed jump and stagger multipliers. This lets repeated encounters reveal an inherited difference without deriving collision rules from visible proportions. The trade-off is that jumping and receiving a toss now share part of their tuning. Compare the fins and belly after any changes to jumping. Revisit after friends try to intercept on purpose and after moving the pasture close to an edge.

## ADR-063 — Wet clay

**Owner selected a shared slippery surface for a trial, 2026-12-25.** Extends [ADR-062](#adr-062--bodun-contact) and [the sandbox actions](Docs/Prototype/SandboxActions.md). Put one visible strip on flat ground between the arch hazel and the cones. A pair can choose a dry approach or exploit momentum. Keep the nest, the original boulder push and the cone starts on dry ground.

Keep the existing host authority and ground collider. One authored footprint drives the visible banks and all traction samples. Input remains effective. Expressed stability affects grip. A missed charge can overrun its aim, and a light prop can slide ahead of the animal after a hit. Preserve the single strike and stop the coast at obstructions. Never carry a slippery status into the next life or outing.

This trades general material simulation for a bounded flat patch. The free-prop material affects the whole hull while close to the clay, including simultaneous contacts. Revisit per-contact friction if stacked props become central. Revisit the footprint for uneven terrain. Distances and response strengths remain [P] until a group has tried steering and stopping. [Trial and checks](Docs/Prototype/Testing.md#wet-clay)

## ADR-064 — Base sandbox first

**Owner decision, 2026-12-25.** Pause active mutations in ordinary NetworkPlayer outings. This supersedes the default availability of F2 grants in [ADR-048](#adr-048--sneeze-and-spring-tail-trial). The shore needs to support play that people invent, repeat and change together before we invest more time in animal, prop or terrain reactions to special abilities.

Keep the nine spore traits and reproduction. Sneeze and Spring Tail remain in the genome for compatibility and inheritance. They confer no action or visible attachment in the base sandbox, including on an existing descendant. The host rejects grants, acquisition and use. Preserve the standalone lab and explicit [opt-in tests](Docs/Prototype/Testing.md#base-sandbox). Both peers must agree on the rules before joining.

This postpones testing how special abilities change roles. Revisit after observing groups invent and vary an activity on the shore. Compare an ability against that same activity before adding more combinations.

## ADR-065 — West shelf return

**Owner requested a new descent at the gap, 2026-12-25.** Trial under [ADR-064](#adr-064--base-sandbox-first). Let a player who missed the jump or retrieved a prop walk back to the thrower on the west side. Keep the line across the gap, the north exit past the crab and the longer walk to the east. A second slope could turn the jump into a minor shortcut. Revisit the single connection if it funnels everyone past the crab or makes the northern path redundant.

Use the same static mesh for visible ground and foot support. Expose both ends of the slope with low stone edges and a fork in the trail. Keep the existing camera, grab, movement, item ownership and crab rules. The exact profile and the effect on free play are [P]. [Route and sightlines](Docs/Prototype/SandboxWorld.md#первая-проверка-рельефа) · [Verification](Docs/Prototype/Testing.md#west-shelf-return)

## ADR-066 — Reed lanterns

**Owner requested a responsive thicket on the north path, 2026-12-25.** Trial under [ADR-064](#adr-064--base-sandbox-first) and [ADR-065](#adr-065--west-shelf-return). One cue should work for a player and a loose prop so that friends can mislead one another. Keep a dry lane and room to jump. No ability, inventory use or reward is required. The exact length of the trail, density and readability are [P].

The host chooses touched cups from motion near the soil. Broadcast direction and expiry per cup on NetworkForage. Clay, carry, collision and movement keep their existing owners. A visitor can read a recent trail even after the player who made it leaves. An outing reset clears everything. The leaf pose and light are local GPU effects. Only the touched locations, impulse and expiry must agree. World changes stay out of the family profile.

This adds a network behaviour, so the four NetworkPlayer protocol combinations advance from 6–9 to 10–13. Fresh and persistent, base and opt-in sessions remain separate. The bounded strip trades an extra host overlap query for a shared cue with no per-plant physics or ownership. Revisit the 32-cup limit and the 48-collider buffer before adding distant beds or denser piles. [Checks](Docs/Prototype/Testing.md#reed-lanterns)

## ADR-067 — Den cover

**Owner requested hiding places and ambushes near the crab, 2026-12-25.** Trial under [ADR-064](#adr-064--base-sandbox-first). Use the existing fork where the [west descent](#adr-065--west-shelf-return) meets the [lantern trail](#adr-066--reed-lanterns). The cache faces the gap. A passage runs behind it from the fork to the water. A separate slab screens the approach from the reeds. Neither pursuit nor hiding changes the player's state.

Solid cover keeps the entrance legible from the gap and leaves two ways to find someone. Large silhouettes, held props and a third-person view around a corner can give away a hiding place. Revisit the offsets [P] if a player can watch both openings from one spot, the escape is hard to discover or pairs regularly get stuck on the water side. Keep the main north path open with a prop in hand.

Bake the walls, roof and slab on the existing Cave object. The host samples the sand from above the walls, ignoring the separate roof overhead. The crab can enter from the side. Static geometry ships with the prefab, so peers should use the same content. No extra network state or input. [Examples](Docs/Prototype/SaltBayNature.md#засада-у-норы) · [Verification](Docs/Prototype/Testing.md#den-cover)

## ADR-068 — Spring leaves

**Superseded by [ADR-069](#adr-069--shared-crown-leaf).** Retained for the original two-leaf trial.

**Owner requested an elastic plant at the far crown and delegated partner launch behavior, 2026-12-25.** Trial under [ADR-064](#adr-064--base-sandbox-first). One ordinary jump from a leaf reaches the high shelf. Two surfaces on a common root let someone stand where a prop just flew. Keep the uphill walk and the existing fin shortcut.

**Trial [P].** Revise the voluntary jump in [action 12](Docs/Prototype/SandboxActions.md) for a hard impact on the other leaf. A sprint jump or a high landing can launch a stationary partner once. A step is safe. Turning this into a timed two-button action would make it harder to discover by accident. The cost is a short loss of control over takeoff. The launch leaves steering and grip intact. No automatic chain on return. Revisit the threshold or require a voluntary jump if groups use repeated launches to keep someone from leaving.

Two moving kinematic surfaces keep contacts predictable. Only the host applies impulses. The new displacement pair on NetworkForage requires matching builds. [Rules](Docs/Prototype/SaltBayNature.md#парные-листья) · [Verification](Docs/Prototype/Testing.md#spring-leaves)

## ADR-069 — Shared crown leaf

**Owner selected one broad spring leaf, 2026-12-25.** Replaces [ADR-068](#adr-068--spring-leaves). A single bend makes it easier to see why another player and nearby objects rise. Players can still reach the shelf alone or take the path around it.

**Initial trial, superseded by [ADR-070](#adr-070--repeated-leaf-bounces).** The first qualifying landing starts compression. Additional impacts before release can strengthen the pulse without stacking or postponing it. On a hard impact everyone still supported rebounds once, including the jumper. Each keeps steering and any held prop. A player can jump clear or leave the rim. Returning from a rebound cannot arm the next one. Revisit self-launch if it makes an ordinary solo landing frustrating.

The host owns the impulse. One rounded depth replaces the pair in NetworkForage. Protocols 18–21 keep the previous two-surface builds out of these sessions. [Rules](Docs/Prototype/SaltBayNature.md#общий-упругий-лист) · [Checks](Docs/Prototype/Testing.md#shared-crown-leaf)

## ADR-070 — Repeated leaf bounces

**Owner approved repeated returns and per-type tuning, 2026-12-25.** Replaces the one-shot rule in [ADR-069](#adr-069--shared-crown-leaf). The single blade and its clock stay. A qualifying drop on any cycle starts one compression. Check support at release and assign one vertical impulse per occupant. A player can steer clear and a friend can keep bouncing. A boulder can maintain a cycle without help. Loose fruit, shells and cones are passengers.

**Reason.** A repeatable trick lets players improvise and makes the same landing behave consistently. Heights are authored in metres. The active plant can return energy. A series does not conserve mechanical energy and can continue until something leaves. Revisit the values [P] if passengers struggle to exit or one loose boulder blocks the route. The AI routes remain unchanged. [Details](Docs/Prototype/SaltBayNature.md#общий-упругий-лист) · [Checks](Docs/Prototype/Testing.md#repeated-leaf-bounces)

## ADR-071 — Free prop motion

**Presentation experiment, 2026-12-25.** Keep server physics, reach, ownership and impulses unchanged. In NetworkPlayer the host interpolates free rigidbodies for rendering at the cost of one physics step of visual history. Held, growing and claw-carried props suspend that interpolation. Each guest uses NetworkTransform for the same free motion. The cone, nut, seed and boulder send replaceable pose updates over the sequenced unreliable channel. Grip and form changes, teleports and NGO's periodic axis refresh stay reliable. [ADR-025](#adr-025--show-prop-weight-without-delaying-possession) still governs the two hands.

**Reason and trade-off.** A 50 Hz physics pose repeated on a 60 Hz display, while a lost packet could delay a whole series of guest poses. A grip event can now overtake a late flight sample or trail a newer one. Close that visible gap locally during the reach and release. A sufficiently long interruption can still hide part of a flight. Recheck a missed final update, a rotating landing and a catch with a poor Steam connection before extending this policy to other network objects. [Checks](Docs/Prototype/Testing.md#free-prop-motion)

## ADR-072 — Shared log

**Owner reserved full transport for a pair, 2026-12-25. [P] Pivot and tuning remain experimental.** [Rules and reference notes](Docs/Prototype/SharedLog.md) · [Verification](Docs/Prototype/Testing.md#shared-log). One long prop gets a grip at each cut. The first trial let one player drag the log. This gave a partner little to do. In the revised trial a single carrier can pivot the raised end around the opposite cut. Two can lift and translate the log. Either can let go independently. The single-holder rule in R12 still applies to food, seeds, shells and cones.

**Reason.** The previous heavy box in ADR-007 fought the capsule. The new host-owned body keeps a single collider active, with two bounded forces at the ends. With one carrier a bounded horizontal brake resists drift at the other cut. Its vertical motion remains free. With two, axial input is shared and lateral input independent. There is no joint to the controller and no transfer of network authority. Recovering a dropped end, changing places and pivoting should be possible without a menu. Protocols 22–25 separate the new prefab and prompts from older sessions.

**Trade-off.** A stable flat contact surface and controlled character speed compromise round-log rolling and momentum. Keep the end slots specific to this object until a second heavy prop needs them. Revisit after a pair tries an unprompted turn, handoff and second use. No network ragdoll or general heavy-body dragging is introduced.

## ADR-073 — Island and brook

**2026-12-27 · [P] [Return via the right bank](Docs/Prototype/Testing.md#brook-return).** The steep lip made a direct two-player push roll back into the same pocket. Try a graded exit with a shallow sand hollow and rocks on the seaward side. Keep the uphill side walkable so one player can reverse the diversion. This preserves weight and steering, including the risk of missing the hollow. Revisit if the ordinary camera hides the change in foam or players repeatedly lose the stone to the sea.

**The owner chose a multi-level island surrounded by sea on 2026-12-25. [P] The two outlets, speeds and stone pocket are playtest choices.** Keep rocky overlooks and the rescue ledge. Join the clearing to a low walkable shore and the north trail. The ocean continues to mark the edge of play. A shallow brook lets partners use weight, current and bank access to choose where to catch an object. No swimming mode, new action, delivery condition or active mutation is required.

**Reason and trade-off.** A constant cliff rim made the whole map read as a platform. Low approaches put the water within reach while preserving the upper paths and both crossings. A straight push naturally seats the boulder on the right, so the open channel must also favour the right to make that first push matter. The host samples the actual stone, the bed and a velocity field. A partial obstruction changes the distribution of flow continuously. It cannot raise the water, flood a bank or dam the sea. Revisit the shape if players miss the diversion, cannot move the stone back out or find a new route past the original gap. [Rules](Docs/Prototype/SaltBayNature.md#ручей-у-поляны) · [Verification](Docs/Prototype/Testing.md#island-brook)

## ADR-074 — Shoulder ride

**2026-12-27 · Owner choice for the prototype.** Carry a consenting player on the shoulders. The passenger can jump independently using the carrier's velocity. Defer a separate charged launch. Keep the local unconscious-body experiment in ADR-010 and ADR-012 separate. [Rules and alternatives](Docs/Prototype/PartnerCarry.md) · [Test record](Docs/Prototype/Testing.md#shoulder-ride).

**Reason.** Timing a jump while a friend accelerates, slides or leaves the spring gives both people something to decide. Pairing by invitation avoids intercepting a pickup. Neither player can keep the other attached against their will.

**[P] Trial and limits.** One shared support and an independently swept release space give predictable movement with an animated upper body. This costs a separate physical hitbox on the seated player. The lower player keeps their normal jump and 80% target speed. The upper player can steer on leaving. A cap on takeoff speed limits stacking. No object use during the ride. Two pairs may travel independently. NetworkPlayer protocol combinations move from 22–25 to 26–29 because the player prefab gained a replicated behaviour. Revisit the cap, keys and ride duration after observing unprompted route choices and seeing whether both players want to swap.

**2026-12-27 · [P] Island trial supersedes the speed cap above.** Adding two vertical speeds with the 1.55× ceiling gave a 4.21 m rise from sand, enough to skip the approach to the den roof. On ascent add the passenger's ordinary jump height to the remaining rise. On descent keep the signed velocity and one push. The rider keeps horizontal momentum and cannot auto-step up a wall in flight. A flat takeoff now reaches 2.97 m across the ascent. This keeps the isolated rocks reachable and rewards choosing the upper bank for the roof. Timing affects distance more than height. Revisit after observing the lower player's choices at the wide crossing. [Routes and evidence](Docs/Prototype/Testing.md#island-jump-routes).

## ADR-075 — Reed pocket

**2026-12-27 · Owner choice for the prototype.** Try physical breakage at a single catch on the sandbar in the right arm of the island brook. Players can use a body, a free prop or the rolling stone. [GDD](Docs/Prototype/SPEC.md#r14--вылазки-в-два-биома) · [Checks](Docs/Prototype/Testing.md#reed-pocket).

**Reason.** A partner can choose what to leave, when to open the catch and where to intercept the same objects. An empty catch is also breakable. The existing bed, free prop simulation, stone diversion and return paths remain available. Folding two authored bundles limits the cost of loose debris and makes the opening reusable within one run. This trial does not decide the lifetime of other changes to the island.

**[P] Trial.** The host replicates opening and rise times, with a final occupancy check before restoring the blockers. The nominal eight seconds, footprint and impact thresholds are tuning values. Keep changes until safe recovery or the shared restart, including through a character change or departure. NetworkPlayer protocol combinations move from 26–29 to 30–33 to separate builds with the new NetworkForage behaviour. Revisit after observing a pair voluntarily restage the trick, wait for the return or deliberately keep it open.

## ADR-076 — Clearing to brook

**2026-12-27 · Owner request.** Connect the clearing, wet clay and brook as one physical play area. Extend [ADR-063](#adr-063--wet-clay) beyond its flat strip and keep the fork and return in [ADR-073](#adr-073--island-and-brook).

**[P] Trial.** Let the west shoulder rise first, where a nut shaken loose by the stone lands. Keep the centre of the ringing plate clear and leave a dry route on the east. A player can release on the crest, run beside the rolling objects or meet a friend downstream. The same boulder can still divert the brook. No new input or automatic route.

**Reason and cost.** The previous uphill lip stopped all four tested releases. A first pass allowed the stone through but sent falling nuts back. The two ground meshes now share a profile with the traction and visible clay. Editing the grade requires rebaking both surfaces. A miss can still strand a prop. Revisit if pairs cannot see which route a loose prop took or if the dry side becomes the only usable way up. [Checks](Docs/Prototype/Testing.md#clearing-to-brook)

## ADR-077 — Island crossings

**2026-12-27 · Owner request.** Connect the rest of the island through playable routes and physical interactions. Extend [the clearing](#adr-076--clearing-to-brook) while keeping [the west shelf return](#adr-065--west-shelf-return) and the open gap.

**[P] Trial.** Slope the high road down to the east end of the luminous reeds and the far side of the den. Meet the western rim of the spring leaf with a low tongue of sand. Keep the two inlets and the long dry way home. Let players race an ordinary rolling prop, misdirect a friend with a trail of lights or take turns feeding and firing the leaf. The host still resolves each contact.

**Reason and cost.** Two throws across the old banks fell into the water and a third stopped short of the leaf. The new routes exchange some open water for playable slopes. The east walk from the lower shelf is now about twice the length of the west return. There is still no direct climb to the east rim from below. Revisit if players skip the gap every time or miss the route through the reeds from the normal camera. [Map](Docs/Prototype/IslandRoutes.html) · [Checks](Docs/Prototype/Testing.md#island-crossings)

## ADR-078 — World scale and the test island

**2026-12-29 · Owner direction.** Aim for a large map in the full game. Keep the existing island for [R14](Docs/Prototype/SPEC.md#r14--вылазки-в-два-биома). Limit terrain work to small changes that help test an interaction or fit content. The [three sketches](Docs/Prototype/LevelDesign.md) explore local layouts. No final dimensions or layout have been chosen.

Short routes make it easy to repeat a test. They tell us little about long trips or finding friends far from home. Revisit scale when a playtest needs those distances or the next activity no longer fits on the island.

## ADR-079 — Simple wildlife behaviour

**2026-12-29 · Design direction.** Extend [ADR-060](#adr-060--wildlife-and-player-invention). The owner prefers animals with simple, recognisable behaviour. Give players opportunities to combine that behaviour with ordinary objects and other creatures. Prioritise a crab the group can bring home and feed, with possible shared offspring later, and a short-tempered Bodun whose rush players can anticipate.

Specific reactions to every ability add interactions to maintain and test. A reaction visible only at the instant a nearby player mutates may rarely be seen. Revisit special cases if players seek them out or need them to understand an action. [Trial proposals](Docs/Prototype/WorldDirections.md#характер-животных) leave existing gameplay and the scope of breeding unchanged.

## ADR-080 — Handling animals and provoking a rush

**2026-12-29 · Prototype.** Apply [ADR-079](#adr-079--simple-wildlife-behaviour). Replace the special mutation, sneeze and tail responses in ADR-050 and ADR-061, and retire the upper plate. Keep the collector’s shell hunt, ordinary collisions and the contact outcomes of ADR-062. The common host checks cover visibility, reach, exclusive handling and outing reset. Opt into handling or food per species.

The collector can be carried, released, thrown or fed one ripe nut. It searches near its landing spot. Only its original beach has a cache. Feeding buys a brief calm period. Breeding and persistent taming remain separate proposals. Bodun gives one warning when crowded or struck, then charges in the announced direction. A passing player or a nearby landing can be ignored.

The trade-off is fewer scripted surprises and a less predictable way to line up a rush. Revisit after a pair tries [the encounters](Docs/Prototype/SaltBayNature.md#бодун-на-поляне) without coaching. Check whether they can bring the crab home and make sense of the warning on their own.

## ADR-081 — Animal habitats and charge damage

**2026-12-29 · Owner decision.** Keep a home and a local range per animal. A level designer can move the landmarks together from [NetworkPlayer](Assets/_Project/Scenes/NetworkPlayer.unity). Sample the crab’s walkable area once on spawn, move its cache, cave and sounding rock with the den, and confine the grazer’s charge and slide to its own patch. A crab carried elsewhere still searches its new surroundings for the current outing. The authored home is preserved across resets.

The owner changed the health rule of [ADR-062](#adr-062--bodun-contact) and [ADR-080](#adr-080--handling-animals-and-provoking-a-rush). A physical touch during Rush hurts even on a graze or late jump. Outside Rush the animal deals no damage. The first collision ends the attack. Keep the existing movement response independent of damage. The initial loss of 10 HP is a tuning proposal [P]. Revisit after observing whether pairs understand when contact becomes dangerous and can still experiment together. [Authoring and playtest instructions](Docs/Prototype/SaltBayNature.md#зоны-обитания)

## ADR-082 — Multiple animal habitats

**2026-12-29 · Owner direction.** Allow several independent residents per territory and several territories of the same species. Retain the home and contact rules of [ADR-081](#adr-081--animal-habitats-and-charge-damage). Level designers can duplicate a marker and set its population. A future map builder can supply the same markers before hosting. Neither terrain generation nor streaming is part of this change.

The host reserves explicit homes before placing extra residents. It creates one network object per animal, so a client can identify each movement, grip and release even when several animals share one beach. Each crab owns its cave and cache. Residents share a walkability survey per beach. Restarting the outing reuses these objects and restores their original homes.

This adds network identities and scenery per animal. Revisit simulation distance, visibility and the cost of individual shelters after profiling a larger population. [Map setup](Docs/Prototype/SaltBayNature.md#зоны-обитания) · [Checks](Docs/Prototype/Testing.md#multiple-animal-habitats)

## ADR-083 — One shared nest and carryable eggs

**2026-12-29 · Owner direction for the next trial.** On a fresh start the group selects a site and builds one shared nest. Players may conceive anywhere while close to each other, even before building. Mutual consent immediately creates one physical egg near the pair. Any player can carry it home. The inviter owns the hidden offspring. Only the owner can choose voluntary rebirth, and only after the egg reaches the completed nest. No gestation or separate laying action is needed.

This gives supplies a purpose and lets friends help transport an egg without taking control of someone else's lineage. It changes the location restriction in [ADR-032](#adr-032--any-two-players-can-form-a-pair) and immediate readiness in [ADR-038](#adr-038--world-eggs-and-individual-rebirth-at-the-nest). [Personal ownership](#adr-036--personal-ownership-and-voluntary-rebirth) and [multiple eggs per owner](#adr-037--unlimited-eggs-within-a-session) remain.

**Open.** Revisit the death outcomes in ADR-035, ADR-036, ADR-038 and ADR-039 for an owner with no egg, an egg still in transit or a delivered egg. The existing build keeps its previous death rules pending a decision. Nest persistence and additional nests are deferred. Material quantities remain provisional. [Rules and acceptance scenario](Docs/Prototype/SPEC.md#одно-гнездо-на-стаю)

## ADR-084 — Mutation expeditions and multiple sessions

**2026-12-29 · Owner direction for the full game.** Ordinary mutations can change the journey. Searching for a rare heritable mutation gives the group a shared reason to explore generated locations. After finding the source, friends can keep experimenting or set out again. A creature that survives other hazards should normally have time for several sessions. [Old age](#adr-034--finite-lifespan-and-inherited-longevity) remains inevitable. Consenting partners can conceive in any session and each owner can choose succession independently under [ADR-083](#adr-083--one-shared-nest-and-carryable-eggs), including before the discovery.

The same Plyukh can bring a discovery to a different group and take a chance on inheritance later. A long lifespan can make succession feel remote. A short one can force returning players to rush construction. Compare remaining active time on the third meeting with the time needed to finish the nest and deliver an egg. Check whether a second player has a reason to take part in the discovery and whether the group tries anything of its own afterwards.

**Update.** [ADR-088](#adr-088--free-travel-and-aging-across-islands) confirms a fresh island each run. The current slice retains [fresh worlds](#adr-030--characters-and-lineage-across-sessions), the [authored test island](#adr-078--world-scale-and-the-test-island) and the [base sandbox](#adr-064--base-sandbox-first). Source allocation, clues and [lifespan values](Docs/Prototype/Aging.md#одна-жизнь-на-несколько-встреч) remain proposals. [Expedition design](Docs/Prototype/SPEC.md#экспедиция-за-редкой-мутацией)

## ADR-085 — Location presets

**2026-12-29 · Owner clarification of [ADR-084](#adr-084--mutation-expeditions-and-multiple-sessions).** Begin with one location preset. Each future preset has its own look and characteristic interactions. Generation should vary the layout within a preset. Starting with one lets us test whether two visits produce different decisions while the setting stays recognisable. It also limits visual variety until we add another preset.

**[P]** Start with Salt Bay. Compare two layouts with different approaches to the same discovery. Revisit when both feel familiar and friends still choose different routes. Random preset selection is a candidate once there is a second preset. Keep the [authored island](#adr-078--world-scale-and-the-test-island) for the current slice. [Location rules](Docs/Prototype/SPEC.md#пресеты-локаций)

Ending an expedition with a time skip and a new generation is [under discussion](Docs/Prototype/SessionGoals.md#рождение-в-конце-забега). This does not change individual consent, personal succession, island persistence or the rules for leaving a session.

## ADR-086 — Rebirth ends the expedition together

**2026-12-29 · Owner decision for the target game.** The whole party changes generation together at the nest to finish a run. One ready player helps the others find partners and bring eggs home. Nobody hatches alone or continues that expedition as a descendant. Each player still chooses their own delivered egg and consents for themselves. Conceiving with someone and helping carry their egg are separate from choosing a successor. Traits remain hidden until the group commits.

This supersedes individual timing in [ADR-036](#adr-036--personal-ownership-and-voluntary-rebirth), [ADR-038](#adr-038--world-eggs-and-individual-rebirth-at-the-nest), [ADR-083](#adr-083--one-shared-nest-and-carryable-eggs) and [ADR-084](#adr-084--mutation-expeditions-and-multiple-sessions). It resolves the ending question in [ADR-085](#adr-085--location-presets). The current build still performs individual replacement. Ordinary deaths and the outcome for undelivered eggs remain separate questions.

The intended reward for readiness is a reason to help the last friend. The risk is pressuring that person to choose too soon. Test two friends with one egg, reciprocal invitations, an interrupted final confirmation and four players with different remaining lifetimes. Revisit the waiting experience if ready players routinely stand idle or pressure the last one.

**Update.** [ADR-088](#adr-088--free-travel-and-aging-across-islands) resolves island storage and travel before rebirth. Departure alone cannot trigger the group ending. Handling a changed roster on the current island and an emergency egg with wildlife remain open. [Group transition](Docs/Prototype/SPEC.md#общий-финал-у-гнезда) · [Host authority](#adr-017--playing-host-and-independent-server-simulation)

## ADR-087 — One living creature in one expedition

**Superseded by [ADR-088](#adr-088--free-travel-and-aging-across-islands) on 2026-12-29.** The previous rule is retained below for context. The single living creature rule in ADR-039 still applies.

**2026-12-29 · Owner decision for the target game.** Once a Plyukh starts an expedition, that creature can play only in that expedition. Starting or joining a different run before [the group ending](#adr-086--rebirth-ends-the-expedition-together) requires an explicit choice to start a new line. On confirmed start the previous line goes to the read-only archive and a new first-generation founder becomes the sole living creature. The founder inherits no ancestry, acquired traits, eggs, age or extension from the abandoned creature. After a successful group ending the selected descendant is free to start the next expedition with any host.

This narrows the transfer rule in [ADR-030](#adr-030--characters-and-lineage-across-sessions), retains [one living creature](#adr-039--one-living-creature-and-an-archive-of-past-lines) and resolves the abandonment cost in ADR-086. An invite, lobby visit, cancelled start or disconnection alone does not authorise retiring a line. An old world file must never revive an archived creature, overwrite its replacement or decide readiness for the absent owner.

One active lineage prevents branching the same creature across islands. The cost is high if the former host becomes unavailable. Island storage, how remaining friends finish after a departure and recovery from stale saves remain open. Check a cancelled join, a confirmed switch and a late message from the old host before enabling this in persistent play. [Rules and two-host scenario](Docs/Prototype/CharacterPersistence.md#один-плюх-в-одном-забеге)

## ADR-088 — Free travel and aging across islands

**2026-12-29 · Owner decision for the target game.** Adopt [option В](Docs/Prototype/ExpeditionLength.md#в-временная-стая-на-каждом-острове). A player can take their one living Plyukh into any new run with any friends or host, including before a group rebirth. Leaving, disconnecting or changing islands never creates a founder, retires a line or counts as consent. This supersedes [ADR-087](#adr-087--one-living-creature-in-one-expedition) and confirms [personal profiles and fresh worlds](#adr-030--characters-and-lineage-across-sessions).

Keep identity, lineage, permanent mutations including harmful ones, active age and any lifetime extension already used. Each island starts fresh. No world, nest, loose items, unused eggs or readiness carry over. [Aging](#adr-034--finite-lifespan-and-inherited-longevity) is the main limit on playing one creature. Longevity and extension remain finite. Other causes of death still apply. [Joint rebirth](#adr-086--rebirth-ends-the-expedition-together) ends the current run for the whole party and makes the chosen offspring available for future runs. The previous party has no say over a later island.

Friends can change schedules without stranding a living character. Players may repeatedly switch islands to seek better opportunities or feel rushed to use an egg before leaving. Revisit after a [two-host check](Docs/Prototype/CharacterPersistence.md#путешествие-с-другими-друзьями) if frequent restarts displace exploration or loss of eggs pressures friends into rebirth. Lifespan values, how the remaining party finishes after a disconnect and joining a running game are separate issues. [GDD](Docs/Prototype/SPEC.md#персонажи-и-родословная-между-сессиями)

## ADR-089 — Free placement of the shared nest

**2026-12-29 · Owner decision.** Start each NetworkPlayer island without a nest. The group can pick any sufficiently flat, dry, unobstructed stretch of supported ground. The two sites in the [earlier study](Docs/Prototype/NestSites.html) are examples. Keep one public construction site per island as in [ADR-083](#adr-083--one-shared-nest-and-carryable-eggs). Moving the objective changes the return journey while the landmark arch and player starts stay put.

**[P] First trial.** One forked branch and one bundle of grass in either order. The first accepted placement sets a reversible location. Anyone can pick up that same piece and change the plan. Adding the missing type completes the nest for the rest of the run. The host checks possession, revision, reach, supports and clearance. A competing placement leaves its material with its carrier. Contributions survive a builder leaving. A new run clears the site and supplies.

Two carriers can contribute in parallel. A solo builder can finish in two trips. The cost is finding suitable ground and repeating the errand on every island. Revisit after a [third outing](Docs/Prototype/NestBuilding.md#когда-оставить-сборку-а-когда-убрать) if people cannot read the footprint, keep moving each other's foundations or bring both pieces out of habit. The [group ending](#adr-086--rebirth-ends-the-expedition-together) remains a separate change.

## ADR-090 — Personal clutches in one shared nest

**2026-12-29 · Owner decision.** Keep [one freely placed nest](#adr-089--free-placement-of-the-shared-nest). A distinct place in the same bowl belongs to each active Plyukh. Any carrier can deliver an egg. It joins the inviter's clutch automatically, regardless of who built the nest or carried it last. No extra building, inventory limit or permission to inspect someone else's offspring. Only the owner sees their selection. The [group ending](#adr-086--rebirth-ends-the-expedition-together) is a separate step.

Sharing a destination keeps passes useful. Separating the clutches lets friends see who still needs help. It also makes the rim busier and makes delivery counts public. [P] Try a colour and a pattern on the egg and rim, plus a nearby owner label and delivered count. Zero means no delivery, even if a friend is already carrying an egg. Revisit the markings if [friends confuse owners](Docs/Prototype/NestBuilding.md#одно-гнездо-или-по-гнезду-каждому) after a pass, or read a full clutch as agreement to finish.

## ADR-091 — Gather at the nest before changing generation

**2026-12-29 · Owner decision.** Each player confirms a delivered personal egg at the [shared nest](#adr-090--personal-clutches-in-one-shared-nest). A ready player can leave to help a friend. Only unanimous consent and the whole party back at the nest start the five-second countdown. Anyone can cancel. The [group decision](#adr-086--rebirth-ends-the-expedition-together) ends that island. Each owner gets exactly the selected child on a fresh island.

Gathering gives everyone a visible last chance to stay together before losing the other eggs. A collision can push a friend outside the rim. [P] In NetworkPlayer, crossing the boundary interrupts the clock but keeps the choices. Returning starts five full seconds. Changing a choice withdraws that person's consent immediately. No rare mutation or additional vote from the host is required.

**[P] Roster change experiment.** A disconnect cancels the clock and all votes. Preserve the remaining players' eggs and reopen the same choice for review. Allow new votes by a party of at least two. The last player can explore and keep their current creature under [ADR-088](#adr-088--free-travel-and-aging-across-islands). Revisit if a pair regularly loses its chance to finish because of a brief interruption. [Trade-offs](Docs/Prototype/Generations.md#если-друг-отключился)

**[P] Presentation trial.** [Hatching on the new beach](Docs/Prototype/Testing.md#hatching-and-inherited-traits) uses the existing commitment time. The short delay between shells is visual and audible only. Movement stays available. A shared recap shows public traits. L shows the current player's complete visible list as it was at birth for this run. Keeping the record local avoids exposing the losing allele or changing the profile format. An earlier birth cannot be reconstructed from current genes after a mutation. Revisit the recap duration and placement if people read it instead of watching friends or miss their own new traits.
