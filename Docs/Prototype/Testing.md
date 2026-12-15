# Prototype testing

## Verify a change in the open Unity Editor

The following commands target an already open Editor from the repository root. Where `unity` on PATH resolves to the Intel build on Apple Silicon, substitute `"$HOME/.unity/bin/unity"` in each command to use the installed native binary.

```sh
unity status --project-path "$PWD" --json
unity command console status --project-path "$PWD" --json
unity recompile --project-path "$PWD" --json
```

For changes affecting hold, release or local input, run the PlayMode suite when verification is in scope. Start in Edit Mode with the user's scene edits preserved. The prop, recovery and wall tests use temporary scenes. The wall tests press a carried body against thick and thin walls from opposite sides, slide along each wall and turn the corner. They measure joint separation, penetration, waist motion under sustained pressure and release. The scene tests load NetworkPlayer additively and start a local host from the menu. The recovery fixture also exercises a three-metre drop and loss of grip.

```sh
unity command test run --project-path "$PWD" --mode playmode --async-tests true \
  --filter-type assembly --filter SporeSlop.PlayModeTests
unity command test status --project-path "$PWD" --json
```

Poll `test status` through the Play Mode transition to a terminal result. Read the suite summary, including NetworkPlayer scene, prop, recovery, wall and size cases, then inspect individual failures. Check new Console entries relative to the starting cursor. If the Editor is unavailable, report which live checks remain unverified. Follow any task-specific limits on tests, Play Mode, builds or writes.

**2026-12-15 · PlayMode rerun passed, 14/14.** The first full run passed 13/14. `ContestedPropPickupTests.PlayerAThenPlayerB` failed during teardown when Unity Package Manager logged HTTP 400 while requesting an access token. The full rerun passed in 27.57 seconds, including both contested pickup orders. The Editor returned to Edit Mode with zero current Console errors or warnings.

For a network gameplay test, use NetworkPlayer with its authored player prefab, gameplay components and Inspector settings. For pickup and throw, both players should see the prop attach at the hand, leave it on throw, collide with the level and become available to the other player where it lands. NetworkPickup remains a regression check for transport, ownership and replication. [NetworkPlayer](../../Assets/_Project/Scenes/NetworkPlayer.unity) · [PlayerGrab](../../Assets/_Project/Scripts/Player/PlayerGrab.cs)

## P2.2 — locus authoring and genotype data

In the Project window choose **Create → SporeSlop → Genetics → Locus**. Set a unique **Id** and fill **Allele Ids** with the variants allowed at that locus. Keep the ID when renaming the asset. IDs are case-sensitive. [LocusDefinition](../../Assets/_Project/Scripts/Genetics/LocusDefinition.cs)

**PASS · 5/5 EditMode tests.** The genotype reads three configured loci by ID and keeps a separate, read-only copy of each creature's alleles. Unknown alleles, empty selections and invalid or duplicate IDs are rejected. A separate Editor check saved a temporary locus asset, unloaded it and read it back into a genotype. T01–T02 remain pending for the agreed inheritance rules. [Tests](../../Assets/_Project/Tests/EditMode/GenotypeTests.cs)

```sh
unity command test run --project-path "$PWD" --mode editor --filter-type assembly --filter SporeSlop.EditModeTests
```

## NetworkPlayer scene tests

### Ochre Plyukh and the coastal path · 2026-12-16

**Partial pass · Unity 6000.3.19f1.** Explicit compilation succeeded. The two focused Plyukh checks passed in 0.73 s. `HostWalksThroughTheArchApproachAndReturnsToTheRamp` passed in 12.07 s. Two full PlayMode runs passed 62/63 in 63.16 s and 63.41 s. Both failed `RagdollCarryWallTests.CarryIntoWallSlideAndRoundCorner` with 9.7 cm of left hand penetration against the 6 cm limit. In the isolated pair the thick wall passed and `CarryAlongThinWallAndInterruptHold` exceeded the two-tick budget with four ticks at 3.8 cm. Both local full-ragdoll failures have occurred previously. No tolerances changed.

Development build `build_38c34806d369` ran two macOS peers on loopback. Both loaded both skins with valid bone and material references. Walk up the ramp, pass between the basalt columns and follow the ledge to the nest. The host reached the nest. At the original rescue edge, a heavy host pulled the stationary helper off. Moving inland saved the host in the second run. See `Trail.gif`, `Fall.gif` and `Lift.gif` under `Builds/NetworkPlayer/Ochre-macOS`. Runtime Pipeline was disabled again. Release build `build_6f116c005a3f` succeeded with 345 warnings and zero errors. The launcher started two separate processes. The Editor ended with the same zero errors and 25 warnings as at the start.

For a local preview in Play Mode, select the spawned player's Visual/Model and edit Stature (0.8–1.25), Left Forearm, Right Forearm, Girth and Gill Fan in Plyukh Appearance. Check the soles and blink. The multiplayer tests used default stature. Preview values do not replicate or change the controller. Physical grip alignment at extreme sizes still needs evaluation.

### Plyukh on the shared rig · 2026-12-16

**PASS · Unity 6000.3.19f1.** Explicit compilation succeeded. The [movement fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) verifies one active skin, all bone links, a textured material, the deformed body at rest, in a jump and after landing, and a complete blink. The first mesh measurement applied the imported scale twice. Baking with scale compensation fixed the test. Replacing Visual/Model changed the nested Animator ID. The NetworkAnimator reference and AlwaysAnimate override were rebound and checked in the [host jump test](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs). The focused test passed, then 61/61 PlayMode tests passed in 42.41 s, including full local recovery and partial ragdoll.

Development build `build_6cb337fd719f` ran two macOS processes on loopback. Both peers checked both players for Plyukh, a working material and resolved bones. Make the host heavy with F2, bump them over the upper lip, then press E on the guest. Remaining still sent both players down. Pulling inland brought both back up. Both runs ended with the two peers agreeing on player positions within 1 cm. The large faces can touch at the end of the pull. The sprout and gills follow the head and have no individual colliders.

Release build `build_064f47b2d41a` succeeded with zero errors and 345 shader warnings. The launcher in `Builds/NetworkPlayer/Plyukh-macOS` started two processes. `Fall.gif` and `Lift.gif` show the development runs. Runtime Pipeline was restored to disabled. The original controller and the gameplay capsule remain shared. Four participants, latency and a second creature silhouette remain untested.

### Partial ragdoll and recovery · 2026-12-15

**PASS · Unity 6000.3.19f1.** Explicit compilation succeeded. The full PlayMode run passed 60/60 in 65.91 s, again in 65.83 s after correcting foot placement and in 65.19 s after adjusting the loaded heel.

The [movement fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) drops two identical players 2.7 m in parallel. One has `inertiaWeight` set to zero. The test compares joint rotations and forearm length on the same retargeted frame, checks root separation to 2 mm, then checks return to animation. A separate jump transfers control to full ragdoll, waits through get-up and verifies another jump. The first test version compared against bind-pose length and assumed recovery ended after a fixed delay. Those assumptions failed during IK stretching and the get-up clip.

| Frame duration | Peak forearm difference | Shin | Spine | Neck |
|---|---:|---:|---:|---:|
| 20 ms | 35.5° | 2.5° | 16.7° | 15.3° |
| 40 ms | 35.7° | 2.2° | 15.4° | 15.3° |

With the wall 0.53 m to the side, the first forearm-only contact response let the wrist reach 0.674 m. After including the shoulder, the wrist reached 0.476 m beside the wall and 0.728 m in open space. All four focused tests passed in 5.23 s. Both Player and NetworkPlayer use inertia weight 0.9. Only the local fixture enables full ragdoll.

In the first two-process recording the trailing toe crossed into the wall when the heavy rescue failed. The descent IK target was below the humanoid origin at the soles. The release now guides the foot over the corner and blends into the same descent target as a jump. In the 20 ms fixture the trailing toe cleared the wall by 0.188 m below deck level. Maximum ankle movement relative to the root was 0.102 m per frame during the first 0.46 s. Jump extension was 0.850 m and the landing dip was 0.162 m.

In NetworkPlayer the helper can stand flush with the platform. This exposed a separate 4 cm toe dip during bracing. The rear heel now rises under load according to deck height. Development build `build_686a0cea0add` passed two local macOS runs. With a heavy host hanging, the guest pressed E and stayed still on one run, then pressed E and moved inland on the other. The first run ended with both players below, the second with both above. Final root positions agreed within 1 cm. The helper's inertia blend was suppressed during the grip, reached full blend on release into the fall and settled on landing. After the first 0.25 s of bracing, the trailing toe joint stayed at least 1.9 cm above the deck. On descent it cleared the wall by 8.4 cm on the host and 23.9 cm on the guest. The measurements cover the toe joint only. No artificial latency or second machine was used.

Release build `build_1d1d6aa1eb8e` in `Builds/NetworkPlayer/Inertia-macOS` succeeded with zero errors and 345 warnings including Sentis shaders. None of the warnings mentioned the changed movement scripts. The launcher started two processes. Runtime Pipeline was restored to disabled. The folder contains the development recordings `Fall.gif` and `Lift.gif`, plus `Compare.gif` aligned to the previous motion build by rescue phase.

### Motion and contact during a rescue · 2026-12-15

**PASS · Unity 6000.3.19f1.** Explicit compilation succeeded. All 13 focused ledge tests passed in 13.14 s. The full PlayMode run after the jump and landing pass passed 56/56 in 60.05 s. The [movement fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) uses a fixed 20 ms frame. The initial brace test failed before the changes.

| What the fixture measured | Before | After |
|---|---:|---:|
| Peak left and right ankle height relative to the opposite ankle during the struggle | 0.001 / 0.000 m | 0.116 / 0.115 m |
| Sum of the smaller forward displacement of the two feet each frame during the struggle | 0.198 m | 0.040 m |
| Largest single-frame displacement of the head relative to the player root around release | 1.095 m | 0.129 m |
| Largest single-frame forward displacement of the helper root around release | 0.183 m | 0.080 m |

During the jump the shorter vertical distance from the hips to either ankle reached 0.974 m on descent. Hips dipped 0.163 m below standing height on landing. The separate grip test measured 0.083 m minimum hand separation. The checks cover motion and contact with the current rig. The fall uses controller travel and humanoid IK. It does not simulate free bone collisions.

**PASS · two local macOS processes, UDP loopback, Development build `build_7c74fe90971f`.** Repeated the heavy rescue below with a temporary side camera on the host. With no counter-input, both players landed on the lower floor at y = 1.08 m. With a guest keyboard retreat both stayed on the deck at y = 3.08 and 3.00 m. Each peer reported both roles free, prompts cleared and final player positions within 1 cm of the other peer. The shared rescue timings and input requirements stayed the same.

`Compare.gif` pairs the previous heavy rescue recording with the new one. The two clips are aligned at phase changes and slowed to 20 fps for inspection. `Lift.gif` shows the successful rescue. To reproduce, follow the two-window directions below and watch the supporting ankle, shoulder follow-through and the transition from bent knees to free fall.

Release build `build_0fe9e8949380` refreshed the application in `Builds/NetworkPlayer/Motion-macOS` with zero errors and 345 warnings. The existing launcher started two game processes. The previous weight experiment remains in `Weight-macOS`. Runtime Pipeline is disabled again. Editor Console counts before and after the pass were zero errors and 25 warnings.

### Bracing against a heavier teammate · 2026-12-15

**PASS · Unity 6000.3.19f1.** Explicit compilation succeeded. The 12 focused `LedgeBump` tests passed in 12.13 s. The full PlayMode run after tuning passed 54/54 in 59.20 s, including the F2 button in NetworkPlayer. Five new [movement cases](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) cover the double fall and both players jumping afterwards, a successful retreat, a brief tap followed by sideways movement, equal heavy weights and a disappearing partner. The shared and network prefabs both resolve to a 1.15 s window and 0.32 s hold.

Repeat the ramp approach below. On the player who will stand at the edge, open F2, click the weight button until it reads «Тяжёлый» and close F2. Leave the runner at ordinary weight. Press E at the heavy warning and wait. Both should end up below. Repeat with the helper moving away from the drop immediately after E. Keep moving until the lift starts. Making both players heavy restores the ordinary one-press lift.

**PASS · two local macOS processes, UDP loopback, Development build `build_129385356835`.** A temporary probe toggled the host's test weight through its RPC and drove the ramp approach with MoveRpc. The guest saw the heavy warning, pressed E via the Input System and tried to change weight during the struggle. The host rejected that change. Without countering, the guest skidded another 0.21 m after contact and both landed below at y = 1.08 m. In a separate run a camera-relative keyboard retreat 0.46 s into the struggle brought the host to y = 3.08 m and the guest to y = 3.00 m. Both windows returned to Free with prompts cleared and positions agreeing within 1 cm. The first recording probe timed out reading the wrong component at export. Both cases passed after correcting the probe. No internet latency or human reaction time was measured.

Release build `build_76fc04c24874` completed with zero errors and 345 warnings. The launcher in `Builds/NetworkPlayer/Weight-macOS` started two game processes. `Weight.gif` shows the double fall from the Development build. Runtime Pipeline was restored to disabled. The Editor showed zero errors and 25 warnings before and after the change.

### Rescue after a teammate bump · 2026-12-15

**PASS · 48/48 PlayMode in 46.77 s on Unity 6000.3.19f1.** Explicit compilation passed. The seven `LedgeBump` tests in [CharacterMovementTests](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) took 2.55 s separately. They cover pulling up and resuming movement, falling on timeout, stepping back, dropping cargo on slip, two helpers, early Interact and blocked reach followed by disabling the helper. Closest hand separation was 5.7 cm. The original bump alone left the second player standing at z = 2.955 m on a deck ending at 3 m.

**PASS · two local macOS processes, UDP loopback, Development build `build_59a51625690f`.** A temporary probe walked each player up the ramp through MoveRpc. The guest sprinted into the host toward the exposed z = −12 m lip at x ≈ 3.2 m. The host hung at y = 1.47 m and returned to y = 3.08 m, 39 cm inside the lip. The guest saw the final position within 1 cm. Both roles ended free and the prompts cleared. The side view in `Rescue.gif` used a temporary camera for this run.

Repeated with the host carrying the cube, default cameras and a guest E event queued through the Input System. Both processes saw the holder change from host to nobody. Screenshots confirmed the hanging player's call for help and the guest's pull prompt. In a third run the guest kept sprinting for 0.22 s after seeing contact. Disconnecting that guest 0.16 s into the pull cleared the pair and the host landed at y = 1.08 m. These runs used scripted timing on one Mac. Human reaction time, internet latency and a four-player crowd remain untested.

To reproduce, launch two windows, create a run and join by IP using `127.0.0.1`. The host can pick up the cube with E. From the host spawn with the initial camera, hold D up the ramp, then W to cross past the ramp. Approach the open side with A and stop when the arms spread. Have the guest follow the ramp, line up several metres behind the host and sprint toward the edge. Release movement on contact. The host can move inland immediately to recover or wait for the hang. The guest faces the lip with empty hands and presses E once when prompted. Repeat without helping to see the drop.

Release build `build_4cf93874870d` completed with zero errors and 345 shader warnings. The launcher in `Builds/NetworkPlayer/Rescue-macOS` started two game processes. Runtime Pipeline was disabled again before the release build. The final Editor Console showed zero errors and 25 warnings, the same counts as at the start.

### Slopes and exposed ledges · 2026-12-15

**PASS on rerun · 41/41 PlayMode in 40.75 s, Unity 6000.3.19f1.** Explicit compilation and all 24 focused movement tests passed. The first full run passed 40/41. The thick wall carry test measured 0.097 m penetration of the left hand against the 0.060 m limit. In the isolated two-test rerun the thick wall passed and the thin wall exceeded 0.030 m for four physics steps. Both passed on the next full run with unchanged thresholds. Wall carry remains intermittent.

With the initial controller the 30° downhill sprint lost grounding in 33 of 45 frames. Travel after release was 3.706 m in 0.6 s. The [movement fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) now stays grounded through the crest and descent, brakes in 1.080 m and stays still. At a 22° cross slope, the ankle height difference matched the surface rise of 0.107 m. On a 2 m approach, releasing walk at 1.738 m stopped at 1.880 m, leaving 0.120 m before the drop. Walking off with a prop and jumping after running off the lip also passed.

The first two-process run exposed a frame rate issue on the actual ramp. Unity reported side contact on a walkable surface and the controller discarded speed every frame. In the 2 ms regression case, travel over 100 updates improved from 0.290 m to 1.318 m. The 8 m approach on the map went from about 23 s to 1.21 s. A side camera also revealed that the far end of this platform is closed by a wall. Verify the open lip separately.

To reproduce, start NetworkPlayer as the host. With the spawn camera unchanged, move right with D up the ramp. Stop at the rear wall, then move about 3 m with W across the upper platform. Use A to walk towards the exposed edge overlooking the starting area. Release movement as the arms rise, then back away with D. Repeat with the cube or run off and press Space just past the lip. For a downhill run, return to the ramp before heading back to spawn.

**PASS · two local macOS processes, UDP loopback.** Development build `build_e20b2ab02f6d` ran the above route with a temporary MoveRpc probe. The host and guest both measured 1.21 s on the ramp. At the rear wall the standing character kept arms down. At the exposed edge both windows showed about 1.40 m of hand separation and a 0.12 m hip dip. The host stopped 0.234 m from the edge and the guest saw 0.239 m. Neither recorded an airborne frame during the climb or descent. A separate side camera run captured the ascent, approach, reaction and retreat.

Release build `build_d4c4a23b1880` completed with zero errors and 345 warnings. The launcher in `Builds/NetworkPlayer/Edge-macOS` started two game processes. The adjacent `Edge.gif` shows the 25 fps side camera run from the Development build.

### Recovering balance after a strong impact · 2026-12-15

**PASS · 32/32 PlayMode in 32.23 s on Unity 6000.3.19f1.** Explicit compilation passed. The [movement fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) initially measured just 0.008 m and 0 m of alternating ankle height difference after a head-on sprint. With recovery enabled, the peaks were 0.175 and 0.130 m. The pelvis dropped 0.198 m and returned to rest. The lower ankle stayed within 0.027 m above its resting height during the sampled steps. Jumping straight out of contact, steering with a held prop, a walking bump, a wall hit and a missed pass all passed.

**PASS · two local macOS processes, UDP loopback.** In Development build `build_29bbfa48bc39`, a temporary probe cleared the cube by throwing and picking it up, then had the guest sprint into the host. The host and guest measured 0.129/0.099 m and 0.131/0.099 m of alternating ankle height difference on the standing character. The runner recoiled 0.195 m on the host and 0.110 m on the guest with sprint held. The brief motion is still smaller on the guest. The previous run measured 0.088 and 0.014 m. These are individual runs on one machine.

To reproduce, start two windows, create a run and join by IP. Have the host pick up the cube with E so the path is clear. Sprint straight at the host with Shift + W. Repeat at a walk, with both players sprinting towards each other and with Space immediately after contact. Try sprinting into a wall and steering away. Check that the carrier keeps the item and that the second step gives way to running or jumping.

Release build `build_aab36406df6a` completed with zero errors and 345 warnings. The launcher in `Builds/NetworkPlayer/Balance-macOS` started two game processes. The adjacent `Balance.gif` shows a separate two-player sprint recorded from a temporary side camera in the Development build at half speed.

### Player bumps and missed catches · 2026-12-15

**PASS · 29/29 PlayMode in 31.35 s on Unity 6000.3.19f1.** Explicit compilation passed. The [movement fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) measured 0.081 m of recoil and a 0.215 m step by the stationary partner with sprint held. Slow approach produced no push. Both runners recoiled in a head-on sprint. The carrier kept the prop, turned and released it. A missed throw moved the receiver 0.280 m, raised the left hand 0.792 m and lowered the hips 0.164 m. A prepared catch had zero displacement.

**PASS · two local macOS processes, UDP loopback, Development build `build_9904082586af`.** From the initial spawns, have the host pick up the cube with E and throw it with Enter while the guest waits. Compare with a fresh run where the guest presses E just before the throw. After a miss, the cube can block the path. Pick it up, turn slightly to the side and throw it clear. Face the partner and sprint into them with Shift + W.

A temporary probe sent the throw and sprint through GrabRpc and MoveRpc. The first sprint stopped at the cube. After clearing it, the guest and host measured 0.261 and 0.266 m of displacement on the throw, then 0.188 and 0.193 m of displacement for the standing player on contact. Both players' hands spread to about 1.38 m in both windows. The runner's brief backward travel with sprint held measured 0.088 m on the host and only 0.014 m on the guest. Check this at higher latency before changing interpolation.

The two-process `--player-prop` regression passed late join, catches in both directions, independent HUD values, throw and landing, contested pickup, guest disconnect and host recovery of the same item. Release build `build_14ed6f125272` had zero errors and 345 warnings. The launcher in `Builds/NetworkPlayer/Bump-macOS` started two game processes.

### Elastic motion and wall contact · 2026-12-15

**PASS · 24/24 PlayMode on Unity 6000.3.19f1, working tree.** At 20 ms per frame, a straight sprint into the fixture wall produced one rebound of 0.182 m while input stayed pressed. Hand separation peaked at 1.399 m and settled to 0.432 m. Walking and a glancing sprint both passed. The first hand-span check measured the same offscreen pose twice. Matching the network prefab's Always Animate setting made the fixture evaluate its skeleton.

**PASS · two macOS processes, UDP loopback.** Start a host and join a guest. From the host spawn with the initial camera, sprint straight back with Shift + S into the obstacle about 9.5 m away. Keep running for a second after contact. Watch the hands rise, the body recoil and the feet settle. Repeat at walking speed and at an angle.

A temporary probe sent the equivalent world direction (-1, 0) through the host's MoveRpc and sampled the host's position and hands in each process. Build `build_c5512246bc86` showed the pose on both peers, but 100 ms position smoothing hid the recoil on the guest. The rebuilt `build_ded5c5dd6523` used 25 ms on the player's root. Host and guest saw 0.210 m and 0.104 m of retreat, hand spans of 1.401 m and 1.399 m and final positions within 5 mm. This covers local timing. Check jitter on a higher-latency connection before settling the smoothing value.

Release build `build_a463dc5b6756` completed with zero errors and 345 warnings. The local launcher in `Builds/NetworkPlayer/Spring-macOS` started two game processes.

### Character movement · 2026-12-15

Unity 6000.3.19f1, working tree. At a 20 ms frame step, the [isolated controller checks](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) measured 1.971 m of forward travel after a sprint reversal on the initial controller. The updated controller travelled 0.630 m on reversal and 0.838 m after releasing sprint movement. At the wall, Animator Speed dropped from 7 to 0 and retreat over the first 0.15 s increased from zero to 0.302 m. Jump height went from 1.270 to 1.200 m. A press on approach to the floor produced a second jump after contact. Half-stick motion, grace after losing support and retained air momentum passed.

**PASS · 21/21 PlayMode, 30.10 s.** The [NetworkPlayer host](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) jumped through MoveRpc, entered Air and returned to Locomotion. The pelvis dipped 0.150 m and returned to its resting height. The suite also exercised pass, stamina, HUD, ragdoll recovery and wall contact. Both player prefabs resolved to the shared motion settings, animator and base-layer IK. Explicit compilation passed.

**PASS · two local macOS processes.** The [character runner](../../Tools/Tests/network_player.py) ran with `--characters` on Development build `build_77deec87a331`. Host and guest observed the guest's jump at 1.184 m and 1.103 m respectively. Each peer saw both walk and run clips. At rest the two reported positions agreed within 1 cm. Camera isolation, stamina, focus loss and host exit with a new run passed. Release build `build_dfc54d05c035` launched two processes via `Builds/NetworkPlayer/Motion-macOS/Два окна.app`. Both builds had zero errors and 345 shader warnings each.

For a feel check, create a run in NetworkPlayer. Sprint with Shift + W, reverse with S, release and repeat against a wall. Turn sharply during a run and watch the torso. Compare a standing Space jump to a running jump, release movement in the air and tap Space shortly before landing. Repeat while holding the prop. Check whether a teammate can read the turn and anticipate the throw.

### Host and HUD

In Unity, enter Play Mode in NetworkPlayer and click **Создать забег**. Use **WASD** with **Shift** to drain stamina, then stop to refill it. Open **F2** and use the satiety buttons to check the health and hunger bars. The scene tests exercise the real host, vitals and HUD. Two-window checks cover independent player input, camera and item replication. [Scene tests](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) · [Two-window playtest](#p12--testprop-and-playerhud-in-networkplayer)

**PASS · 14/14 PlayMode cases after the scene retirement.** Both NetworkPlayer cases passed. The host test starts a run with the scene's host button. The stamina test uses the move RPC and checks sprint, the switch to walk at exhaustion and full recovery on the HUD. The vitals test opens F2, uses both buttons and checks hunger, starvation, HP at zero and return of control. Two obsolete tests for the passive body in Prototype0 were removed. The prop and local ragdoll fixtures still run in temporary scenes.

All 5 genetics EditMode tests also passed. macOS build `build_919438e6dd1d` used the shared scene list with only NetworkPlayer and completed with zero errors and 345 shader warnings. A standalone server started from that build and bound UDP loopback port 7782.

## Inspect ragdoll wall contact by hand

In Unity, choose **SporeSlop → Playtest Ragdoll Near Wall**. In the **Game** tab, use **W** to approach the ragdoll, **E** to grab, **A** to press into the wall, then **W** along the green line and **A** at the corner. Press **E** again to release. **F** toggles the close-up and **T** toggles quarter speed. Stop Play Mode to return to the original scene. The playtest uses a runtime scene and a five-minute recovery timer so the ragdoll stays available during inspection.

## Sandbox evidence through 2026-12-01

Historical results from the sandbox handoff on Unity 6000.3.19f1. The latest reported suite result was **PASS, 12 cases** including three parameterized body-size cases. The earlier six- and nine-case runs below are snapshots from development. No new Editor or player run was performed for the 2026-12-03 documentation audit. [Test sources](../../Assets/_Project/Tests/PlayMode)

- The 12-test suite passed after sizing the pelvis collider in bone space and sharing the two hand contacts between physics and animation. Geometry tests cover 0.75× and 1.5× uniform scale, plus 40% wider hips and shoulders at the original height. The wall tests exercise the standard prefab against thin and thick walls.
- In Prototype0 a 0.8× rescuer carried a 1.2× character, then the scales were reversed. Both completed a 416° turn, dropped the character and recovered on the floor. For the larger rescuer the right wrist averaged 4 mm from the waist support and peaked at about 10 cm during the turn.
- Manual playtest in Prototype0 confirmed that the carried ragdoll stays with the rescuer during turns and gets up correctly after release.
- The nine-test PlayMode suite passed in Unity 6000.3.19f1. In Prototype0 the rescuer turned 729° with the passive copy. Peak wrist distances from the physical grip targets were 2.4 cm at the waist and 5.0 cm at the upper back. Releasing during the turn allowed the body to drop before get-up. A separate three-metre drop with an expired timer and a manual recovery request kept the pelvis dynamic down to 10 cm above the floor. A forced loss of reach also released both supports.
- `PlayerGrabSmokeTests.InteractHoldsReleasesAndPicksUpTheSameObject` uses a virtual gamepad and a temporary scene created by the test. It checks attachment to the hold point, kinematic and collider state, release back to a dynamic Rigidbody at rest, picking up the same prop again, and throwing it forward.
- `HeldRagdollRecoveryTests` checks manual get-up and timer expiry independently on a held Player prefab instance. Both paths preserve dynamic hips and locked controls during the hold, then restore control after release and get-up.
- `LocalPlayerInputTests` loaded the former Prototype0 scene and checked that only the first player responded to W, E and R. It triggered ragdoll on the passive copy through its Inspector command, approached it with W, grabbed and released it with E, and verified that the copy recovered with its input still disabled.
- Two wall tests now press into the wall, slide, turn and release on opposite sides. They cover normal release and interruption when the grab component is disabled. Two consecutive runs of the full six-test PlayMode suite passed in Unity 6000.3.19f1. The greatest measured wall overlap was 2.7 cm, the largest joint-anchor separation was 2.5 cm, and no collider center crossed the wall. The close-start manual wall route also cleared the corner and released, with a sampled peak overlap of 3.5 cm.
- Moving-rescuer playtest on flat ground with two Player prefab instances. Before the fix, the standing rescuer missed a prone target. With diagnostic reach enabled, the rescuer's controller hit the held hips, spine and limbs, moving only 0.12 m in 0.7 s. With the fix and the prefab's 0.85 m reach, the rescuer grabbed via Interact, walked 2.82 m in 0.7 s, turned 90° and walked another 1.87 m without side contacts. Releasing restored controller-to-bone collisions and the hips fell 1.06 m.
- Before the waist carry, a temporary wall test used two Player prefab instances, a 0.65 m thick wall and a 90° exterior turn. The 0.48 m pass met the test limits with a single-step forearm overlap of 0.11 m. The 0.36 m pass failed the sustained-overlap check. Both passes cleared the corner and released the body onto the floor. No bone center crossed through the wall.

## Local contested pickup · 2026-12-03

**PASS in both orders.** Two instances of the Player prefab detected the same TestProp in a temporary scene. The test called `PlayerGrab.Interact()` twice in one frame, once per player. Each case checked the holder on both players and the attachment of the original prop. [PlayMode test](../../Assets/_Project/Tests/PlayMode/ContestedPropPickupTests.cs)

| Call order | After both attempts | After release and the next detection update |
|---|---|---|
| A then B | A held the prop. B was empty-handed. | B picked up the same instance. A was empty-handed. |
| B then A | B held the prop. A was empty-handed. | A picked up the same instance. B was empty-handed. |

Run on macOS 27.2.1 in one Unity 6000.3.19f1 Editor, using the working tree at `ff25226` with local changes. The PlayMode assembly command above ran all 14 cases in 58.8 s. All passed, with zero skips, Console errors or warnings. To repeat just these two cases, run `ContestedPropPickupTests` in the Test Runner's PlayMode tab.

The later [network run](#p12--network-pickup-on-loopback) covers these transitions across processes.

## Sprint stamina in Prototype0 · 2026-12-03

**PASS** for `LocalPlayerInputTests.SprintExhaustsOnlyTheRunnerAndReturnsAfterRest` in Unity 6000.3.19f1. The test drives the existing Player with a virtual keyboard and checks the passive TestPlayerBody's reserve throughout. Holding a direction and Shift drained the runner's reserve to zero and selected walk speed. Keeping those keys held kept the reserve at zero. Releasing the direction while holding Shift restored the reserve to its maximum. The next movement used sprint speed and spent stamina again. The test shortens the drain and recovery times on the runner instance. [Current scene test](#networkplayer-scene-tests)

The test used the former Prototype0 scene. To check the prefab settings now, start a run in NetworkPlayer, hold a movement key and Left Shift on clear ground, then release the movement key to rest. A full reserve of 100 lasts about 6.7 seconds at 15 units per second and refills from empty in 4 seconds at 25 units per second once stationary. Tune those three values under **Player Movement → Sprint Stamina**.

The full PlayMode assembly passed 14/15 on the first run. The existing fast-turn carry test measured 0.354 m peak torso separation against a 0.350 m limit. The second run used the same code and limit, measured 0.345 m and passed all 15 cases. The stamina case passed both times. Explicit compilation and the final Editor Console check reported zero errors and warnings.

**HUD follow-up · PASS, 1/1 focused PlayMode case.** The same keyboard test also checked the bar against the runner's fraction during the sprint, zero width at exhaustion and full width after rest. The passive creature retained its full reserve. In the Prototype0 Game view the green bar was visible in the lower-left corner. The prefab stores the fill reference and the scene instance supplies the local player. [PlayerHUD](../../Assets/_Project/Prefabs/PlayerHUD.prefab)

## Satiety, HP and cheat controls in Prototype0 · 2026-12-03

The Player prefab's **Creature Vitals** component sets maximum HP, maximum satiety, the starting satiety fraction, **Hunger Per Second** and **Starvation Damage Per Second**. Defaults are 100 HP, 100 satiety, full starting satiety, 1 satiety spent per second and 5 HP lost per second while starving. Change the starting fraction on one scene instance to try a hungry creature beside a well-fed one.

Enter Play Mode in NetworkPlayer, create a run and watch the local Player's three labelled bars in the lower left. Press **F2**, then click **−25** or **+25** on the satiety row. While satiety is zero, the health bar shrinks. Adding satiety stops further damage at the current HP. The simulation continues while the panel is open. **F2** or **Escape** closes it and restores local controls.

The historical PlayMode case sent keyboard and mouse events to the scene. [Current scene test](#networkplayer-scene-tests) It covers naturally crossing zero satiety, starvation and feeding, upper and lower bounds, the two HUD fills, control restoration and the passive creature's independent state.

**PASS in Unity 6000.3.19f1.** The focused case passed and also passed in both full PlayMode runs. The first suite run finished 15/16: the existing thick-wall ragdoll carry test measured 0.0671 m penetration against a 0.0600 m limit. The second full run passed 16/16 with the same limit.

A separate Game view check opened the panel with F2 and clicked −25. The local player showed 71.2 satiety and the passive creature 96.2 at the same instant, both at 100 HP. The final focused run also verified that opening the panel hides its F2 hint and closing it restores the hint.

## Steam slice acceptance matrix

The 2026-12-03 audit was a source and documentation check. T08 has since been exercised on loopback. A case tagged **[P]** has a proposed expectation. Set its exact expected result once the team has made that choice. Pure rules can run in EditMode, gameplay transitions in PlayMode. Use separate processes for replication and the target Steam build for platform acceptance. [Requirements](SPEC.md) · [Task order](Roadmap.md)

| Case | Requirement | Where and what to verify | Status |
|---|---|---|---|
| T01 | R03, R06 | Pure inheritance. Exercise all valid parent pairs with repeatable seeds and validate resulting alleles. [P] For AA/Aa/aa check forced outcomes and distributions over many trials. | NOT RUN |
| T02 | R03, R06 | Pure inheritance. An unexpressed recessive allele is passed on and manifests in an offspring. | NOT RUN |
| T03 | R03, R07 | Rules and in-world pickup. Mutate the intended creature once. [P] For a single-allele mutation, exactly the selected allele changes. | NOT RUN |
| T04 | R04, R05 | Recalculate the same phenotype twice and in different configuration order. Check stable slots, flags and modifiers. Apply the agreed slot conflict rule. | NOT RUN |
| T05 | R05, R11 | Change maximum HP and stamina and verify current values stay in range. [P] Check the agreed response to a higher maximum. | NOT RUN |
| T06 | R03, R08 | [P] If conception freezes the parental genotypes, mutate a parent afterwards and verify the offspring retains the original result. | NOT RUN |
| T07 | R07–R10, R12, R13 | Repeat mutation use, reproduction, death and deposit requests at the game authority. Each valid operation applies once. | NOT RUN |
| T08 | R12 | Two participants attempt to pick up the same prop simultaneously. Verify both processes report one item ID and one holder. After a normal release, the other player can pick up that ID. Repeat with a remote client holding the item and a second client observing. Disconnect the holder while the host stays. The host and remaining client must see exactly one free item with the original ID. Have the remaining client pick it up and verify both processes agree on its ID and new holder. | [Two remote contenders](#p12--network-pickup-on-loopback) · [Prototype0 prop in NetworkPlayer](#p12--testprop-and-playerhud-in-networkplayer) |
| T09 | R09, R10 | Kill two creatures together. Check distinct creature IDs, single use of each offspring and preservation of surviving players. [P] Expected allocation on shortage depends on the selected rule. | NOT RUN |
| T10 | R09, R13 | Exhaust available offspring and kill one creature. [P] Verify the agreed fallback, population cost and permitted starting genotype. | NOT RUN |
| T11 | R08 | Test incompatible partners, refusal and leaving the nest before consent. No valid conception in those cases. Exercise any agreed request expiry. | NOT RUN |
| T12 | R08, R10 | [P] Exercise parent death or disconnect before and after consent, loss of a reserved slot and full capacity under the accepted pregnancy and capacity rules. | NOT RUN |
| T13 | R09, R13 | Exhaust population as deaths or births are pending. One loss outcome reaches all players, with no later birth or respawn. | NOT RUN |
| T14 | R01, R04, R06–R08 | Inspect data actually received by another client, public logs, lobby metadata and UI. Hidden alleles stay private while expressed appearance agrees. [P] Test pre-start sex selection and in-run compatibility separately under the approved visibility rule. | NOT RUN |
| T15 | R01, R02 | Real Steam accounts in the target build. Private lobby, invitation/join, roster, readiness, host starts one map, four independently controlled characters, shared state. Try a late join and disconnect a client. Exercise host loss and verify that each player's saved progress carries over when another participant hosts a fresh world. [Procedure](#host-exit-and-local-player-progress) | NOT RUN |
| T16 | R01, R12 | Introduce and record measured RTT and packet loss. Example diagnostic conditions are 100–150 ms RTT and 1–2% loss. Move, interact concurrently, drop and deposit. Verify convergence with one item and one credit. | NOT RUN |
| T17 | R01–R14 | Play for 30–60 minutes on four separate Steam accounts. Traverse both biomes, use the nest, mutate, reproduce and rebirth across several generations. Trace a harmful allele to its visible effect. Record players' interpretation and choices separately. | NOT RUN |
| T18 | R03–R05, R07, R14 | Designer adds a gene and an evolugen using supported effects and edits biome spawn rules. Artist attaches a cosmetic using the shared rig contract. Verify the resulting behavior in play without editing gameplay code. | NOT RUN |

### Host exit and local player progress

For T15, record different personal progress for two players and change a shared object during the run. Exercise both a normal host exit and abrupt host loss. The remaining players return to the menu with a reason and the run ends. Have a former client restart the game and host a fresh session. The world starts in its initial state and both players see their own previously saved progress. [ADR-018](../../Decisions.md#adr-018--local-player-progress-and-fresh-runs)

**NetworkPickup loopback check passed on 2026-12-04.** Build `build_4859740736b6` ran three macOS Development Players. The HUD shows **First pickup** at the menu and during play. A successful E pickup writes an empty marker at `Application.persistentDataPath/NetworkPickup/first-pickup.unlock`. Its presence records the unlock. Each test process used its own temporary directory via `SPORESLOP_PICKUP_PROFILE_DIR`, an Editor and Development Player override. Relaunching each process reused its directory.

| Transition | Observed result |
|---|---|
| Before host loss | The playing host picked up and released the item. Client A then picked it up. B tried to take the held item and received `AlreadyHeld`. Only the host and A showed the unlock and had the marker on disk. |
| Abrupt host exit | The runner killed the host while A still held the item. Both clients returned to the menu with a host disconnect message and zero items. The runner terminated the clients and relaunched all three processes. Their HUDs showed their own saved states before they connected. |
| B hosts the next run | B started alone with one free item at the original pad `(0, 0.21, 0)`. The original host and A joined. All three had different NGO client IDs from the first run, agreed on the fresh item and retained their individual unlock states. Quitting B normally returned the other two players to the menu. |

Use the `--profiles` command in the [local build procedure](#p12--network-pickup-on-loopback) to repeat this check. Steam-account acceptance remains pending. [Profile scenario](../../Tools/Tests/pickup_profiles.py)

The build succeeded with 345 shader warnings and zero errors. The sandbox PlayMode suite passed 16/16 on repeat (62.87 s). The first run passed 15/16. The ragdoll wall test measured 0.0671 m of penetration against its 0.0600 m limit.

## P0.4 — local NGO probe

Open [SteamConnectivitySpike](../../Assets/_Project/Scenes/SteamConnectivitySpike.unity) and enter Play Mode. For a second process, build a standalone Player with only this scene in its scene list. Leave the shared scene list on NetworkPlayer. Both processes must run on the same machine and port 7777 must be free.

1. Select **Host locally** in one process and **Join local host** in the other. Compare the object ID and initial count of zero.
2. Select **Request +1** first on the client and then on the host. Check that the same object shows 1 and then 2 on both peers.
3. Use **Leave session** on the client. The host should show one participant and keep the counter at 2. Join again and confirm that the client reads 2.
4. Quit the host process. After the transport disconnects, the client should show the reason and allow joining again. Restart the host and verify both peers show one fresh counter at zero.

The probe uses Unity `6000.3.19f1`, [NGO `2.13.1`](../../Packages/manifest.json) and [Unity Transport `2.7.3`](../../Packages/packages-lock.json) on loopback. `SteamSpikeCounter` is a registered prefab with one server-write `NetworkVariable<int>`. Both processes start with the scene loaded locally. The Windows build, Steam lobby, transport and host-triggered map loading are covered by the plan below.

**2026-12-03 · local pass on one Mac.** Development build `build_799cd362af94` used only SteamConnectivitySpike. The CLI invoked the scene buttons and read the confirmed state from separate Player processes. The available CLI had no NGO audit command. The scene's transport reference, prefab list, prefab hash and UI references were checked in the saved assets.

| Run | Observed result |
|---|---|
| Host and one client | The host saw client 1 at 1–2 ms RTT. Both saw one object with ID 1. A client request and a host request advanced both copies from 0 to 1 to 2. |
| Client exit and host loss | Client exit left one participant and the counter at 2. A new local client connection read 2. After the host process was killed and the transport timed out, the client showed “Connection to host lost.” A new session had two participants and one counter at zero. |
| Host and three clients | Clients 1, 2 and 3 each incremented once. All four processes read ID 1 and values 1, 2 and 3 in order. A fifth process was refused with “The session is full.” |

Three early attempts stopped in the diagnostic harness before exercising replication. The CLI needed the app bundle path, the runtime eval needed reflection to read NGO types, and the CLI result was nested under `data.result`. The first full run exposed a transport-specific timeout string on host loss. The final build showed the message recorded above.

## P1.1 — two animated players on the Prototype0 map

Open **Два окна.app** in `Builds/NetworkPlayer/macOS`. In one window click **Создать забег**. In the other click **Подключиться по IP**, keeping the prefilled `127.0.0.1` for one Mac. On a LAN enter the host's address instead. Each player starts facing another spawn station. Use WASD to walk, the mouse to look, Shift to sprint and Space to jump. Esc releases the pointer so you can switch windows. Click the scene to recapture it. [Scene](../../Assets/_Project/Scenes/NetworkPlayer.unity) · [Player variant](../../Assets/_Project/Prefabs/NetworkPlayer.prefab)

**PASS · 2026-12-04.** Two windowed macOS Development Players (`build_fa840ce2eec3`) joined through the same buttons as the release build (`build_9ea5d139ea04`). Both started on the authored map at y = 1.08 m. The CharacterController ran on the host for both characters. Each process enabled one local input and bound its camera to its own player's CameraTarget. Both characters were visible from both initial cameras.

The runner focused each window in turn, injected mouse look and pressed a movement key. The guest camera turned from 270° to 303° and the host camera from 90° to 123° on their respective turns. The observing camera kept its heading. Both peers played the actual Walking.fbx clip and agreed on the moving model's final position within 5 cm and facing within 2°. The other character stayed at its previous position. Both peers also observed the guest’s jump and the host’s run clip. Releasing the pointer with Esc paused local movement, a click recaptured it, and changing window focus stopped the old window’s movement. After host exit, the former guest hosted a fresh run and acquired its new local camera target. The first implementation exposed missing scene collider overrides on the map. The final scene includes Prototype0's ground, obstacle and wall colliders.

Both macOS builds completed with zero errors and 353 shader warnings. The isolated batchmode Editor passed 13 of 16 sandbox PlayMode cases on the final source and on the pre-change baseline. The same three assertions failed in both runs. The failures cover hand separation on fast turns, wall penetration while carrying, and a stamina HUD fill of 0.999999642 against an exact 1.0 expectation. The separate gameplay processes above ran as ordinary windowed Players.

To repeat the two-process check, use the [diagnostic build procedure](#p12--network-pickup-on-loopback) with `Assets/_Project/Scenes/NetworkPlayer.unity` as the sole scene and `NetworkPlayer.app` as the output. Run `python3 Tools/Tests/pickup_contention.py /tmp/NetworkPlayer.app --characters` from the repository root. The test brings each game window to the foreground. Networked prop interaction and a four-player run have separate acceptance checks. [Process test](../../Tools/Tests/network_player.py)

## P1.2 — TestProp and PlayerHUD in NetworkPlayer

### Early catch · 2026-12-15

**PASS · Unity 6000.3.19f1, working tree, two macOS processes on one machine.** Both full PlayMode runs passed 16/16 (29.05 s and 30.84 s). The temporary fixture throws the same prop both ways and disables the final holder. The scene case starts the host, checks the empty ready pose, a stationary prop, timeout, catch and rethrow. Compilation reported zero warnings or errors.

The [two-window runner](../../Tools/Tests/network_player_prop.py) used Development build `build_6e4c57e5202d` over UDP loopback. The receiving window pressed E. The sender watched for the replicated arm pose and issued the throw RPC. Both processes agreed on item 2 and its holder after each pass. Late join, independent satiety, normal drop, throw to the ground, contested pickup and guest disconnect with host recovery also passed. The build had 345 warnings including compute shader warnings and zero errors. The test used normal local timing. Human reaction time, higher latency and four-player Steam play still need playtesting.

**Try a pass.** The macOS release build `build_c2747438c9c8` completed with 345 shader warnings and zero errors. The local launcher in `Builds/NetworkPlayer/Pass-macOS` started two game processes. Create a run in one window and join by IP in the second. Keep the two starting positions. The host picks up the cube with E. The guest taps E just as the host throws with left click or Enter. Watch for raised arms and the cube arriving in the guest's hands. Reverse roles. Skip the catch once and pick up the cube where it lands. Use separate machines on LAN for independent input focus.

### Previous run

**PASS · 2026-12-04.** Two windowed macOS players ran the NetworkPlayer scene with the Prototype0 Player, its authored grab reach and throw speed of 5 m/s, a TestProp variant and one PlayerHUD per window. The development build was `build_2ebe6d569ca2` and the Finder build was `build_e75590d97cb8`. Both builds completed with zero errors and 345 shader warnings. Opening the Finder launcher started two distinct windowed release processes.

1. Open **Два окна.app** in `Builds/NetworkPlayer/macOS`. Create a run in one window and join `127.0.0.1` in the other. The prop starts within reach directly in front of the host.
2. Stand close and face the cube. **E** picks it up or sets it down. **Left click** or **Enter** throws along the character's facing. Press **Esc** to release the pointer, switch to the other window, walk to the landing spot and press **E** there.
3. Check the three bars at lower left. Sprint in one window, or use **F2** and the satiety buttons. The other player has their own reserves.

| Cross-process check | Observed result |
|---|---|
| Join during carry | The guest saw item 2 at the host's HoldPoint on arrival. Both windows showed the host’s holding animation, and the guest's throw input left the host's grip intact. |
| Drop, throw and recover | The host dropped and picked up the item, then threw it with Enter. Both processes recorded intermediate flight positions. The host reported a settled centre of (1.000, 0.300, 0.002) m and the guest (1.000, 0.305, 0.001) m. The guest walked up with WASD, took item 2 there and released it with E. |
| Concurrent pickup | Both server-side players detected that same free prop. The runner queued the guest's RPC while the host was suspended, then resumed the host with its own pickup pending. Both processes saw item 2 held exclusively by player 0. An earlier run resolved in favour of player 1. |
| Holder exit | After the holding guest quit, the host saw one free item 2 settle at (1.13, 0.30, 0.00) m and picked it up. An initial run timed out during disconnect when the network prop was parented under the departing player. The network Player now keeps the prop at the scene root as it follows HoldPoint. |
| PlayerHUD | Each HUD referenced its local creature. Both F2 satiety buttons affected the guest's own reserve. Sprint depleted only the runner’s stamina bar. Host exit hid the guest's HUD and creating a fresh run bound it to the new local player. |

The sandbox suite passed 14/16 on the final source, including the prop, contested pickup, vitals and stamina HUD tests. The two previously failing ragdoll tests measured 0.435 m hand separation during a fast turn and 0.067 m wall penetration against limits of 0.35 m and 0.06 m. The initial P1.2 suite also reproduced the previous nearly-full stamina bar failure. The HUD now renders a full reserve at the full anchor. One character-runner attempt timed out acquiring the first window before gameplay. Retrying window activation passed the movement and HUD checks.

For repeatable process checks, use the diagnostic build instructions below with NetworkPlayer as the only scene. Run `python3 Tools/Tests/pickup_contention.py /tmp/NetworkPlayer.app --player-prop` for the item and F2 controls, and `--characters` for movement, stamina and HUD rebinding. Four players and Steam remain separate acceptance runs. [Prop runner](../../Tools/Tests/network_player_prop.py) · [Character runner](../../Tools/Tests/network_player.py)

## P1.2 — network pickup on loopback

**T08 passed locally on 2026-12-04.** Build `build_948330e59b9b` used the working tree at `ff25226`, Unity 6000.3.19f1, NGO 2.13.1 and Unity Transport 2.7.3. Three standalone macOS 27.2.1 processes ran on one machine over UDP loopback, port 7781. Each client had a stationary player within reach. Steam, artificial latency and packet loss were outside this run. The final build reported zero errors and warnings. The existing sandbox PlayMode assembly also passed all 16 cases (63.98 s).

The runner waited until all peers saw one free item, paused only the server process, invoked the same interaction as **E** on both remote clients and confirmed both replicas still showed the item free. It resumed the server and read each caller's reply, item count, ID, holder and world position. Either contender can win.

| Authority | Observed on the final build |
|---|---|
| Separate server, two remote clients | The server reported `IsClient = false` and zero local players. All three saw item 1 held by client 2. Client 2 received `PickedUp` and client 1 received `AlreadyHeld`. After release, client 1 took item 1. When client 1 exited, the server and client 2 saw one free item 1 on the pad. Client 2 picked it up again. |
| Playing host, two remote clients | All three saw item 2 held by client 2. Normal release, pickup by client 1, holder exit and pickup by the survivor preserved item 2. After another release, the host picked it up as client 0 and the remaining remote client also reported holder 0. |

For a playing host and a client use the [LAN menu](#lan-menu-and-two-window-playtest). For a separate server, build [NetworkPickup](../../Assets/_Project/Scenes/NetworkPickup.unity) as the only scene. Launch one executable with `-batchmode -nographics -pickupServer` and two copies with `-pickupClient`. WASD moves the capsule, E picks up or releases, and left-click or Enter throws. The HUD identifies the local player, item and current holder.

To reproduce the synchronized race, use the [process test](../../Tools/Tests/pickup_contention.py) on a Mac with Python 3.9+, APFS and the Unity CLI. With the Editor open at this checkout, run the following from the repository root. Wait for the build to report `Succeeded` before starting the process test. Only the diagnostic Development Player needs Runtime Pipeline.

```sh
unity command settings.runtime_pipeline set --settings '{"enable-in-development-builds":true}' --confirm true --project-path "$PWD"
unity recompile --project-path "$PWD"
unity command build run --target StandaloneOSX --scenes '["Assets/_Project/Scenes/NetworkPickup.unity"]' \
  --output-path /tmp/NetworkPickup.app --options '["Development"]' --confirm true --project-path "$PWD"
unity command build status --project-path "$PWD"
unity command settings.runtime_pipeline set --settings '{"enable-in-development-builds":false}' --confirm true --project-path "$PWD"
unity recompile --project-path "$PWD"
python3 Tools/Tests/pickup_contention.py /tmp/NetworkPickup.app
python3 Tools/Tests/pickup_contention.py /tmp/NetworkPickup.app --host
python3 Tools/Tests/pickup_contention.py /tmp/NetworkPickup.app --movement
python3 Tools/Tests/pickup_contention.py /tmp/NetworkPickup.app --profiles
python3 Tools/Tests/pickup_contention.py /tmp/NetworkPickup.app --throw
```

### Moving pickup and delayed input

**PASS · 2026-12-04.** Build `build_a2021ae162a2` used the same Mac, Unity and package versions as the T08 run above. The scene has an 8 m square platform, a walk speed of 3 m/s and a pickup radius of 2 m. The final build reported zero warnings and errors.

The `--movement` run launched one server with no local player and two remote clients. It injected keyboard events through the Input System. To hold a live pickup request in transit, the runner queued only the first client's outgoing UDP packets. The server continued to receive updates from the other client and simulate the last walking direction. The first client continued to receive player poses. The runner temporarily set the server physics clock to quarter speed for distance sampling, then restored normal speed for the second player's pickup. [Process test](../../Tools/Tests/pickup_movement.py)

| Case | Observed on the final build |
|---|---|
| E pressed in reach, delivered outside | The first sample after E showed 1.21 m on the server and 1.11 m on the requesting client. Before releasing the packets, the server measured 2.76 m. The sender then received `OutOfReach`. All three still saw one free item 1 at its original pad. |
| Return and pick up while walking | Client 1 turned back, pressed E in reach and received `PickedUp`. The item moved another 1.56–1.57 m across the three replicas at the carry offset. The observing player stayed still. Release restored the original item and pad pose. |
| Second client, normal speed | On the direct connection, client 2 walked across the pad and pressed E. Both clients and the server saw item 1 held by client 2. |

Both earlier contention runs also passed with the moving-player prefab, including normal release, holder disconnect and pickup by the survivor. An initial run exposed an NGO parent callback that placed the free item below its authored spawn. The final run checked the spawn against the scene's item marker. The delayed-input case exercises the order of movement and pickup. T16's measured RTT and packet-loss scenarios remain open.

The sandbox PlayMode assembly passed 16/16 on repeat (64.50 s). On the preceding run, 15/16 passed. In `FastTurnsKeepTheBodyWithinTheRescuersHands`, the maximum torso-to-hold-point distance measured 0.3524 m against a 0.3500 m limit.

### Throw and pickup at the landing position

**PASS · 2026-12-04.** Build `build_a75c17223f2e` compiled with zero warnings and errors. The `--throw` run used three standalone macOS Players on one machine over UDP loopback at normal simulation speed. The server had zero local players. The runner used E, Enter and movement keys, and sampled the rendered item's transform on each client. [Throw scenario](../../Tools/Tests/pickup_throw.py)

| Action | Observed on the separate server and two clients |
|---|---|
| Client 1 picks up item 1, then client 2 tries to throw it | All three agreed on the hand position. The server denied client 2's throw with `NotHolder`. |
| Client 1 throws | Both clients observed the arc. The item's center reached 1.24 m on the server and 1.20 m on both clients. Only the server ran a dynamic Rigidbody. Client 2's pickup request during flight received `StillMoving`. |
| The item comes to rest | All three reported one free item 1 at `(2.11, 0.21, 0.00)` m. Client 2 tried E from the opposite edge and received `OutOfReach`. |
| Client 2 walks within reach of the landing, outside reach of the original pad, and presses E | All three reported item 1 held by client 2 at the same hand position. A subsequent throw over the edge returned the same free item to the pad on all three. |

The same throw and pickup passed with a playing host and two remote clients. The contention tests passed on both topologies, including normal release, holder disconnect and pickup by the survivor. The moving-pickup and delayed-input checks also passed. The profile test preserved individual unlocks across host loss and a restart into a fresh world. T16 remains open for measured latency and packet loss.

The separate Prototype0 PlayMode suite passed 15/16 on the first run and 14/16 on repeat. Both runs measured 0.0671 m of wall penetration against the 0.0600 m limit in `CarryIntoWallSlideAndRoundCorner`. The repeat also measured 0.4105 m against the 0.3500 m limit in `FastTurnsKeepTheBodyWithinTheRescuersHands`.

### LAN menu and two-window playtest

1. On one Mac, open **Два окна.app** next to **NetworkPickup.app** in Finder. This launches two windowed copies of the game. With two computers on the same LAN, open the game once on each. On Windows, extract the entire x64 ZIP before opening **NetworkPickup.exe**.
2. In the first window click **Создать забег**. The host HUD displays the IPv4 addresses of its active adapters. For two computers, use the host's address on their shared Wi-Fi or Ethernet network. On one Mac use **127.0.0.1** or the host's LAN address.
3. Enter that address in the second window and click **Подключиться по IP**. If the OS prompts, allow local network access. The playing host listens on UDP 7781. An invalid IPv4 or an unsuccessful connection leaves the client able to correct the address and retry.
4. In the first window press E and then Enter. Compare where the item stops in both windows. Approach the landing in the second window and press E. Both HUDs should identify the same item and its new holder. Switch windows by clicking their title bars.

**2026-12-04.** Two macOS Player processes on one Mac passed this sequence through the machine's non-loopback Wi-Fi IPv4 using the uGUI buttons and input field. The runner first exercised invalid input and a valid address with no host, then retried. Item 2 landed at `(2.11, 0.21, 0.00)` on both peers. The client became holder 1. After host exit it could start a fresh world from the menu. The Finder launcher also started two ordinary windowed release Players. A two-device run remains pending. The separate-server throw and local profile restart scenarios also passed. The sandbox PlayMode assembly passed 15/16. In `FastTurnsKeepTheBodyWithinTheRescuersHands`, separation reached 0.3664 m against the existing 0.3500 m limit.

**Manual playtest.** The playtester confirmed that the NetworkPickup scenario worked on their Mac. The scene uses the test capsules and the network pickup item. The later NetworkPlayer run tested the animated player and the authored prop physics. [NetworkPlayer result](#p12--testprop-and-playerhud-in-networkplayer)

Unity 6000.3.19f1 built release Players for universal macOS (`build_a11353d4c4b0`) and Windows x64 Mono (`build_f5f19ba28f66`) with NetworkPickup as the sole scene. Both builds completed with zero errors. The reports recorded 345 warnings on macOS and 485 on Windows. The Windows executable was cross-built on macOS. Gameplay on Windows remains unverified.

To repeat the automated menu scenario, run the diagnostic process test with `--lan-ip <this-machine’s-LAN-IPv4>`. The existing H/J shortcuts remain available outside the text field. For a fresh macOS distribution, compile the AppleScript as an application named **Два окна.app** in Script Editor and place it beside the release game. [Menu scenario](../../Tools/Tests/pickup_lan.py) · [Finder launcher source](../../Tools/Tests/OpenTwoPickupWindows.applescript)

## P0.4 — Windows x64 Steam test plan

**Status: NOT RUN.** The team approved the configuration in [ADR-015](../../Decisions.md#adr-015--windows-x64-steam-connectivity-spike). Access to a Steam AppID, entitled accounts and Windows playtest devices is unconfirmed. The LAN fixture has a Windows x64 build. Two accounts on two machines are sufficient to start the connection check. The four-seat check needs four distinct signed-in accounts. Use separate networks where available.

| Step | Procedure | Pass criterion |
|---|---|---|
| 1 · Build and launch | Use a separate test scene with a private lobby and one shared object, such as a counter initially set to zero. Build on Unity `6000.3.19f1` with the approved versions. Check the Windows x64 Steam native library in the build. Launch the same build through Steam on each test machine. | Steam initializes under the intended AppID on each account. Record the build ID or revision, build profile, package versions and the steps that produced the build. |
| 2 · Two accounts | Host creates a private lobby and invites the client. Across two attempts, accept once with the game running and once with it closed. Both ready up and the host loads the test map. Client requests one increment, then host requests another. | Both reach the same map through the Steam invite. Without entering an IP address or SteamID, both see the same object ID and counter sequence 0 → 1 → 2. |
| 3 · Four accounts | Start a fresh lobby for one host and three remote clients. Check the roster and readiness. Load the map, then have each remote client request one increment in turn. | Four unique participants and three remote connections. All four see the same object ID and sequence 0 → 1 → 2 → 3. Record transport, observed RTT and network conditions. |
| 4 · Session lifecycle | Observe an ordinary client exit. In a separate run, terminate the host process. Have one of the former clients host a fresh session and invite the group. | The departed client leaves the active roster. On host loss, surviving clients return to the menu with a reason. The new session contains its current participants and one object at zero. |

Record a result for each step. A failure report should identify the last successful transition (Steam initialization, lobby, game connection, map load or replication). P0.4 supplies partial evidence for T15. Independent character control, concurrent pickup and the T16 latency/loss run belong to P1. T08 covers the accepted held-item rule in P1. The consequences for the departing creature and shared population remain open in the [SPEC](SPEC.md).

## PC build and run record

The shared [build settings](../../ProjectSettings/EditorBuildSettings.asset) enable NetworkPlayer. The Windows x64 LAN fixture is recorded above. A build recipe for the Steam configuration and a Steam run record are pending. Record the scene/profile, Steam initialization prerequisites and the host/join steps actually used. Local multi-process runs can supply intermediate evidence. T15 and T17 require real accounts and the target build.

For each run, record the date, case IDs, build or source revision and local changes, OS, Unity/package versions, participant and machine counts, transport, network conditions, observed outcome and PASS/FAIL/NOT RUN. Link available evidence or give the specific blocker. Capture only the data needed to check privacy, without publishing private alleles or account credentials.
