# Prototype testing

## Sneeze and spring tail

**2026-12-23 · Unity 6000.3.19f1, Windows.** The isolated batch Editor recompiled the current project and passed 209/209 PlayMode and 38/38 EditMode cases. A separate Direct3D run captured the [PlyukhDebug pass](Art/ActiveMutations/PlyukhPass.mp4) from the scene. The capture uses a moving review camera and slows the release and launch to half speed. The clip is silent.

- [GenotypeTests](../../Assets/_Project/Tests/EditMode/GenotypeTests.cs) enumerates all 16 parental copy choices for two binary traits. With one different mutation per parent the four outcomes occur equally often. A second grant cannot produce a second copy. Two active copies pass one to every child. Version 3 bodies get two neutral pairs on load. New snapshots missing either gene are rejected.
- [PlaytestSceneTests](../../Assets/_Project/Tests/PlayMode/PlaytestSceneTests.cs) drives E, V, E and C with the lab cube. Holding protects the item, a drop triggers a bounce, and the sneeze preserves upward velocity. A wall blocks wind, cooldown blocks immediate repetition, and ragdoll cancels an open spring. In NetworkPlayer the fresh host uses F2, conceives with a second spawned body, selects an egg and hatches with both actions. This test fixes the selected copies to exercise a definite outcome. It checks the owner's F2 counts and uses both keys on the child.
- [NetworkPlayerSceneTests](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) checks independent action mounts on all five skins, the archived fin, denial of F2 grants in a saved run and a deliberate assisted jump. The initial jump fixture placed the helper before its spawn reset. Placing it after Start exercised the real support area. The measured peak must be 1.31–1.52 m on the standard jumper.

Still to verify with two human players on separate connections — guest timing, remote effects, whether the spring reads at a distance and who takes the next pass. Follow the [trial](ActiveMutations.md) in matching builds.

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

## Recovery on steps and slopes

**2026-12-23 · Unity 6000.3.19f1 on Windows.** [Watch eight rises at half speed](Art/PlyukhTerrainRise.mp4) · [PlayerRagdoll](../../Assets/_Project/Scripts/Player/PlayerRagdoll.cs) · [Checks](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs). The first seven seconds show the stairs. Read clockwise from top left for back, enlarged Longsnout, side and crosswise. The second seven seconds show prone, back, downhill and Stout on its side.

**Diagnosis.** Two earlier runs measured +23.8 and +24.1 cm against the +22 cm limit during the transition from physics to animation on level ground. The root followed the lowest point of the blended skeleton. A fingertip sweeping below the floor could lift the pelvis. On an incline a downhill foot was compared with the height of the tread under the pelvis. The original controller passed 17 of 27 diagnostic drops. Peak root displacement on a 30° side fall was +38.1 cm. On the stairs the enlarged Longsnout muzzle reached 20.7 cm below the upper surface at its deepest sampled vertex. A crosswise landing moved the character another 12.7 cm as the controller came back on.

**Fix.** Seat the unblended clip, tilt it to the incline or nearby treads, then blend from the captured world pose. Clear each limb locally and leave room for the standing capsule beside the riser. Sweep the rounded head bounds when several surfaces meet. Review of the first corrected footage exposed a gap under the enlarged head and knee penetration on long legs. The final display pose distributes the lift up the spine and keeps the knees, hands and feet on the common rig's contacts during the push.

**Repeat.** Run the PlayMode filter `TerrainRise`. Fifteen permanent cases use four 1 m treads with 25 cm rises matching PlyukhDebug, a 17° incline and a steeper 30° incline. These are isolated fixtures. The 17° and stair groups cover prone, back, side, across, downhill, enlarged Longsnout and Stout. The extra 30° case starts on the side. Check recovery direction against the actual settled chest, upper and lower height bounds, head vertices against the surface at each vertex, neck continuity, displayed limb contacts, grounded control and a subsequent walk. Keep the existing flat ground and held-body tests.

**Verification.** Recompiled, then passed all 205 PlayMode cases in 162.87 s with zero Console errors or warnings. The original ground transition kept its −16 to +22 cm bounds. All 15 terrain cases, the held-body recovery suite and the actual PlyukhDebug stair and ramp traversal tests passed. In the 27-drop diagnostic rerun the largest upward root offset was 5.2 cm. In the final stair recording Longsnout's lowest sampled head vertex cleared the surface by 0.7 cm. Crosswise capsule travel in the first 0.25 s after handoff rounded to 0.000 m. Control returned in about 2.3 s. EditMode passed 36/36 in 1.74 s, with the expected temporary profile warning from [GenotypeTests](../../Assets/_Project/Tests/EditMode/GenotypeTests.cs). The Editor returned to PlyukhDebug with no unsaved changes. Verified the 350-frame, 14 s video and decoded six frames. Recovery was tested locally. Irregular rocks, a moving support and a separate guest were outside this run.

## Ledge rescue disabled

**2026-12-23 · [ADR-021](../../Decisions.md#adr-021--one-press-teammate-rescue-after-a-ledge-impact).** The live defaults in [Player](../../Assets/_Project/Prefabs/Player.prefab), NetworkPlayer and PlyukhDebug have `LedgeRescue.enabled` set to false. The saved grip and pull parameters are unchanged. Earlier rescue recordings and test instructions describe the retained experiment.

1. Sprint into a partner at the shore. Both remain in the free phase. A shove can still stagger a player. Crossing the edge leads to a normal fall. The old slip timer cannot force a cargo release.
2. Check that E still picks up, drops and catches. F1 omits the rescue action and F2 shows only satiety controls. Approaching a mutation source should still show its shared HUD hint.
3. The two `LedgeRescueOff` PlayMode tests cover the original shove with cargo, a walk off the lip to a lower floor, a network host near an experimental hanging target, the absence of an offer, Interact and the disabled weight command. Older rescue and rescue camera tests enable the component only on temporary actors. The [latency harness](../../Tools/Tests/network_latency.py) expects a bump without a grip in the default configuration.

**Verification · Unity 6000.3.19f1 on Windows.** Recompiled and passed both `LedgeRescueOff` tests in 3.66 s. The first full PlayMode run passed 189/190 in 159.8 s. `GroundedRecoveryKeepsTheFallenPoseAndReturnsControlAfterThePush` measured a root height of +0.238 m on flat ground against a +0.22 m upper bound. It passed alone in 1.55 s and the full rerun passed 190/190 in 165.42 s without any code or tolerance changes. The Editor returned to PlyukhDebug with no unsaved scene changes, Console errors or warnings. The component was off on both prefabs and the scene instance, with no overrides and the original 2.5 s grip. The network host ran in PlayMode. Checked Python syntax and the latency harness assertions with five synthetic traces. The separate macOS host and guest were not run.

## Braking, turns, landings and throws

**2026-12-23 · Unity 6000.3.19f1 on Windows.** [Watch with chapter controls](PlyukhStride.html#weight) · [MP4](Art/PlyukhWeight.mp4) · [In-game checklist](Movement.md#последний-шаг-и-бросок) · [CharacterMovementTests](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs)

The two recordings show the same Player prefab and soft-plyukh form on a striped floor. A temporary PlayMode fixture sampled 620 steps at 60 Hz per take, recording every other frame from the side and rear. Sprint at 0, release at 40, sprint again at 82, reverse at 124 and 169, jump at 215, release at 276, jump in place at 310, lift the 4 kg box at 375, sprint at 404, throw at 448 and release at 474. The last shot starts with a separate 2.5 m drop at 532. The film cuts the reset between the two shots. The root position, facing, displayed speed and ground state matched through step 447. Vertical position, facing and ground state matched through all 620 samples.

| Measured on Plyukh | Before | After |
| --- | ---: | ---: |
| Sprint stopping distance | 90.7 cm | 90.7 cm |
| Travel before reversing direction | 70 cm | 70 cm |
| Hip height in the turn at step 142 | 94.5 cm | 89.2 cm |
| Minimum trailing ankle height above the lead ankle at steps 257–261 | 0 cm | 16.2 cm |
| Lead ankle drift along the ground between steps 257 and 261 | 4.0 cm | 1.8 cm |
| Minimum hip height on the standing landing | 86.1 cm | 86.1 cm |
| Peak height difference between wrists at steps 452–466 | 2.5 cm | 17.7 cm |
| Lowest right wrist during the 2.5 m drop and recovery | 85.0 cm | 22.6 cm |
| Distance covered during the 26 steps after throwing | 2.65 m | 3.03 m |

**Throw collision.** At 120 Hz the release bounds overlapped the controller by 21.7 cm. In the failing test the player covered only 5.8 cm in two frames instead of 11.7 cm. The timing depended on when physics next integrated the impulse. Grabbable now excludes the launching capsule until clear, first outside contact, pickup, shutdown or a 0.2 s limit. The sprint test checks each of 30 frames and restoration of collision. The pass tests cover another character catching or being hit. The gesture still starts on release, with the original impulse.

**Landing.** A sprint jump lands on the left paw and passes the right through. A standing jump retains both compressions. On a drop, the right wrist aims above a static support point to leave space for the fingers. A held prop takes priority. The 5 m test still enters ragdoll. Check hand clearance on uneven rock with a partner in a separate client before treating the pose as final.

**Verification.** Recompiled cleanly. The first ten focused cases passed. A separate 120 Hz sprint throw reproduced the self-collision before the correction. The full PlayMode run then passed 188/188 in 156.69 s, including 12 new cases. EditMode passed 36/36 in 1.79 s. Its only warning came from [the temporary profile recovery test](../../Assets/_Project/Tests/EditMode/GenotypeTests.cs) and matched its expected log message and call stack. The Editor returned to PlyukhDebug in Edit Mode with zero errors and no unsaved scene changes. Checked five decoded frames of the final film and all 30 chapter buttons with DOM stubs. Separate client processes and a standalone build were outside this pass.

## Jump and stairs

**2026-12-23 · Unity 6000.3.19f1 on Windows.** [Watch with chapter controls](PlyukhStride.html#jump) · [MP4](Art/PlyukhJump.mp4) · [Blender source](../../Art/Characters/Tools/plyukh_jump.py) · [Design and animation references](Movement.md#прыжок-посадка-и-бросок).

**Film.** The top row shows a side view and the bottom row follows the player from behind. Each column uses the same inputs at 60 simulation steps per second, recorded at 30 fps. Jump at step 22, sprint at 94, jump again at 126, release at 171, pick up a box at 190, move at 208, jump at 227 and release movement at 274. The old and new recordings match in root position and ground contact across all 298 samples to recorded precision. All jumps reached 1.20 m. Ground contact resumed at steps 63, 167 and 268.

| Measure on Plyukh | Before | Current |
| --- | ---: | ---: |
| Standing jump, fore-aft ankle separation at the apex | 24 cm | 42 cm |
| Sprint jump, fore-aft ankle separation at the apex | 24 cm | 78 cm |
| Standing jump, peak lateral wrist separation in flight | 147 cm | 86 cm |
| First eleven samples of standing touchdown, peak lateral wrist separation | 147 cm | 87 cm |
| Carrying the box, peak lateral wrist separation in flight | 67 cm | 67 cm |

The first revision still spread both hands to 145 cm after a normal landing. The final version reserves that reaction for hard falls and impacts. [CharacterMovementTests](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) compares standing and running takeoffs on all three forms, checks the walk-off pose and requires a jump to clear a 50 cm shelf.

**Steps.** [PlyukhDebug](../../Assets/_Project/Scenes/PlyukhDebug.unity) has four 25 cm risers. The 10 cm setting blocked the first one in four trials. Raising the common Step Offset to 27 cm fixed ascent but the first descent trials still registered 9–44 airborne frames. Following a static tread only on the first frame of lost support eliminated those false falls. Recorded zero airborne frames on the four ascents and four descents at 60 Hz with 42% and full input, 144 Hz full input and 30 Hz sprint. [PlaytestSceneTests](../../Assets/_Project/Tests/PlayMode/PlaytestSceneTests.cs) checks the stair and ramp heights and support in both directions. Each stair descent starts on the top tread to avoid sprinting off the back during the turn.

The effective step height also depends on the capsule shape. The rounded capsule cleared a 33 cm test obstacle. Heights of 40, 50, 75 and 155 cm blocked the same walking approach. Brine Run uses the Ground mesh with ramps and separated shelves. The [high shortcut](FirstOuting.md) is 1.55 m. No terrain assets changed.

**Assets.** Validated the 65-bone template, a template copy, Ochre, Grebnik and the three active forms in Blender. In Unity the NetworkPlayer prefab resolves Air to Flight with two 0.7 s clips at 0 and 5.5 m/s, sampled by AirPhase. Checked three decoded video frames and all 24 chapter controls with DOM stubs.

**Verification.** The opening Console was clean. EditMode passed 36/36 in 2.63 s with one warning. The first PlayMode pass finished 172/176 in 169.19 s. The three hang tests found the forward leg inside the rock, and a wall test showed the hand staying tucked during a deep fall. LedgePose now positions both feet relative to the hanging body and blends them onto the deck. A drop below the takeoff height drives the protective arm reach.

The focused checks passed 3/3 for hanging and 4/4 for partial ragdoll. The final full run passed 36/36 EditMode in 2.19 s with one warning and 176/176 PlayMode in 165.54 s. The Editor returned to PlyukhDebug with zero Console errors or warnings. Player, NetworkPlayer and the scene instance all resolved Step Offset to 0.27 m and Slope Limit to 45°. Separate client processes and a standalone build were outside this pass.

## Ramp and edge movement

**2026-12-23 · Unity 6000.3.19f1 on Windows.** Open [PlyukhDebug](../../Assets/_Project/Scenes/PlyukhDebug.unity). Approach the 17° ramp from its low end on the right, go up to the flat landing without jumping and return. Walk beside the drop, stop and back away. The free arms follow the stride and settle at the sides. The creature still looks down and brakes when movement towards the drop is released. Jumping, absorbing an impact and holding a partner retain their own poses.

The original capsule stopped before the upper seam in seven trials at 30–500 simulated frames per second. It reported side contact and ground support together. The ramp ended at y = 1.594 m, z = 2.612 m. The landing began at y = 1.6 m, z = 2.6 m. Aligning the two faces alone still blocked slow movement and one 144 Hz run. With a 5 cm step offset the 30 Hz sprint still caught. At 10 cm the capsule reached the landing in all seven follow-up runs, including sprinting at 25 and 30 Hz. The scene geometry, capsule dimensions and 45° slope limit are unchanged. The [stair trial](#jump-and-stairs) supersedes this intermediate step setting.

[DebugRampWalkWithoutJump](../../Assets/_Project/Tests/PlayMode/PlaytestSceneTests.cs) loads the actual scene. Check both seams going up and down at 42% input at 60 Hz, full input at 144 Hz and sprint at 30 Hz. Require support every frame and arrival at the expected height. The [movement fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) checks wrist spacing at the rim, down a 30° slope and across a 22° slope along with braking, foot placement and retreat.

At 30° downhill the movement test recorded zero airborne frames, 0.718 m maximum wrist separation and 1.148 m stopping travel. Standing across a 22° slope, the ankle height difference was 0.106 m against 0.107 m of surface rise. In the edge test the character stopped at z = 1.959 m on a 2 m approach. Wrist spacing peaked at 0.578 m and settled at 0.433 m.

**Verification.** Unity started with a clean Console. Explicit compilation succeeded, and EditMode passed 36/36 in 2.35 s with one warning. Player, NetworkPlayer and the instance in PlyukhDebug all reported a 0.1 m step offset, the original 45° slope limit and the same 0.85 arm IK setting. The first PlayMode run passed 169/170 in 179.38 s. The ramp and edge checks passed. During `GroundedRecoveryKeepsTheFallenPoseAndReturnsControlAfterThePush`, the root rose 0.241 m above standing height during the pose transition, over the 0.22 m threshold. The controller is disabled in this phase. The test passed in isolation in 1.38 s without changing the implementation or its tolerances. The complete rerun passed 170/170 in 164.26 s with no further changes. The cause of the one transient recovery failure remains unconfirmed. Unity returned to PlyukhDebug in Edit Mode with zero Console errors or warnings. No separate multiplayer build ran for this change.

## Head clearance and back rise

**2026-12-23 · Unity 6000.3.19f1 on Windows.** [Interactive review](PlyukhStride.html#back) · [Back fall before and after](Art/PlyukhBackRise.mp4) · [Three forms in the same lane](Art/PlyukhTrio.mp4) · [Blender source](../../Art/Characters/Tools/plyukh_getup.py).

Drop the body horizontally over a flat floor and request recovery at step 60. The recording uses 60 simulation steps per second and captures every second step. Measure the lowest displayed vertex with more than half of its weight on the head bone after skinning. The minimum over 232 steps includes the initial impact and the return to standing.

| Fall | Minimum clearance | Time from request to control |
| --- | ---: | ---: |
| Plyukh on its back, previous | −10.59 cm | 2.32 s |
| Plyukh on its back, current | 4.00 cm | 2.30 s |
| Plyukh face down | 2.85 cm | 2.32 s |
| Longsnout face down | 0.15 cm | 2.32 s |
| Stout face down | 3.91 cm | 2.32 s |
| Longsnout face down, strong positive proportions | 1.34 cm | 2.32 s |

The protective shape can leave a few centimetres of space under the chin. Test side falls across steps and slopes separately. The film cuts from prone recovery to a fresh run at 3.87 s. Release movement at 4.88 s, pick up the cube at 6.03 s, sprint at 6.87 s, throw at 7.70 s and jump at 8.65 s.

Run the PlayMode filter `PlyukhPolish` in [CharacterMovementTests](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs). The twelve cases cover both get-ups for all three active forms, an enlarged muzzle, the three stops, gaze after a throw and an unladen jump with landing. The first run passed 11/12. Measuring the muzzle from the hips included Stout's shoulder tilt. The revised check measures reach relative to the upper chest and checks the pelvis and foot separately.

**Verification.** The starting Console was clear. After explicit recompilation the full run passed 36/36 EditMode in 2.16 s with one warning and 169/169 PlayMode in 151.62 s. Unity returned to PlyukhDebug in Edit Mode with zero Console errors or warnings. At 7.35 s the muzzle overlaps the top of the test cube in profile. The carried run and grip targets are unchanged. Check the muzzle from a second angle before adjusting that pose.

**Asset checks.** Validated the shared template, a fresh copy, both archived and all three playable forms in Blender. Compared 68 sampled frames from regenerated movement cycles with the current exports. The pose matrices matched. The loaded NetworkPlayer controller references the two-second PlyukhBackRise clip at speed 1. Decoded samples of both new videos. Checked local links, all 20 chapter buttons, exclusive playback and half speed with DOM stubs. No standalone multiplayer playtest ran for this change.

## Turns and recovery

**2026-12-23 · Unity 6000.3.19f1 on Windows.** [Interactive review](PlyukhStride.html#recovery) · [Turn and recovery, previous on the left](Art/PlyukhRecovery.mp4) · [Pickup, carry, throw, jump and landing from two angles](Art/PlyukhActions.mp4). The first video ends shortly after the new version regains control. Both use a temporary flat lane and a neutral Plyukh. Each second covers 60 simulation steps and 30 video frames.

Apply full forward input, turn right at step 43, reverse at 78 and stop at 110. Peak wrist separation in the turns was 1.42 m before and 0.81 m after. The highest wrist above the pelvis went from 27 cm to 2 cm. Run `FlatTurnsKeepTheStrideArmSwing` for all three active forms. The separate ledge and impact fixtures still require their defensive reach.

Trigger a fall at step 146 and request recovery on the floor at 236. Physics may settle differently between recordings. The controller returned at step 768 before and 375 after, 8.87 s and 2.32 s from the request. The standing root returned to 1.08 m instead of 1.00 m. `GroundedRecoveryKeepsTheFallenPoseAndReturnsControlAfterThePush` checks the handoff, push and return to walking. The original source FBX remains intact. Its import selects frames 38–165 at 2.1× playback. At this stage the head could still intersect the floor, and back landings shared the prone clip. See [the subsequent head and back checks](#head-clearance-and-back-rise).

**Checks.** EditMode passed 36/36 in 2.20 s with one warning. The first PlayMode run passed 156/157. The despawn test assumed the default body used the source bones at rest. Plyukh already uses the display skeleton for shoulder spacing. The revised test verifies the 65 original rig transforms in binding order after despawn. It passed alone and the full rerun passed 157/157 in 132.83 s. Unity returned to PlyukhDebug in Edit Mode with zero Console errors or warnings.

The scene fixtures cover the three portraits, new key order, returning after death, server rejection of archived choices and rejoining as a living Grebnik. The prefab inspection confirmed two archived and three available forms, all with square portraits. Decoded samples from both MP4s and checked the nine chapter targets and half-speed controls with DOM stubs. The Python network harnesses passed syntax checks. No multi-process playtest ran in this pass.

## Plyukh walk and run

**2026-12-23 · Unity 6000.3.19f1 on Windows.** [Watch both versions](PlyukhStride.html) · [MP4](Art/PlyukhStride.mp4) · [Blender source](../../Art/Characters/Tools/plyukh_cycles.py) · [Export settings](../../Art/Characters/CharacterGuide.md#циклы-ходьбы-и-бега). The starting Console was clear. After explicit compilation the final full run passed 36/36 EditMode and 152/152 PlayMode tests in 1.75 s and 131.18 s respectively. The Editor returned to Edit Mode with zero Console errors and warnings. Checked the active controller's default state. Its idle, PlyukhWalk and PlyukhRun thresholds are 0, 1.7 and 5.5 m/s with zero offsets.

The footage uses a neutral soft-plyukh at 60 simulation steps per second, recorded every second frame from the side and behind. The player starts on a flat lane with metre stripes. Apply forward input 0.425 for 120 steps, full input for 84, sprint for 78, then release for 42. The first and second columns use the old and new cycles with matching input and camera positions. The two versions have different first contact phases. Compared the displayed bones at steps 32–113, 150–201 and 230–277 respectively. Forward root positions matched to the recorded precision during these windows. The head bone on the sprint rose from 1.11–1.14 m to 1.39–1.48 m. The left wrist's fore-aft range fell from about 72 to 42 cm.

Run the PlayMode filter `PlyukhGroundCycles` to repeat the five [ground contact checks](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs). The initial transfer left the soles roughly 3 cm above the floor. The authoring pass added a neutral Avatar reference, loop guard frames and a 2.9 cm contact correction that fades during swing. At 1.7 m/s all five forms stayed within 1.5 cm of the surface for all 68 sampled frames each. At 4 and 7 m/s the minimum mesh heights included both contact and flight. Peak movement of the loaded left ankle along the lane between sampled frames was at most 18 mm. The measurement includes the transition off the foot. The CharacterController stayed grounded.

The first movement suite exposed two failures after impacts. Recoil travel could drive a second step over the existing recovery pose. Limiting the gait speed during recoil to the remaining voluntary velocity resolved both `WalkingBumpDoesNotTriggerRecoverySteps` and `HeadOnSprintStepsTwiceAndRecovers` without changing collision travel or test tolerances.

For visual review use [PlyukhDebug](../../Assets/_Project/Scenes/PlyukhDebug.unity), form 1, then compare 2 and 3 with identical traits. Try a pass in NetworkPlayer. This run did not include a new multiplayer capture, performance benchmark or human preference test.

## Fresh runs and mutation lab

[Unity CLI and Pipeline](#verify-a-change-in-the-open-unity-editor) · [Scene checks](../../Assets/_Project/Tests/PlayMode/PlaytestSceneTests.cs) · [Network rules](../../Architecture.md)

**2026-12-22 · Unity 6000.3.19f1 on macOS.** [Founder menu](Art/Playtest/Founders.png) · [Last death](Art/Playtest/NewRun.png) · [Mutation lab](Art/Playtest/MutationLab.png) · [Temporary rule](../../Decisions.md#adr-045--fresh-playtest-runs)

1. Open [NetworkPlayer](../../Assets/_Project/Scenes/NetworkPlayer.unity). Choose one of three portraits or use 1–3 outside the address field. H hosts, J joins. F1 opens controls during play. To reproduce a death early, use F2 to reduce satiety to zero, close the panel and let health drain. Confirm a new body with Enter or the button.
2. Spend a spore. Leave the first dead player in the menu. If someone returns before the last death, the spent spore stays gone. If the last player dies while everyone else is choosing, all five spores return. Keep the same host and connections throughout.
3. Open [PlyukhDebug](../../Assets/_Project/Scenes/PlyukhDebug.unity) directly in the Editor. All three selectable bases reuse the current visible mutations. Toggle the five traits and set each proportion from −2 to +2. Randomize and reset affect traits only. Tab hides the panel. Drag with the right mouse button to orbit and scroll to zoom. Test movement on the slope, steps and wall. E grabs the nearby cube, left click outside the panel or Enter throws it. R toggles local ragdoll. The lab works without a network or profile and stays outside Build Settings.
4. For a persistence check only, enable **Persist Characters** on PickupSession before Play or launch the standalone player with `-plyukhSave` on all peers. This opens real files unless a test root is set. The [macOS harness](../../Tools/Tests/pickup_contention.py) uses isolated roots and selects persistence for `--lineage` and `--generations`. Keep the flag off for fresh runs.

**Automated checks.** Unity CLI and Unity Pipeline used the project-targeted commands above. Recompile completed with zero errors and warnings. [PlaytestSceneTests](../../Assets/_Project/Tests/PlayMode/PlaytestSceneTests.cs) cover an untouched sentinel profile, clickable portraits, F1, keyboard confirmation, fresh world objects, local phenotype changes and using the panel while holding a prop. The [existing scene fixture](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) explicitly tests the saved-profile path. PlayMode passed 147/147 and EditMode passed 36/36. The damaged-profile recovery test deliberately logged one warning. During portrait capture, replacing five meshes within one render frame produced skinning errors. Rendering each after a separate update produced the five final PNGs. Subsequent playtests were clean.

**Network replay.** One macOS development host and two separate graphical clients on loopback. Used controlled HP changes and position setup, actual server interactions for the spore, nesting and juice, and the same selection buttons as the player. A guest consumed a spore, died, returned as Grebnik and stayed alive through two more deaths. Four spores and the same fruit remained. On the last death every peer received a new ticket, five spores and a new fruit. The next group entered in a different order. A second wipe cleared a spent egg shell. The host rejected both a late confirmation and an invalid form index. Disconnecting during selection freed the seat. A fresh client joined while both surviving IDs stayed unchanged. A carrier death released the fruit and kept its juice spent until the next wipe. No profile directories appeared. Build `build_32645950418f` succeeded with 345 Metal shader warnings in Unity's inference package and zero errors. Runtime Pipeline was restored to disabled after building. The build, captures and test logs are under the ignored `Builds/NetworkPlayer/TrioQA` directory. Steam and external networks were outside this check.

**Persistence regression.** Ran `python3 -Bu Tools/Tests/pickup_contention.py Builds/NetworkPlayer/TrioQA/FounderQA.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --lineage` with isolated profiles. The guest retained its inherited throw and ancestry through a host change. Death created a new founder and archived the old family. The 51-generation transfer passed without truncation or leakage to the other profile. This run explicitly enabled persistence. The fresh-run checks used the default mode.

## Grip at the nest

**NetworkPlayer · 2026-12-22.** [Comparison](Art/Camera/Shore.mp4) · [Viewing angles](Camera.md#захват-у-гнезда). At Z = −6.5 m, the original footage showed a rock through the hanging torso and feet. In the first replay the wrist moved up to 18.9 cm from the lip. Moving the whole body farther out increased the gap. The next iterations shifted the swing to the hips, raised the gaze, aligned the fingers with the deck and accounted for vertical replica movement between IK and LateUpdate.

1. In Blender check the shallow basalt and cobbles at the nest. Export [BrineRun](../../Art/Environments/BrineRun.blend) with triangulation and without AmberSeed. Compared the nine exported vertex arrays to the Blender scene. Ground vertices and triangle indices match the previous export exactly. Unity should retain nine Estuary renderers, a single Ground MeshCollider and the five camera scenery references. Keep the existing FBX meta.
2. Run the PlayMode command above with `--filter-type TestName --filter NestLedge`. [The scene test](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) reserves a strip for hands and a 7.6 m wide volume outside the face down to −2.35 m. [The movement fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) bakes 65 poses per form at 50 Hz. Check both wrist centres within 8.5 cm of the corner and at least 3 cm of clearance for skin more than 7.5 cm below the lip.
3. Use a host and two clients with separate test profiles. Line up the hanging player at Z = −6.24 and the runner at −3.5. Sprint towards the edge for half a second. After the catch press E. Check X = 0 and ±2.7 m. Repeat with the weight switch on the Stout player, first moving inland and then standing still. Let an unassisted grip expire. Use the third window for side and offshore views.

**Catch transition.** Checking only the body below 10 cm missed a one-frame hand dip on replicas. Four of 602 samples crossed the wall at a depth of 7.5–8.1 cm. The tighter fixture reproduced the problem on all three base forms. The final pose carries the vertical correction through the first hanging frame, lifts the wrists a little and delays leaning back until the feet clear the wall. All four NestLedge cases passed. The capsule, walkable mesh, rescue timing and input are unchanged.

**Editor verification.** The final recompile produced zero errors and warnings. NestLedge passed 4/4. During a simultaneous three-window run, three scripted camera tests reported unexpected changes in pan or tilt. The camera fixtures now disable live mouse look in their own test scene while driving Cinemachine. CameraMotion passed 4/4, full PlayMode passed 145/145 and EditMode passed 36/36. The Console had zero errors and one expected warning from the corrupt profile recovery test. Verified nine Estuary renderers, the Ground collider and all five camera references. NetworkPlayer stayed clean in Edit Mode. Runtime Pipeline was disabled for both build types after the check.

**Network replay.** Unity 6000.3.19f1, macOS development build `build_5cc648a67a9a`, zero build errors and warnings. An earlier cold build reported 345 shader warnings. Six scripted scenarios used separate local player processes on loopback. Three normal pulls and one braced pull succeeded. Failing to brace pulled the rescuer off the cliff. An unassisted grip expired after 2.5 seconds. All three peers returned to Free in all six runs and the player logs contained no errors. No Steam transport, added latency or extreme proportions were tested here.

Across 602 captured samples of Hanging and Straining from the three windows, the largest perpendicular distance from either wrist centre to the lip was 6.2 cm. This includes the thickness of the hand. For skin vertices more than 7.5 cm below the deck, the minimum distance to the wall plane was 5.1 cm. The decorative relief occupies at most 3 cm of that gap.

The other player's head projected inside the viewport in 550/550 samples of Hanging, Straining and Climbing from the two gameplay cameras. This measures framing. The side view shows the handoff clearly. When looking straight out to sea, the helper's head briefly hides one wrist during the reach. [The video](Art/Camera/Shore.mp4) pairs separate before and after runs with synchronized player views from the new run. Decoded all 680 frames of the 28.37 s silent clip and checked the local chapter controls at widths of 500 and 1250 pixels.

The main Editor was unreachable at the start. In a separate checkout an initial full run stalled in MeshCollider cleanup during a concurrent scene load. The fixture now waits for the camera physics scene to finish unloading. A copied import cache lost script bindings and was replaced by a clean import. The test Editor used temporary profiles. Unity CLI and Pipeline references included `integration-advanced.md`, `build-run-test.md`, `playmode-verification-loop.md`, `runtime-setup.md`, `commands/scripts.md`, `commands/build-and-compilation.md`, `commands/editor-lifecycle-and-observability.md`, `commands/runtime.md` and `commands/capture.md`.

## Camera turns, falls and rescue

**2026-12-22 · NetworkPlayer, Unity 6000.3.19f1 on Apple Silicon.** [Camera notes](Camera.md) · [Comparison and synchronized views](Art/Camera/Ledge.mp4). Use the PlayMode command above with `--filter-type TestName --filter CameraMotion` for the ledge and turn cases, or `--filter-type TestName --filter Camera` to include clearance and carrying.

1. At the nest, put the local player at x = −2.16, z = −1.85. Sweep the pan through the arch in both directions. Check heading through the ±180° wrap, automatic tilt speed and the return to 21°. The first fixture reached 360°/s of automatic tilt. The camera now checks ahead along the orbit while horizontal input stays direct.
2. Face the edge from z = −5.44. The hanging player starts at z = −6.24. Check that the view opens when the rescue offer appears and stays open when Interact starts the lift. The original rescuer view stayed at 3.08 m and showed very little of the grip. Watch the hands from both sides while lifting and after separation.
3. For the falling player, look inland, along the cliff and out to sea. The old camera followed the full drop to a height of 1.47 m while hanging. The initial fix missed a second tilt of about 8° as the climbing body crossed the edge. The regression test follows this crossing with the camera pointed inland. Check that the lower limit and local fade hide the return to spawn after the grip expires. The heading after return must match the initial heading, which varies by spawn.
4. For the network rehearsal run three windowed macOS players with separate temporary profiles on loopback. Use Soft Plyukh, Longsnout and Stout. Start the assisting player at z = −3.5. Sprint towards the edge for half a second, wait for the other player to hang, then press Interact. Repeat with the heavy debug switch, first moving inland during Bracing, then without bracing. Also let the grip expire with the host and guest in turn and run directly off the edge. The clips use scripted input, controlled start positions and regular game RPCs. The two sides of the comparison come from separate runs. The two participants in each heavy rescue were captured together.

In two 96-frame recordings at a requested 300°/s, the largest adjacent pitch change at the arch fell from 7.21° to 3.66°. On the climber's camera, the intermediate version reached 29.58° during the last step inland. The final version stayed at the requested 21° over that part of the recording. The motion cap applies to automatic tilt during play. The moment of out-of-bounds relocation resets the camera behind the fade.

The [heavy pull](Art/Camera/Brace.jpg) keeps the hands and edge in view. A side-on shot showed the hanging body intersecting small decorative rocks near the lip. See the [subsequent shoreline check](#grip-at-the-nest). The gameplay surface, reach, mass and pull timing are unchanged.

The original Editor paused at the scene save dialog. Continued in a separate Editor with a fresh Library and compared the scene, camera code and test source against the working tree. The first cold build emitted 345 shader warnings from ConvGeneric and Sentis. All changes to the runtime Pipeline setting were confined to the test copy. No Steam, injected latency or human comfort assessment was included.

**Final verification · 2026-12-22.** Recompiled cleanly. The 7 camera cases passed, then 141/141 PlayMode and 36/36 EditMode. The only final Console warning came from the deliberate damaged-profile recovery fixture. Standalone macOS build `build_4d8947b05df0` succeeded with zero errors and warnings. Checked the five scenery references, camera canvas, disabled fade, raycast setting and restored runtime Pipeline settings. The network recordings covered the turn and eight ledge or fall cases. Both participants returned to Free after the heavy pull and after the shared fall. A free run off the edge never entered a hanging phase. Verified playback of the [33.6 s comparison](Art/Camera/Ledge.mp4) by decoding all 805 frames. Both chapter controls, image comparison and page widths of 500 and 1250 px passed in Chrome.

## Camera clearance in a four-player run

**2026-12-22 · NetworkPlayer, Unity 6000.3.19f1 on Apple Silicon.** [Before and after](Art/Camera/index.html) · [50 s gameplay recording](Art/Camera/Run.mp4) · [Camera rules](Camera.md). Final development build `build_1b864db027bf` succeeded with zero warnings and errors.

- Started with zero Console errors and one warning from the damaged profile recovery test. Before the fix the camera ended up 1.76 m beyond a test wall and had no carry offset. The initial Editor fix still allowed the fruiting crown to fill the screen in a standalone build. The player log reported inaccessible mesh data. Enabling Read/Write on BrineRun allowed the camera to build five isolated scenery colliders. Their shapes do not participate in gameplay physics. A later check found residual offset after throwing, corrected by separating the carry blend from the lift.
- To repeat the focused tests, run the PlayMode command above with `--filter-type TestName --filter CameraClearance`. All 3 passed. They cover a rear wall and a trigger, horizontal heading, recovery, the readable crown and cleanup on disable, and picking up and throwing next to a side and rear wall. The side case checks vertical screen separation from the head. The close case keeps the rendered fruit centre above the bottom 16% of the screen.
- Ran one graphical host and three graphical clients over loopback on a single Mac with isolated profiles. Soft Plyukh, Longsnout, Stout and Grebnik started at the nest. Scripted movement and camera input drove all four through the upper crossing at z = 12 to x = 37.4 and back without teleporting on the route. Each covered 116–120 m. A tracked point 25 cm above each player root remained within the middle 90% of the viewport on both axes in all 7,300 movement samples. This measures framing only. Visibility of the fruit and receiver was checked separately in the captures.
- Longsnout picked up seed 2 and [threw under the crown](Art/Camera/Pass.jpg) to the host. The host carried it back and [passed by the arch](Art/Camera/Return.jpg) to Longsnout. The held object became free in flight both times. All four clients agreed on the final holder and seed. Both passes used the regular network interaction commands. The recording switches between the two senders, omits waiting between legs and has no HUD or sound.
- After the run, placed a temporary wall on the receiver's client behind the character at about 1.39 m and [0.75 m](Art/Camera/Close.png), then [1.08 m to the side](Art/Camera/Side.png). The legs can leave the frame. The receiving player and enough of the fruit to identify it remain visible. Removed the wall and verified the view returned. For the still comparisons, reset the four positions and the look direction. In a separate [mutation check](Art/Camera/Mutated.png), restricted spore choices to fan gills, long arms, round belly and power arms respectively. No mutations were forced on the route.
- Recompiled explicitly with zero warnings and errors. The final full runs passed 137/137 PlayMode and 36/36 EditMode. The only final Console warning came from `ProfileFileReplacesAtomicallyAndRecoversLatestBodyAfterDamage`. Verified Edit Mode, clean NetworkPlayer scene, enabled component, near plane 0.1 m and all five references. The temporary development pipeline setting is back off. The MP4 decoded end to end. Checked the comparison, images and video chapter controls at widths of 500 and 1250 px in Chrome.

This run did not exercise Steam, artificial latency or human camera comfort. For the next session check how easy it is to identify the holder, aim and turn away from a wall while carrying. Verify close framing on other aspect ratios.

The local Editor checks used Unity CLI and Pipeline. The relevant skill references were `integration-advanced.md`, `build-run-test.md`, `playmode-verification-loop.md`, `runtime-setup.md` and the command guides `scripts.md`, `build-and-compilation.md`, `editor-lifecycle-and-observability.md`, `runtime.md` and `capture.md`.

## Mixed forms in co-op

**2026-12-22 · NetworkPlayer, Unity 6000.3.19f1 on Apple Silicon.** [Interactive comparison](Art/Trio/index.html) · [37 s of gameplay](Art/Trio/Trio.mp4) · [13 s from the raised camera](Art/Trio/Camera.mp4) · [Camera findings](Camera.md). Both videos are silent. The long cut mixes observer shots with player views. The short cut uses the gameplay cameras throughout.

- Started in Edit Mode with zero Console errors or warnings. The original suite passed 130/130. Three macOS development builds succeeded with no errors and 345 shader warnings each (320 ConvGeneric, 25 Sentis). The Unity CLI targeted this checkout through Pipeline. Runtime Pipeline was temporarily enabled for the builds and restored afterwards.
- Ran one host and two graphical clients on the same Mac over loopback. Used temporary profile directories, controlled placement, normal interaction and network commands, restricted test spore pools and a sixth spore from the existing prefab. The camera comparison changed live values before the selected settings were saved. All three profiles were independent of the player's saves.
- To repeat, choose founders 1, 2 and 3 in separate processes. Start 1 and 2 first. Give Plyukh power arms and Longsnout long arms, then join with Stout. Check both mutations on the late client. Add fan gills to Plyukh, rush fins to Longsnout, a round belly and reef plates to Stout. Verify the three skins on each screen. Jump together on level ground. The three peaks above rest were about 1.20, 1.79 and 0.77 m respectively. Each landed and returned to free movement. These are different gene effects on a shared controller.
- Stand 3.45 m apart. Pick up, throw to a ready partner, return and drop. The holder trace went from sender to free to receiver to free to sender for each pairing. Counted nine round trips including repeat camera takes, a pass between descendants and a final build check. The knees continued alternating while carrying. Disconnecting the F3 holder freed the prop, restored its collider and left the other two players connected. Rejoining recovered the same individual and traits.
- At the nest edge, a sprint impact pushed Stout into a hang. In the separate heavy test the debug weight switch caused both players to slip without bracing. Moving inland brought both back. Weight was set independently of Stout's appearance. In the new camera cut, Longsnout caught Stout at ordinary weight. A second approach with Stout running into Plyukh stopped before a hang. These are scripted cases, so the frequency of slips in human play is unknown.
- Have the middle player invite the host, confirm both, inspect the egg and rebirth at the nest. With test seed 42 the middle player kept the Longsnout base, long arms and fins, gaining fan gills. Have the third player invite that descendant. With seed 1 the third player inherited the Longsnout base, long arms and Stout's round belly. Checked parent IDs, one copy from each parent at each of nine loci, longevity, the unchanged bystander and partner, public traits on all screens and private data on the owner. This sample demonstrates inheritance only. It cannot estimate gene frequencies.
- A separate [generation test](../../Tools/Tests/network_generations.py) via `python3 Tools/Tests/pickup_contention.py "$APP" --generations` passed with 115 ms added round trip and simulated loss of 31 out of 1,777 datagrams. Set `APP` to a development build with Runtime Pipeline enabled. It covered refusal, duplicate answers, expiry, cancellation, both players' rebirths, death and F3 after disconnect. It did not simulate latency on the three-camera run. Steam, separate machines, a fourth player and human comfort remain open.

The final macOS build repeated the six mutations, the [return pass](Art/Trio/Pass.jpg) and both rebirths in three fresh processes. All three loaded the saved camera offsets, distance and tilt center without a runtime camera override. The same seeds yielded the same visible traits in both generations. The gallery's 19 controls, captions, media paths and time ranges passed a script check. Both MP4 files decoded through their last frames.

### Contact regressions

The [new movement cases](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) bake rendered soles after rebinding each skin, both neutral and with nine traits. All three originally hovered 71–74 mm over the floor. Lowering the display by 65 mm exposed 38 mm of toe clipping on a deep bend. Keeping the ankle orientation on level ground corrected it. The three mutated characters stood about 11–16 mm above the floor in the network samples. The capsule, hold point and gameplay reach stayed unchanged. The Stout case checks actual belly deformation, wrist clearance, contact during a two-handed hold and clearance after release. A diagnostic run with the reef-plate mask instead of the belly correctly failed the deformation check. Locus bits use sorted IDs.

The separate [ragdoll wall fixture](../../Assets/_Project/Tests/PlayMode/RagdollCarryWallTests.cs) exposed two problems after the visual root moved. The held hips could rotate 50° in 0.4 s at rest. Raising only the damping still gave 44.6° on repeat. Raising only the frequency gave 72.3°. The prefab now combines 36 rad/s support frequency and 18 angular damping during the hold. Release restores each body's damping.

Increasing the wall margin and slowing turns both failed on repeat. In the 0.65 m wall case the outside hand swept into the wall as the rescuer started sliding. [LimitTravel](../../Assets/_Project/Scripts/Player/RagdollWaistCarry.cs) now allows more lateral clearance during that step, capped by the distance sliding along the wall. Kept the original head-on stop, turn rate, collider sizes, solver settings and all test thresholds. The isolated wall pair passed 2/2, with a peak 29 mm overlap. The group including size changes passed 5/5 on both runs, with 32 mm for one physics step. This exercises the local carry fixture. The network clips show the separate ledge action.

**Final verification · 2026-12-22.** Explicit recompilation finished without errors or warnings. Two consecutive full PlayMode runs passed 134/134 each. EditMode passed 36/36. The one Console warning came from deliberate profile damage in `ProfileFileReplacesAtomicallyAndRecoversLatestBodyAfterDamage`. Console errors were zero. NetworkPlayer reopened clean with the saved camera, the inherited Model offset and the correct waist settings on both prefabs. Play Mode stopped. Development and release Runtime Pipeline settings are both back off.

## Soft forms at the nest · 2026-12-22

Captured the [current Unity view](Art/Minimal/NetworkPlayer.png) at 1600 × 900 in NetworkPlayer with Unity 6000.3.19f1. A loopback host used an isolated temporary profile and the soft-plyukh founder. Main Camera used its authored settings with overlay disabled. For this still, the player displayed fan gills and powerful arms. Two temporary visual rigs represented longsnout with fan gills and stout with a heavy belly. No remote clients took part. The [comparison](Art/Minimal/index.html) labels the proposed character art separately.

The frame counter advanced in Play Mode. Console errors and warnings were zero before and after the capture. Play Mode stopped, the temporary profile override was cleared, and NetworkPlayer was clean. No code or asset changes and no automated gameplay tests. CLI references used were integration-advanced.md and playmode-verification-loop.md. Pipeline references covered scripts, capture, runtime and editor lifecycle.

## Package resolution and coastal scene · 2026-12-22

The Windows Editor could not fetch the two uncached packages. Both the registry metadata and the download URLs returned HTTP 403. The global package search also failed. The [manifest](../../Packages/manifest.json) now uses Unity Technologies' [Cinemachine 3.1.8 commit](https://github.com/Unity-Technologies/com.unity.cinemachine/tree/d4eb4f2b90295cdd615a49d5cbbc89f9f0fa46d5/com.unity.cinemachine) and [Netcode for GameObjects 2.13.1 release](https://github.com/Unity-Technologies/com.unity.netcode.gameobjects/releases/tag/v2.13.1). Unity regenerated the [lock file](../../Packages/packages-lock.json). All 62 resolved versions match the original graph. A fresh checkout needs Git and GitHub access for these two packages. Other registry dependencies still need registry access or a populated local cache.

The disabled PrototypeMap root had three collider overrides and one collider inside its prefab. Removed the root from [NetworkPlayer](../../Assets/_Project/Scenes/NetworkPlayer.unity), checked remaining asset dependencies in Unity, then removed the map directory and its metadata. The only scene changes are the deleted instance, its overrides and its entry in SceneRoots. The BrineRun ground mesh and collider remain active.

Reopening the saved scene gave 14 roots, zero missing scripts, zero missing prefabs and zero dependencies on the old directory. The [player prefab](../../Assets/_Project/Prefabs/Plyukh.prefab) resolved all five renderers and materials. Each had 65 bones and nine modules.

The initial PlayMode run passed 123/130. In an unfocused Editor, a simulated B press reached the keyboard but the view rejected the event. [Keyboard fixtures](../../Assets/_Project/Tests/PlayMode/KeyboardPlayModeTest.cs) now use the same temporary input settings and 60 Hz simulation step as batch runs. Only the test instance of [NetworkPlayerView](../../Assets/_Project/Scripts/NetworkPlayer/NetworkPlayerView.cs) grants focus to the fixture's virtual keyboard. Actual gameplay still follows application focus.

For [wall contact](../../Assets/_Project/Tests/PlayMode/RagdollCarryWallTests.cs) the first full run recorded 38.1° of supported hip rotation over 0.4 seconds against a 32° limit. A separate run recorded four successive physics steps with more than 3 cm of penetration on the thin wall. Increasing solver iterations only after grabbing still gave three deep steps. A trial with 24 iterations from the initial fall failed a recovery check. Kept the original 12 iterations and all existing contact limits. [Waist support](../../Assets/_Project/Scripts/Player/RagdollWaistCarry.cs) applies angular damping of at least 10 during the hold and restores the previous value on release.

The thin wall failure also depended on test order. Run the PlayMode filters `RagdollCarryWallTests` and `RagdollCarry` separately. The latter runs the size checks first. The hand swept into the wall when the rescuer started sliding along it. LimitTravel now permits a small step away from the wall while moving along it. The original turn rate, torso clearance and collider sizes are unchanged. The two filters passed 2/2 and 5/5. Peak wall penetration was 28 mm in isolation and 20 mm in the grouped run. [Release and recovery](../../Assets/_Project/Tests/PlayMode/HeldRagdollRecoveryTests.cs) passed 4/4.

Unity 6000.3.19f1 on Windows passed all 36 EditMode tests and all 130 PlayMode tests. After the final PlayMode run the Editor reported zero Console errors and zero warnings. The Unity Registry returned HTTP 403 during diagnosis, so these results cover the resolved project on this machine.

## Clay forms · 2026-12-22

The [three linked sources](BodyForms.md#три-пробные-основы) passed the Blender rig checks and FBX export. Compare the Blender renders [at rest](Art/ClayForms.png), [with increased girth, forearms and gills](Art/ClayFormsMutated.png) and [from behind](Art/ClayFormsBack.png). Socket attachments only appear in Unity.

- In Unity 6000.3.19f1, AssetDatabase reported all five profiles as direct dependencies of the Plyukh prefab. All referenced nine locus assets. Checked the three new renderer file IDs, materials and texture references. The 65 bind poses of each new mesh matched Ochre by bone name.
- In an isolated Unity preview scene, mapped each imported skin to an Ochre FBX instance. Baked each of 17 shapes separately at 100%, then 16 combinations toggling belly, both forearms together, gills and the four face keys together. All 99 bakes had finite positions and unchanged vertex counts. Every non-neutral case moved vertices.
- Ran the loaded genetics assembly in memory with the nine authored loci and five registered IDs. For each of 25 ordered founder pairs, generated 100 offspring with a shared random seed of 814. Each inherited a parental form. Both forms appeared for each mixed pair. All 2,500 retained their form and lineage ID through mutation, snapshot capture and restore.
- With the Unity legacy font at 23 px, the active founder row initially measured 1,025 px in a 976 px field. Reducing the spaces between entries from five to three brought it to 965 px. The full label with a one-line notice measured 104 px in 112 px of height at reference resolution.
- After [package resolution](#package-resolution-and-coastal-scene--2026-12-22), the expanded [EditMode cases](../../Assets/_Project/Tests/EditMode/GenotypeTests.cs), [founder selection and all 160 form and trait combinations](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) and [movement and grip](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) passed. Next check plate and fin placement, silhouettes and late joining from a second client on the same build.

## Character template · 2026-12-22

**Blender 5.3.1 on Windows.** Follow the [authoring guide](../../Art/Characters/CharacterGuide.md) to create a disposable working copy. Reopen it and check the relative armature link, local packed image and neutral keys. Run the exporter on that copy, the template, [Ochre](../../Art/Characters/Creatures/Ochre/PlyukhOchre.blend) and [Grebnik](../../Art/Characters/Creatures/Grebnik/Grebnik.blend) into separate new files outside Assets.

All four exports passed. A comparison of the FBX data against the existing Unity sources found identical axes, scale, hierarchy, 65 cluster transform sets, weights and shape indices, offsets and normals. The copy and template used Ochre as the reference. Each had 13 shape channels, Grebnik had 14. All channels started at zero. No animation stacks were present. The original Ochre source had nonzero preview values which the exporter cleared in memory.

Independent in-memory faults were rejected for a missing Blink, unweighted vertex, active hip pose, renamed foot and changed hand rest orientation. Repeating creation and export to occupied paths failed as expected and preserved both file hashes. [Template and bone positions](Art/CharacterRig.png) were rendered from the linked source. Existing Unity assets were untouched. Unity import, scene tests and visual acceptance of a new character are separate checks.

## NetworkPlayer scene tests

### Six generations · 2026-12-22

[Interactive family album](Art/Family/index.html) · [Lineup](Art/Family/Line.jpg) · [Rear view](Art/Family/LineBack.jpg) · [Movement](Art/Family/Walk.mp4)

**Five births in NetworkPlayer.** Unity 6000.3.19f1. Development build `build_33a488fc76ea` succeeded with 0 errors and 345 warnings. Two local macOS players at a time used isolated profiles, no Steam accounts. The test put the players at the nest and invoked the same owner actions as F, F, B, Y. Each pair made a single egg. Every confirmation replaced the player, advanced the generation, preserved the partner's genome and recorded both correct parents. Both peers agreed on the newborn form, all three expression masks and all four sizes. Only the owner could read the newborn's private genotype among the two clients. The playing host was the owner throughout. The test verified all nine inherited pairs against both parents. No rerolls or extra spores between births.

The five original adults had five manually set single-copy traits each, with the variant in slot one. In ordinal order, 1–9 mean fan gills, power arms, reef plates, heavy belly, rush fins, arm length, leg length, head size and build. A minus sign denotes B. The [album](Art/Family/index.html) has the complete ordered pairs. Initial longevity was neutral.

| Generation | Other parent | Child's expressed traits | Observations |
|---|---|---|---|
| F1 | Founder | Ochre, 2, 4, −6, −7, 9 | Starting profile |
| F2 | B · Grebnik, 1, 5, 6, 7, −9 | Grebnik, 4, 6, −7, 9 | Short legs visible, long hidden |
| F3 | C · Ochre, 1, 3, −7, 8, 9 | Ochre, 3, 6, −7, 9 | Same size vector as F2, plates replace belly |
| F4 | D · Grebnik, 2, 5, 7, 8, −9 | Ochre, 5, 6, 7, 8 | Long limbs, large head, running fins |
| F5 | E · Ochre, 1, 3, 4, −6, −8 | Ochre, −6, −8 | Both conflicts resolved B first. Both A copies retained |
| F6 | N · Grebnik, no mutations | Grebnik, 6, −8 | Long arms from F4 reappear through F5 |

System.Random seed 2212 ran continuously from F2 through F5. The final cross was an extra test chosen after seeing F5. A new process restored the F5 profile and used seed 2213 with an unmutated partner. The [display](Art/Family/index.html) replays the saved expressions on temporary Player instances in the Editor. F1–F6 are displayed together only for comparison. The four additional F3 possibilities used CreatureRecord.Offspring with seed 77 on F2 × C outside the network run. A separate 10,000 draws for each of two pairs with seed 774 produced 3,765 long, 3,778 short and 2,457 very short leg outcomes for F2 × C. F5 × N produced long arms with a small head 2,497 times, long arms with a large head 2,465 times, short arms with a small head 2,478 times and short arms with a large head 2,560 times.

**How often are both parents visible?** Additional in-Editor simulation with seed 76331. Each of 1,000 independent lines starts with three random spore draws on a fresh adult. For F2 through F5 each new partner is a founder with two random draws. No further draws on the continuing line. Model choice and longevity are randomized. Each row represents 1,000 newborns. A match requires the same expressed variant and grade at a locus. Exclude the base, longevity, hidden copies and shared absences. A shared active trait can match both parents without proving which copy was transmitted. The stricter column requires a different match exclusive to each parent.

| Birth | Matches both | Distinctive match to each | No expressed mutation | At least one strong grade |
|---|---:|---:|---:|---:|
| F2 | 723 | 507 | 27 | 38 |
| F3 | 640 | 443 | 46 | 21 |
| F4 | 593 | 419 | 61 | 22 |
| F5 | 567 | 411 | 79 | 25 |
| All | 2,523 | 1,780 | 213 | 106 |

This measures exact trait overlap in a particular breeding scenario. Player recognition and the effects of acquiring new mutations between generations remain untested. The next check is to show unlabelled trios from the normal gameplay camera and ask which traits came from each side before showing the masks.

**Cleanup and verification.** Checked both camera angles, six characters walking, a back view of the third generation's plates and fourth generation's fins. AVFoundation decoded the silent 1920 × 744, 30 fps, 10.2 s MP4 at 3, 6 and 9 seconds. Checked the local HTML in Chrome, including all eight views and the two image angles. Main scene clean, Play Mode stopped, Runtime Pipeline off for builds, profile override cleared. Current Console went from 0 errors and 25 warnings to 0 errors and 0 warnings. No game code or assets changed. Unity CLI and Pipeline references used were `integration-advanced.md`, `playmode-verification-loop.md`, `build-run-test.md` and the Pipeline skill sections on script evaluation, capture and runtime control.

### Opposing proportions · 2026-12-22

[Scope](../../Decisions.md#adr-043--opposing-proportions) · [Five grades on one base](BodyForms.md#степени-выраженности) · [Spore reactions](Mutations.md#как-плюх-реагирует-на-спору)

**Editor.** NetworkPlayer in Unity 6000.3.19f1, starting Console 0 current errors and 25 warnings. Unity CLI and Pipeline targeted the main checkout with Auto Refresh disabled. Explicit recompile succeeded. Checked nine distinct player loci, matching spore pool and nine matching bindings on each form. The four existing assets now define the opposite variant, two signed strengths in each direction and owner messages. The authored prefabs, scene, models and physics settings stayed unchanged.

- [EditMode](../../Assets/_Project/Tests/EditMode/GenotypeTests.cs) passed 33/33 in 1.28 s. Tests sample 9,000 first spores, 512 opposed crosses and another generation. They check all four dimensions, both visible winners, hidden transmission, preservation of parent order, full private round trips, v4 loading, older migrations and rejection of unsupported versions. An additional Editor sweep checked 625 distinct size vectors × 32 combinations of gameplay traits. All 20,000 copy round trips and all comparisons of throw, jump, sprint, drain and stagger factors matched. Another seeded Editor sweep sampled all 81 ordered parental pairs per proportion, including both orders of the conflict. All 165,888 offspring had allowed copies and grades. Each outcome frequency was within ten percentage points of its expected value over 512 trials per pairing.
- [PlayMode](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) filters `Proportions` and `Variation` passed 8/8 and 5/5. The first full run after adding extra arm clearance measured 81.7 cm between physical hands after getting up with short arms and a wide trunk. The original maximum is 80 cm. Moved the correction onto the display skeleton and repeated the focused cases with unchanged tolerances. Full rerun passed 124/124 in 174.33 s, with no current Console errors or warnings.
- Staged four temporary actors in NetworkPlayer. Two Ochres received opposite extremes and two Grebniks the corresponding medium changes. Recorded the appearance transition and walk through the presentation path. All four advanced 3.49 m. Actor count and mutation sequence are scripted for comparison. Strong grades normally require inheritance. The silent `Variation.mp4` is 9.6 s, 1440 × 692 at 30 fps. Verified decoding at 3, 6 and 9 s. The separate five-body still uses only Ochre.

**Network.** Development build `build_38173b98033d`. Use the separate process commands below with a local Development build and enabled Development Pipeline. Each invocation uses isolated profiles.

```sh
python3 -B Tools/Tests/pickup_contention.py "$DEV_APP" --unity-cli "$UNITY_CLI" --lineage
python3 -B Tools/Tests/pickup_contention.py "$DEV_APP" --unity-cli "$UNITY_CLI" --generations
python3 -B Tools/Tests/pickup_contention.py "$DEV_APP" --unity-cli "$UNITY_CLI" --mutations
```

- [Lineage](../../Tools/Tests/network_lineage.py) scoped the test spores and seeded the host's draws. The guest gained long arms, the host short. They confirmed conception. The mixed child displayed 80% arm length, retained the long copy and kept both parents after rejoining under a new host. A synthetic 51-generation transfer with two short copies displayed 69% on both machines. In the first attempt the probe counted the despawned controller until end-of-frame destruction. It now considers spawned controllers only.
- [Generations](../../Tools/Tests/network_generations.py) passed through F3, including invitation expiry, cancellation, egg choice, disconnect, death and hidden genotypes. Added 115 ms round-trip delay and dropped 34 of 1,891 datagrams.
- [Mutations](../../Tools/Tests/network_mutations.py) passed with a host, guest and late observer. They saw 80%, 88%, 129% and 134% of the original arm length, leg length, head size and trunk width respectively. Five shared pods and four additional test instances drove all nine traits. The clients saw the appropriate live cues, no late replay and no other owner’s private copies. No receive queue warnings.

**Local release.** Build `build_abb94a818ab1` succeeded with 0 errors and 345 shader warnings, including ConvGeneric and Sentis. In `Builds/NetworkPlayer/Variation-macOS`, open `Два окна.app`. Choose 1 or 2 for the next founder, H to host, J to join. Face a spore with empty hands and press E. At the nest use F to invite and accept, then B, Z/X and Y to choose and hatch. Protocol 4 is required by all peers. A run writes profile v5. Older builds cannot load this version.

The launcher passed signature verification. Two local game processes started with Metal and distinct slot arguments and reached assembly load without logged errors. The test stopped them at the menu. Strict recursive signature verification of the game still reports the arm64 slice of `libAppUINativePlugin.dylib`. The library matches the App UI package byte for byte. Treat this build as local only. No Steam or four-person session was run. After verification the main scene was clean, the temporary profile override was cleared, Play Mode stopped and both Runtime Pipeline build options were off. Console returned to the starting 0 errors and 25 warnings.

### Body proportions · 2026-12-22

[Scope](../../Decisions.md#adr-042--visual-proportions) · [Visual comparison](BodyForms.md#пропорции-в-движении) · [Spore outcomes](Mutations.md)

**Editor and fixtures.** Unity 6000.3.19f1, NetworkPlayer. Starting Console had 0 current errors and 25 warnings. Explicit recompilation completed without errors. Confirmed nine unique locus references on the player, matching entries on the spore and nine bindings on each body. The project Blender sources share weights for the hands, legs, head and torso. No edits to those sources or to the open Blender scene.

- [EditMode](../../Assets/_Project/Tests/EditMode/GenotypeTests.cs) passed 29/29 in 1.04 s. Compared every one of 512 public masks with the corresponding five-trait baseline for jump, sprint, drain, throw and stagger. Confirmed inheritance, exhaustion, preservation of old identities and neutral migration of only the four missing pairs.
- Eight focused PlayMode checks passed in 13.06 s. Run `unity command test run --project-path "$PWD" --mode playmode --filter-type testName --filter Proportions --async-tests true`. [Movement](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) and [NetworkPlayer](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) cover controller dimensions, landing, throw, catch, interrupted pickup, ledge assistance, ragdoll recovery, solver reset, nine live reactions and preserving an exhausted spore. The first carry run measured 3.5 cm worst lateral wrist error with an 8 cm threshold. The visible ankles stayed within 2 mm of the original IK contacts. Full PlayMode passed 119/119 in 152.99 s.
- A live comparison used two staged pairs and a third check with all nine traits. The silent `Proportions.mp4` in the release directory shows four local Player actors in NetworkPlayer. Each received one scripted transformation through the visual growth path. All four advanced 3.49 m under the same input. A temporary recording probe initially passed RGB24 to an encoder expecting RGBA32. Corrected the probe, verified the resulting 9.6 s video at 1440 × 692 and 30 fps, and decoded frames during the walk and after stopping. The recording code is outside the game.

**Local network.** Development build `build_cdd0e15268bf` succeeded. Run `python3 -B Tools/Tests/pickup_contention.py "$DEV_APP" --unity-cli "$UNITY_CLI"` separately with each flag. Profiles are isolated.

- [--mutations](../../Tools/Tests/network_mutations.py) passed. Two players contested one long-arm spore and a late observer saw the result. After the five authored sources the fixture spawned four more. All three peers agreed on the displayed proportions, existing modules and access rules. No receive queue warnings.
- [--lineage](../../Tools/Tests/network_lineage.py) passed. An owner inherited both long arms and power arms. The 1.30 arm ratio persisted on a new host, cleared on a new founder and survived the 51-generation transfer check in the saved genome.
- [--generations](../../Tools/Tests/network_generations.py) passed through F3 at 115 ms added RTT and 32 of 1,830 datagrams dropped.

**Local release.** `Builds/NetworkPlayer/Proportions-macOS/Два окна.app` opens separate slots. Use 1 or 2 for the next founder, H to host, J to join and E at a spore with empty hands. A normal run has five shared sources with nine possible outcomes. The local profile becomes v4 on entering a run. Older builds cannot load this version. All peers need matching protocol 3 builds.

macOS release `build_80445709fcc8` succeeded with 0 errors and 345 shader warnings (320 ConvGeneric, 25 Sentis). Both processes initialized Metal and loaded assemblies. The launcher verified. Strict arm64 verification of the game still fails on libAppUINativePlugin.dylib, byte-identical to the installed Unity package. This test covers local processes on one Mac. Steam and physical four-player testing remain open. After the build the Console showed 0 current errors and 25 warnings. Play Mode stopped with NetworkPlayer clean, both Runtime Pipeline toggles off, auto tick left on and the temporary profile override removed.

Unity CLI references used were `integration-advanced.md`, `diagnostics-maintenance.md`, `build-run-test.md` and `playmode-verification-loop.md`. Pipeline references included `commands/scripts.md`, `commands/build-and-compilation.md`, `commands/editor-lifecycle-and-observability.md`, `commands/runtime.md`, `runtime-setup.md` and `commands/capture.md`.

### Modular bodies · 2026-12-22

[Plan and screenshots](BodyForms.md) · [Decision](../../Decisions.md#adr-041--founder-choice-and-inherited-body-form) · [Player controls](SPEC.md#r04-и-r05--фенотип-характеристики-и-способности)

**Editor.** Unity 6000.3.19f1, active NetworkPlayer. Starting Console had 0 current errors and 0 current warnings. Explicit recompilation succeeded. The effective NetworkPlayer variant references two models with 65 bones each, five bindings each, four initially inactive sockets and no instance overrides of the form or socket arrays. The additional tail has three bones. After Play Mode the scene was clean, the temporary profile override was removed and the Console had 0 current errors and warnings.

- [EditMode](../../Assets/_Project/Tests/EditMode/GenotypeTests.cs) passed 26/26 in 1.03 s including 1,000 seeded mixed conceptions, matching parents, legacy profiles, unsupported IDs, saved body identity and private copy counts.
- Five focused PlayMode tests passed in 5.44 s. [Scene checks](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) cover all 64 form and trait combinations, interrupted growth, the digit key in the menu, retaining a living body until death, the next founder, five absorptions, unchanged capsule, animated tail, crest isolation and despawn. The initial height assertion used a local FBX axis. It now measures the baked vertices in world space. [Locomotion checks](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) compare turn, jump, feet after landing, catching an Ochre pass and two-handed carry at three heights on Grebnik.
- Full PlayMode passed 112/112 in 144.38 s. Reproduce the focused group with `unity command test run --project-path "$PWD" --mode playmode --filter-type testName --filter Modular --async-tests true`.
- In a live isolated NetworkPlayer run, combined shapes flattened Grebnik's head. Updating the Blender mesh basis before export and limiting FanCrest to its own lobes reduced affected source vertices from 1,202 to 60. Reopened the same temporary founder with all five traits. Checked the head, back, limbs and tail in front and side views using a temporary comparison actor. Screenshots in the plan show that staged comparison.

**Development build.** macOS `build_e6547f35e97a` succeeded with 0 errors and 345 warnings. Runtime Pipeline was enabled for that development build only and switched back off. Run each script from the root with `python3 -B Tools/Tests/pickup_contention.py "$DEV_APP" --unity-cli "$UNITY_CLI"` and one flag below. Each process uses a disposable profile.

- [--mutations](../../Tools/Tests/network_mutations.py) passed. Two Grebnik players reached one spore. Only one received it. A late Ochre observer received the settled shape. All three saw the same form IDs, five traits, raised crest, moving rig and active three-bone tail, with allele access confined to the owner and host. The first run logged one receive queue warning on the observer. A second run reproduced one warning. After moving the frame cap and first state probe before StartClient in the fixture, the third run passed with zero receive queue warnings in all three logs. The game's transport settings are unchanged.
- [--lineage](../../Tools/Tests/network_lineage.py) passed. An Ochre host and Grebnik guest conceived. The Grebnik child retained its model, ID and inherited throw after host loss. Selecting the other model changed only the new founder after death. The 51-generation transfer passed.
- [--generations](../../Tools/Tests/network_generations.py) passed to F3 with 115 ms added RTT and 34/1,888 datagrams dropped. Covered consent, duplicate answers, disconnection, reciprocal eggs, delayed rebirth, starvation and old age.

**Local release.** macOS `build_0ee7f097ea55` succeeded with 0 errors and 345 ConvGeneric and Sentis shader warnings. After the build the Console showed 25 current warnings and 0 errors. Two graphical processes with separate profile slots loaded assemblies and initialized Metal. The two-window launcher verifies. Strict arm64 verification of the game still fails for libAppUINativePlugin.dylib, byte-identical to the installed Unity App UI package. This build is for local testing. No distribution signing, Steam or remote four-player test was performed.

**Play it.** Launch `Builds/NetworkPlayer/Modular-macOS/Два окна.app`. Choose 1 and 2 in the two menus outside the IP field. H hosts and J joins. With an existing living creature the choice applies to the next founder. Entering a run upgrades v1 and v2 profiles to v3. Older builds cannot load v3. All peers need matching builds. Press E at a spore with empty hands. Use F at the arch to invite and accept. B inspects eggs and Y commits. Rejoin to check the inherited form. The remaining check is whether two human players can recognize the new trait without a hint.

Unity CLI references included `diagnostics-maintenance.md`, `integration-advanced.md` and `build-run-test.md`. Pipeline references included `commands/scripts.md`, `commands/build-and-compilation.md`, `commands/editor-lifecycle-and-observability.md`, `commands/runtime.md`, `runtime-setup.md` and `commands/capture.md`.

### Aging and longevity · 2026-12-21

[Rules](SPEC.md#старость-и-долголетие) · [Timing study](Aging.md#выбор-темпа-для-networkplayer) · [ADR-040](../../Decisions.md#adr-040--active-aging-and-a-shared-fruit)

**Editor.** NetworkPlayer in Unity 6000.3.19f1. Starting and final Console had 0 current errors and 0 current warnings. Explicit `script recompile` and `script recompile_status` succeeded. The variant overrides hungerPerSecond to 0 and serializes idleAfterSeconds at 90. The base Player retains its original hunger rate. Auto tick stayed on, Auto Refresh stayed disabled. The Editor ended in Edit Mode with the scene clean, both runtime build toggles off and the profile override removed.

- [EditMode](../../Assets/_Project/Tests/EditMode/GenotypeTests.cs) passed 23/23 in 0.92 s. Includes additive inheritance, neutral migration from v1, a frame crossing the idle threshold, duplicate confirmations, the personal cap, invalid data and crossing the original deadline.
- Full PlayMode passed 107/107 in 161.97 s. After shortening two messages, [the three Aging cases](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) passed again in 2.48 s with text height assertions. Run `unity command test run --mode playmode --async-tests true --filter-type testName --filter Aging --project-path "$PWD"` for this subset. The tests use isolated profiles. They check pause and wake, the real fruit and Q, retry after a new world, throwing the seed, expiry during selection and one replacement even at simultaneous zero HP.
- In live Play Mode a simulated old body died and a new ID at generation one appeared. A second isolated profile showed 4:18 left before entering the run. The first UI check revealed poor contrast on sand and clipped text. The revised HUD fits the countdown and separate shared-serving warning. The holder extended a 7200-second lifespan to 9000. The screenshot in the build folder hides the local network address overlay. Tests advanced the simulated age near thresholds. Actual two-hour play sessions with people remain untested.

**Multi-process Development build** `build_c462b1f0cb4a` with the same gameplay code before the final HUD refinements. Run the two commands under [Character profiles](#character-profiles--2026-12-21).

- [Lineage](../../Tools/Tests/network_lineage.py) passed after the fixture was corrected to append ancestors to its updated snapshot. The remote guest received its age, spent the shared drink once, kept it on abrupt host loss, returned to another host and could not take that world's juice a second time. Transfer of a synthetic 51-generation tree passed.
- [Generations](../../Tools/Tests/network_generations.py) passed with three processes, 115 ms additional RTT and 31 of 1707 datagrams dropped. The first contention assertion incorrectly assumed the delayed sender always arrived first. It now checks that precisely one valid sender wins and the other stays out. The guest saw a warning, died of age and received a founder while the host kept its egg and reached generation three after partner exit.
- macOS release `build_29c3d115d84d` succeeded with 0 errors and 345 ConvGeneric shader warnings. Both graphical processes loaded assemblies and initialized Metal. The two-window launcher verifies. Strict arm64 verification of libAppUINativePlugin.dylib still fails in the app and installed App UI package. The files are identical. These checks cover one Mac and local transport. Steam and other machines were not exercised.

**Play it.** Use `Builds/NetworkPlayer/Aging-macOS/Два окна.app`. Start with H and join with J. E picks up the far shore fruit. Throw it to a friend or press Q to use its only serving. Check L, restart, switch hosts and check L again. Use matching builds. On first play, a v1 profile is written as v2, which the older build cannot read.

Unity CLI references used for this run were `diagnostics-maintenance.md`, `integration-advanced.md` and `build-run-test.md`. Pipeline references included `commands/scripts.md`, `commands/build-and-compilation.md`, `commands/editor-lifecycle-and-observability.md`, `commands/runtime.md`, `runtime-setup.md` and `commands/capture.md`.

### Character profiles · 2026-12-21

**Local scope.** [Rules](SPEC.md#персонажи-и-родословная-между-сессиями) and [ADR-039](../../Decisions.md#adr-039--one-living-creature-and-an-archive-of-past-lines). Use NetworkPlayer. L opens family history in the menu and during a run. U and I or the two cards select a parent, Backspace returns to the descendant, Tab cycles the local archive. Opening history suspends local gameplay input. The world keeps running.

**Editor.** Unity 6000.3.19f1, starting Console 0 errors and 0 warnings, explicit recompilation clean. EditMode passed 18/18 in 0.95 s. [Codec and disk tests](../../Assets/_Project/Tests/EditMode/GenotypeTests.cs) cover both allele copies, shared ancestors, rejecting invalid data, file exclusion, a damaged primary, a newer unsupported schema, 51 generations, archived lines without inherited access to old genes and nonzero elapsed and added life. The age test uses supplied values. It does not enable aging. The [PlayMode fixture](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) uses a new temporary directory per test. The final PlayMode suite passed 104/104 in 170.36 s. The Editor ended in Edit Mode with zero Console errors or warnings. In a manual profile check, the Editor restarted with the same second-generation ID, a fresh start position and no eggs. Another check loaded a synthetic 51-generation profile and clicked through the first parents. The visible branch stopped at generation 20 and the timeline used five lines within the text bounds, including the heading.

**Multi-process checks.** Use a macOS NetworkPlayer Development build with Runtime Pipeline enabled for Development only. Run these commands separately from the project root.

```sh
python3 -B Tools/Tests/pickup_contention.py /path/to/NetworkPlayer.app --lineage
python3 -B Tools/Tests/pickup_contention.py /path/to/NetworkPlayer.app --generations
```

[Profile handoff](../../Tools/Tests/network_lineage.py) passed on `build_b34298b21b05`. The guest absorbed PowerArms, conceived, hatched and made another egg. Each confirmed mutation and birth was already in the owner's isolated JSON before exit. Terminating the host while the guest held the prop left the guest save intact. The original parent was absent when the guest restarted under a new host. The body ID, both ancestors, inherited ability and 7.5 m/s throw setting survived. The player threw a fresh prop. All five spores were present and zero old eggs or held items carried over. The same guest then hosted, died, restarted and retained the new founder with the previous family in the archive. The full profile handoff ran again on `build_cdb6775e97c6` including a synthetic 51-generation transfer as a returning guest. The entire tree survived the round trip, with the same game effect and no ancestral record in the unrelated host’s local profile. [Three-process regression](../../Tools/Tests/network_generations.py) passed on `build_cdb6775e97c6` with 115 ms added RTT and 50 of 3097 datagrams dropped. Generation three remained playable after partner exit.

**Release.** `Builds/NetworkPlayer/Lineage-macOS/Два окна.app` opens two local profiles via [the launcher](../../Tools/Tests/OpenTwoPickupWindows.applescript). The macOS release `build_8bbea8707360` had 0 errors and 345 ConvGeneric and Sentis shader warnings. Runtime Pipeline was switched off. The launcher passed signature verification. Both release processes with separate profile arguments initialized Metal on this Mac and were closed after the startup check. As in the previous build, the arm64 signature of libAppUINativePlugin.dylib fails verification in the app and the installed Unity package. Their bytes match. Tests cover a trusted LAN host and separate local profiles. Steam account identity, cloud synchronization, progression across devices and migration of prior content schemas remain pending.

### World eggs and rebirth · 2026-12-21

**How to play.** Meet under the arch in NetworkPlayer. Approach within 2.5 m. F invites and the partner sees who gets the egg before answering F or G. For two owners, repeat with the sender reversed. B inspects eggs. Z/X switch between choices, G cancels, Y commits. An egg rises for the inspecting owner. The UI shows the number, both parents and generation. Check that the selected shell disappears, the former creature’s alternatives darken and the partner retains independent control. [Rules](SPEC.md#личное-перерождение)

**Editor and PlayMode.** Unity 6000.3.19f1, active NetworkPlayer scene. The starting Console showed no errors or warnings. Explicit compilation passed. The [scene fixture](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) substitutes only the second player for conception. It exercises keyboard selection, cancellation, nine ready eggs, the owner HUD, held prop release, unchanged camera heading, movement and the selected inherited phenotype. A separate case kills the player during selection, verifies the founder and restarts the same host with both spent and viable shells in the first session. All eggs are gone after restart. A manual Editor run used the Create run button, a temporary five-egg clutch, inspection and confirmation at the arch. The first Game view check caught rim overlap and a camera heading reset. The final implementation places shells further inside the rim and keeps the viewing direction.

**Three local processes passed.** The [loopback test](../../Tools/Tests/network_generations.py) uses the real consent and choice RPCs. Run `python3 -B Tools/Tests/pickup_contention.py /path/to/NetworkPlayer.app --generations` with Runtime Pipeline enabled in a local Development build. The final macOS Development build `build_44a94363910b` had 0 errors and 0 warnings. The guest link added 115 ms round trip with ±6 ms one-way jitter and 1.5% configured loss. The run dropped 49 of 3047 datagrams. The host limited a single spore to PowerArms and seeded inheritance. Fixture hunger was paused on existing creatures to isolate the slow network checks, then forced to zero for the death case.

- Competing invitations, refusal, cancellation, expiry, leaving, disconnect before consent and stale replies left no extra offspring.
- The guest and observer could not use the host's egg. The observer had no private egg records, owner prompts or remote allele copies. The host received two eggs and the guest one via a reciprocal invitation. Stale confirmation after changing selection had no effect.
- The host took over the exact stored individual with inherited forearms and both lineage links. Its sibling expired. The guest’s selection survived. Leaving the nest prevented a delayed confirmation. The guest returned and hatched their own descendant.
- The two descendants each prepared another egg. During selection the guest starved, returned as a new founder and could not use the old confirmation. The host’s egg remained viable. After the guest left, the host hatched generation three.

**Final camera fix.** The first full run passed 103/104. `NestEggsAreInTheWorldAndOnlyTheChosenOneHatches` measured a 90° turn. PlayerCameraInput recenters on enable. NetworkPlayerView now restores both axes after that callback. The focused run passed 1/1 in 0.55 s. EditMode passed 12/12 in 0.91 s and the full PlayMode rerun passed 104/104 in 155.31 s. The three-process run preceded this last local camera fix. The Editor ended in Edit Mode with the clean NetworkPlayer scene open, auto tick enabled and no Console errors or warnings.

**macOS.** Release `build_64811e5cfc7e` is in `Builds/NetworkPlayer/Rebirth-macOS`. Launch `Два окна.app`, choose Create run in one window and Join by IP in the other with the default address. Runtime Pipeline was disabled again. The release had zero errors and 345 shader warnings in ConvGeneric and Sentis. The executable loaded assemblies and PhysX in an eight-second headless smoke test. The launcher passed `codesign --verify --deep --strict`. App verification flags the arm64 signature of `libAppUINativePlugin.dylib`. The library is byte-identical to the installed Unity App UI package copy, which fails the same check. Two release processes launched separately at 800×520, initialized Metal on Apple M3 Pro, loaded their assemblies and remained running until closed by the smoke test. This verifies startup on this Mac only. The gameplay and latency checks above used separate Development processes.

**Scope.** This earlier test covered a trusted local host. The newer [profile test](#character-profiles--2026-12-21) covers character restoration. The older checks below describe the preceding conception-only build.

### Nest and inheritance · 2026-12-21

**Previous build.** [Current rules](SPEC.md#r08--размножение) and [open lifecycle questions](Offspring.md). Any two distinct players can conceive. The result is a private record on the playing host until the session ends. No public child model, selection of offspring, age, death or player reassignment is enabled.

**Editor.** NetworkPlayer in Unity 6000.3.19f1. Starting Console had 0 errors and 25 warnings. Explicit compilation had no errors. EditMode passed 12/12 (1.04 s) and PlayMode passed 101/101 (170.06 s) with Runtime Pipeline disabled again. The Console showed zero errors and zero warnings after PlayMode. The focused PlayMode test `OffspringOfMutatedPlayerSpawnsWithInheritedArmsAndNoSporeReaction` passed (2.43 s). The host absorbed PowerArms from a controlled spore, conceived with a second instance and then absorbed RoundBelly. The fixture removed the partner and assigned the previously rolled child to the same connection. It could move, had a working HUD, both forearms at 100%, throw speed 7.5 m/s, jump setting 1.2 m and no new mutation reaction. The parent had a smaller jump after conception. The fixture bypassed the choice of successor.

**Three local processes.** Run from the project root on macOS with a development NetworkPlayer build that enables Runtime Pipeline. The [fixture](../../Tools/Tests/network_generations.py) uses private UDP loopback ports. It positions players at the existing nest, controls one spore and uses a deterministic inheritance seed on the host. Normal play uses random inheritance.

```sh
python3 -B Tools/Tests/pickup_contention.py /path/to/NetworkPlayer.app --generations
```

**PASS.** Build `build_2310e3062ca2` had 0 errors. Added 115 ms round trip with ±6 ms one-way jitter and 1.5% configured loss on one guest (70 of 4612 datagrams dropped). Two players targeted the host. Refusal, leaving, a stale reply, a shortened expiry, sender cancellation and a disconnect before acceptance all left the nest empty. A new observer joined. The host used a spore and invited the guest. The current answer and its replay produced one second-generation record with two correct parent IDs and one inherited PowerArms copy. Both owners saw a count of one. The observer had no private child records or remote allele data. Checks cover normal clients, not secrecy from the trusted playing host. The fixture uses game commands and intentionally repeats tokens. Four humans on Steam, cross-run persistence and succession are outside this result.

**Two rendered windows.** Using the same menu and focus helpers as the [camera check](../../Tools/Tests/network_player.py), launch two development players at 800×520, click Create run and Join by IP, and place the pair on opposite sides of the nest. Queue F on the guest, G on the host, then F on the host and F on the guest. The initial capture showed overlap with the controls. The polling check also missed the two-second refusal. Moved the prefab panel below the controls on the right, then captured transitions by frame in build `build_162365c884d0`. The guest saw Invite → Waiting → Declined → Invite → Answer → Accepted → Invite. Both counters reached one. The host and guest screenshots confirmed separate text and no trait preview. The initial remote countdown could round up to 13 seconds. The following change caps the displayed time at the configured 12 seconds without changing the host deadline.

**Final check.** After moving the hint and clamping its timer, all 18 NetworkPlayerSceneTests passed (106.10 s), including the added guest clock test covering 12, 1 and 0 seconds. The earlier full suite preceded that final display fix. The macOS release `build_e2630d09baa9` succeeded with 0 errors and 0 warnings. The Editor ended in Edit Mode with zero Console errors or warnings and Runtime Pipeline off. The release and `Два окна.app` are under `Builds/NetworkPlayer/Generations-macOS`. To repeat, launch both windows, start a host in one and join the default address in the other. Meet at the orange nest under the arch, compare the short codes, press F to invite and use G to decline. Repeat and answer F within 12 seconds. The shared count rises by one and neither adult changes.

### Guest movement and loss · 2026-12-21

**Editor.** The baseline was 97/97 PlayMode with no current Console errors or warnings. The command-order test then passed by itself and the suite passed 98/98. The two late jump tests passed in isolation. After the last compile and disabling Runtime Pipeline the final run passed 100/100 PlayMode (170.05 s) and 11/11 EditMode (0.91 s). Coverage includes braking at three frame rates, slopes, knockback, carried props, falls, recovery, mutation effects and the authored route.

**Scope.** Unity 6000.3.19f1, separate macOS players on one Mac, Unity Transport and NGO. The [loopback test](../../Tools/Tests/network_latency.py) delays UDP packets both ways on private loopback ports. It measures the transport RTT in the guest, injects movement after camera conversion and samples the displayed rig, CameraTarget and replicated root at about 60 Hz. Start means 1 cm on Z, jump means 3 cm on Y. Times exclude hardware, display and camera damping. Each row has two walks, two sprints and four jumps. Ranges from this small sample describe the test machine only.

| Median RTT | Dropped / sent | First visible step and target | First visible lift | Guest sees root move | Release to within 2 cm of rest in sprint |
|---|---|---|---|---|---|
| 18 ms | 0 / 1665 | 33–34 ms | 17–20 ms | 87–117 ms | 286–290 ms |
| 102 ms | 0 / 2467 | 33–35 ms | 17 ms | 168–191 ms | 362–367 ms |
| 133 ms | 32 / 2343 | 33–34 ms | 16–17 ms | 200–233 ms | 399–400 ms |
| 155 ms | 40 / 1787 | 33 ms | 16–17 ms | 217–267 ms | 411–434 ms |

**Start and stop.** Before the change (`build_09fb4e112a1c`) the guest waited 166–184 ms for the first visible step at 100 ms RTT. With 2% configured loss one start took 412 ms. Deliberately dropping the first outbound datagram after each release caused two 0.52 s sprints to travel 11.07 and 10.65 m at 145 ms RTT. With sequenced movement and echoes (`build_a48836d75f7f`), the same fault gave 3.50 and 3.61 m at 150 ms RTT. Final build `build_b50b9d8c6d3e` (table above) gave 3.71 and 3.59 m at 133 ms RTT. Peak height on flat ground was 1.19–1.20 m on both the visible rig and root. Final preview offset rounded to zero. At 155 ms RTT there was still 2.04–2.27 m of travel after sprint release, including ordinary braking. The authority continues to resolve actual contact.

**Jump over the gap.** With 140 ms added RTT, ±10 ms one-way jitter and 2% loss, a guest pressed jump at displayed x = 15.263 m. The host received it at x = 16.750 m with 167 ms RTT, on the grace deadline, and the runner landed on the recovery shelf. After adding bounded transit compensation, the same positions and RTT gave a 4.06 m peak Y and a supported landing on the opposite bank. The final build passed all four link profiles and four consecutive stress repeats. One separate stress attempt failed. The command arrived at x = 17.469 m, 75 cm below the deck-relative standing height. The normal fall continued. Count this as 8/9 scripted crossings overall. The cap intentionally prevents a new jump once well into a fall. Recheck under bursts of loss and with human timing.

**Interaction.** In `build_a48836d75f7f` all four profiles passed exclusive pickup, drop, passes across the gap in both directions and a sprint into a partner at the home lip followed by a guest rescue. Both characters finished supported and free on both peers. The two delayed profiles dropped 56/3394 and 31/1090 datagrams in these runs. In two rendered windows the Input System test passed local camera and movement ownership, focus loss, guest jump (1.189 and 1.184 m), host departure and camera binding in a fresh run.

**T16 local.** In `build_a48836d75f7f` a playing host and three clients moved and jumped concurrently with guest median RTT 134, 133 and 136 ms. The links dropped 70/4640, 78/5312 and 75/4917 packets. The final build repeated the entire group test at guest median RTT 150, 150 and 118 ms with 68/4463, 102/6590 and 73/4686 packets dropped. Final player positions agreed within 5 mm. Two guests requested item 3 concurrently. On winner disconnect the three survivors agreed on one free instance. The host recovered it and released it normally at home. Only then did the fixture enable the optional ForageRoute in those disposable processes. Two requests consumed one item and counted once on each peer. The authored scene retains free exploration.

**Local release.** `build_5567406febb9` succeeded with zero errors and 345 shader warnings. The Editor ended in Edit Mode with zero Console errors and 25 warnings. The release and `Два окна.app` are in `Builds/NetworkPlayer/Latency-macOS/`. Both app manifests passed validation. The scripted playtests used Development builds. Runtime Pipeline was disabled again. For a manual run, open the launcher, create a run in one window and join 127.0.0.1 in the other. The launcher uses ordinary loopback timing.

**Reproduction.** Build NetworkPlayer for macOS with Development and Runtime Pipeline enabled. Run `python3 -B Tools/Tests/pickup_contention.py <development-app> --latency motion`. Use `stop` for the targeted drop, `interactions` for pass and rescue, `gap` for the running crossing, and `group` for four processes. The scripted fixture places actors on the authored terrain before the action. Run `--characters` separately for two visible windows. Public internet, Steam, human timing and longer outages are still open.

### Brine Run · 2026-12-21

Editor 6000.3.19f1, NetworkPlayer, playing host. The baseline Console had zero errors and 25 shader warnings. The previous arch walk passed 1/1. In a scripted Play Mode walk the far ramp stopped the controller at z = 4.04. Removing internal collision faces let it reach the plant. The first interaction prompt at 0.95 m also appeared before the actual reach check. The optional prompt now uses PlayerInteraction.

After recompile, the Route filter passed 5/5 in 83.26 s. With ForageRoute disabled and the ordinary E release asserted at home, a second explicit compile reported zero errors and zero warnings. NetworkPlayerSceneTests passed 15/15 in 102.03 s. These filters overlap. A baseline host and a RoundBelly host walked from home along the lower path to the plant and returned with the same held fruit. On the shelf a staged falling fruit landed at y = 0.8, was picked up and carried onto the bypass. A RushFins host jumped the high step. A seed placed below the water returned to the plant with its original network ID.

Reproduce in Create run. Follow the pale stones, face the fruit at close range and use E. Return to the basket under the arch and use E to drop it. The [goal discussion](FirstOuting.md) remains open. The optional counter and deposit, a player-to-player throw across this gap, human group choices, remote replication and the complete regression suite were not verified in this pass.

### Mutation reactions · 2026-12-21

**Control and input.** Open NetworkPlayer, create a run and walk diagonally towards the first spore. The live Editor check queued W+D through the Input System and then E at the prompt after 1.02 s. On this run the spore was consumed, the HUD reported «Рифовый панцирь» and the spatial Body source played GrowPlates. The rig turned its head, regained its stance and walked on. The source stayed gone. [Five responses](Mutations.md#как-плюх-реагирует-на-спору)

**Rig checks.** [CharacterMovementTests](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) places seven synchronized rigs on a temporary floor, including a reference and the combined appearance. At equal input the forearm variant moved a wrist 9.6 cm further out, the gill variant changed head angle by up to 5.4°, the belly lowered the hips by up to 6.4 cm, the fins added up to 6.6 cm of swing height and the plates pitched the neck 3.4 cm forward. Planted ankle difference rounded to zero. Roots stayed within 3 mm after accounting for the spacing of the starts. The first version of the test compared against a reference six metres away without subtracting its own offset. Corrected the comparison.

**Tuning.** The first inspection raised the palm by 14 cm. After increasing elbow flexion and lifting the upper arm, the [host test](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) measured 26 cm and an 8.3 cm swallow dip. Four focused cases passed in 3.45 s including the fin heel lift, an interrupting prop hit and jump interruption. No physical capsule or movement setting is animated. The preview uses individual rig passes rendered at 30 fps. Its audio is reconstructed from the triggered mutation and footstep clips with their recorded pitch, gain and frame number.

**Suites.** The first full run passed 92/93. HungerAndCheatButtonsUpdateTheHostHud left the F2 panel open on the final close and passed in isolation in 1.34 s. No change was made to the panel, its test or input settings. Added a pickup during recoil and checked both wrist contacts while walking and normal release. Explicit compilation succeeded. The final PlayMode run passed 94/94 in 92.35 s. EditMode passed 11/11 in 0.89 s. Five mono 48 kHz clips regenerated from [the generator](../../Tools/Audio/plyukh.py) matched byte for byte and each had one reference on the creature prefab.

**PASS · three local processes.** Run `python3 -B Tools/Tests/pickup_contention.py <development-app> --mutations` with Runtime Pipeline enabled for Development. In build `build_761add635bc0` two contenders requested one spore. The same creature gained fins on both peers. The [fixture](../../Tools/Tests/network_mutations.py) checked that only this creature had the fin clip assigned. A late observer saw the fins with no old cue. Arms, gills, plates and belly followed. Both clients exposed the final belly cue, the combined width and lift of the swing foot and the expected owner-only genotype. The guest logged two receive queue warnings. The host and observer logged zero. The headless check inspects clip assignment and pose data. It does not measure speaker output or end-to-end delay. Steam, four players, latency and recognition by a human partner remain untested.

**Build and Editor.** Release `build_cee4c649e42a` is in `Builds/NetworkPlayer/MutationPose-macOS/` beside `Два окна.app` and the 19-second `Plyukh.mp4` comparison. The launcher was compiled only. Both builds completed with zero errors and 345 warnings each, including ConvGeneric shader variants. The Editor Console started at zero errors and warnings and ended at zero errors and 25 warnings. The clean NetworkPlayer scene was left in Edit Mode. The effective NetworkPlayer rig referenced the five new clips, 0.082 m swallow depth, gait weight 1 and gain 0.53. Runtime Pipeline was disabled again. The project settings file matches the pre-build content.

### Random spores · 2026-12-16

**PASS · Unity 6000.3.19f1.** Explicit compilation succeeded with zero errors and warnings. [EditMode](../../Assets/_Project/Tests/EditMode/GenotypeTests.cs) passed 11/11 in 0.98 s. With seed 431, 10,000 first draws gave 2,012 arms, 1,973 gills, 1,965 bellies, 2,073 fins and 1,977 shells. Reordered, duplicated and unknown slots produced the same sequence. Thirty-two seeded five-draw runs checked unique outcomes, clamped combinations and no draw on exhaustion.

**PASS · PlayMode.** The first [focused run](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) caught a clipped second line on the HUD. Enlarged the panel from 50 to 64 and verified two rendered lines and height for all five outcomes. The full assembly passed 89/89 in 88.41 s. The random sequence produced all five names and visible changes, a sixth test source remained available. Targeted samples exercised an actual throw, 9.8 cm recoil, 8.75 m/s sprint and 9 stamina/s. With the belly alone the jump reached 0.778 m, the grounded rescue check was true and the host walked to the nest approach and back to the ramp. No paired rescue was performed in this check.

**Live Editor.** Created a run from the NetworkPlayer menu. W+D via the Input System reached the prompt in 1.02 s. A single E consumed the first spore. The belly weight rose through 2.4%, 62.6% and 100%. The two lines of owner feedback used 50.5 of 64 units and throw speed stayed at 5 m/s. Inspected the base and five phenotypes in the idle pose through an isolated Unity preview. [Blender source](../../Art/Characters/Shared/Parts/TideTraits.blend) · [Test route and observed effects](Mutations.md)

**PASS · three local processes.** Run `python3 -B Tools/Tests/pickup_contention.py <development-app> --mutations` with Runtime Pipeline enabled for Development. In macOS build `build_7b74caedbd03` the [fixture](../../Tools/Tests/network_mutations.py) contested one source, repeated Interact, then connected an observer. All three saw one belly. The host then positioned the same recipient beside each remaining source and its owner used Interact. Fins, arms, plates and gills followed. Server stats agreed with the growing silhouette, both clients saw all five, private copies stayed restricted and leaving did not restore any sources. Headless client logs included receive queue saturation warnings. This tests final state on loopback. Packet loss, latency, four human players and Steam are unverified.

**Repeat and release · 2026-12-17.** With the fixture pacing the three headless players at 60 fps, the same Development build passed again. The sequence was belly, plates, arms, fins, gills. The guest logged one receive queue warning, the host and observer logged zero. The release build `build_7feddda799d2` and two-window launcher are in `Builds/NetworkPlayer/RandomSpores-macOS/` beside `Plyukh-traits.png`. Both builds reported 0 errors and 345 warnings including shader variants. The release launcher was compiled only. Restored Runtime Pipeline settings, recompiled and verified five locus bindings, five pool entries, the original point and four additional starts, the 64-unit panel and the clean NetworkPlayer scene in Edit Mode. The Editor Console started and ended with 0 errors and 25 warnings.

### First evolugen · 2026-12-16

**PASS · Unity 6000.3.19f1.** After correcting the Random type in the new inheritance tests the explicit compilation succeeded. All 9 EditMode tests passed (0.72 s). The [genetics fixture](../../Assets/_Project/Tests/EditMode/GenotypeTests.cs) draws 2,048 children for each of the 16 ordered parent pairs including both orders of the mixed genotype. It checks impossible and forced outcomes, expected frequencies, carrier offspring, one-copy edits, private round trips, reordered loci, and the three configured effects. This covers inheritance outside the scene. The recessive phenotype is ordinary arm size in this experiment.

**PASS · PlayMode.** Both [Evolugen cases](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) passed in 1.97 s. The full assembly passed 86/86 in 64.43 s. The host checks blocked, distant and rear approaches, an empty early press, a spent source, the owner prompt, both forearms halfway through growth and at full size, unchanged girth and controller height, and the resulting launch velocity. A separate calibration on flat ground from the starting station with 20 ms steps measured 2.84 m at 5 m/s, 4.71 m at 7.5 m/s and 5.50 m at 8.5 m/s from release to the first sample at ground level. The jump alternative reached 1.8 m against a 1.2 m baseline.

**Reproduction.** Create a run. At the first station, the spore is diagonally ahead on the right, at (1.5, 0.01, −2.6). Face it with free hands. Tap E at the prompt. After both forearms grow, retrieve the cube with E and press Enter. Compare landing points from the same spot in a fresh run. Confirm that another player sees the shape but no personal hint.

**Live Editor check.** Created a run from the menu and supplied W+D through the Input System. At 1.02 s near (0.65, 1.08, −2.51), the HUD offered E. One E consumed the spore. The prompt changed to “Мутация · Мощные лапы”. Both forearm weights progressed together through 2.4%, 62.6% and 100%. The throw speed read 7.5 m/s, and the source was gone. Frames advanced from 2821 to 2951.

**PASS · three local headless processes.** Run `python3 -B Tools/Tests/pickup_contention.py <development-app> --mutations` with Runtime Pipeline enabled for Development. In macOS build `build_2250c985ee67`, the [test](../../Tools/Tests/network_mutations.py) placed two contenders at the spore, checked both current targets, issued owner Interact requests concurrently and repeated one. Exactly one creature had the stronger throw. The host, guest and late observer agreed on the arm shape. The remote observer received no changed copies, and the owner could read its own genotype. Guest departure left the source spent. This checks the client state on loopback. Steam metadata, packet traces, a four-person playtest and hidden harmful variants remain untested.

**Build and Editor.** Release build `build_bcf26d0ef5ed` is in `Builds/NetworkPlayer/Mutations-macOS/` with the two-window launcher. The Development and release builds each reported 0 errors and 345 warnings including shader variants. The release launcher was compiled only. Runtime Pipeline was disabled again. The final Console reported 0 errors and 25 warnings. The scene was clean in Edit Mode with the registered spore, its core and trigger, PowerArms binding and all three player loci. The source model is [Evolugen.blend](../../Art/Props/Evolugen.blend).

**Authoring.** [PowerArms](../../Assets/_Project/Genetics/PowerArms.asset), [FanGills](../../Assets/_Project/Genetics/FanGills.asset) and [RoundBelly](../../Assets/_Project/Genetics/RoundBelly.asset) are the three loci on NetworkPlayer. For this trial keep two distinct IDs per locus in dominant, recessive order. Set the Mutation field on [Evolugen](../../Assets/_Project/Prefabs/Evolugen.prefab) to a locus from the same roster. A cosmetic trial should leave Throw Factor at 1. Rebuild all peers after changing definitions.

### Plyukh pickup and throw · 2026-12-16

**PASS · Unity 6000.3.19f1.** Explicit compilation succeeded. The first run exposed seven teardown errors from detaching the prop while its parent was deactivating. After the fix, all 84 PlayMode tests passed in 81.33 s. The [movement fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) checks contact before lift, immediate physics on throw, follow-through, grip while walking, and disabling PlayerGrab during the reach. The 4 kg prop was at least 12 cm below the 0.25 kg prop at 0.32 s and over 5.5 cm lower at rest. The physics anchors stayed level. Maximum wrist displacement from the visible cube faces at 80%, 100% and 125% stature was 2.4, 3.5 and 3.5 cm respectively. Both feet alternated at all three heights.

**Keyboard replay at 50 Hz.** Create a run in NetworkPlayer. Press E at spawn on frame 22, walk with W on frames 78–136, press Enter on frame 168. The previous cube centre jumped from 0.30 to 1.38 m on frame 22. In the new capture it remained at 0.30 m through frame 30. The hips descended 38 cm and the left wrist reached the side before lift. The cube reached 1.12 m on frame 42, dipped to 1.10 m and rested near 1.16 m. Over the first 0.12 s after Enter, the hands moved 32 cm forward and the mesh met the throw trajectory. The arm layer returned to zero by frame 186. A separate run with Enter on frame 28 released during the squat and joined the trajectory by frame 34. `Builds/NetworkPlayer/PlyukhLift-macOS/Lift.gif` shows the previous version on the left.

The local and network variants inherited the same carry settings and GripVisual binding. The prop collider and body remain on the root. The network throw speed override remained 5 m/s and the base speed 12 m/s. Both catch windows remained 0.65 s.

**Mass comparison in NetworkPlayer.** The same cube started 0.66 m ahead in both captures. At 0.32 s after E the 0.25 kg cube was 24.9 cm higher than the 4 kg cube. At 0.96 s the difference was 7.3 cm. `Weight.gif` shows light on the left and heavy on the right at half speed. The prefab keeps its 1 kg default.

**PASS · two local macOS players.** The [prop check](../../Tools/Tests/network_player_prop.py) ran with `--player-prop` on Development build `build_40c44b243464`. On late join the worst wrist error was 0.94 cm on the host and 1.08 cm on the guest. The same cube passed both ways, dropped, was picked up again and landed within 6 mm between peers on a throw. A simultaneous grab gave it to the guest. After the guest left, the host recovered it. This covers loopback on one Mac. Runtime Pipeline was disabled again. The CLI lost its connection during settings reload, then reported 0 errors and 0 warnings on recompilation. Release `build_bc36229377cf` and Development each had 0 build errors and 345 warnings. The launcher opened two release processes.

### Empty Interact and carrying · 2026-12-16

**PASS · Unity 6000.3.19f1.** Explicit compilation succeeded and all 81 PlayMode tests passed in 62.15 s. The [movement fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) covers repeated empty presses, a passer behind a barrier, the visible gesture, expiry, an empty-handed partner and alternating steps while carrying at 0.8, 1 and 1.25 stature. Maximum wrist error was 3.5 cm. The [host case](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) checks a stationary item, a visible inbound pass before contact, actual possession and rethrow.

**Reproduction in NetworkPlayer.** Create a run, move sideways away from the prop using D and hold E. The old ready pose ran for 0.65 s. At full arm weight the signed fore-aft distance between ankles varied by just 3 mm over 26 frames while the player moved at about 4 m/s. The mask had six entries for thirteen humanoid parts. After repairing the mask alone, the same input gave a range of −1.00 to +0.91 m at full arm weight.

In the final two 50 Hz keyboard captures, start with empty hands in one run and pick up the cube with E at spawn in the other. Start D on frame 12. In the empty run hold E for frames 36–115. The catch window opened once and the gesture layer stayed at zero. In the pickup run the layer stayed at full weight through those 80 frames. Both runs had identical vertical and forward foot separation to the millimetre. The comparison in `Builds/NetworkPlayer/PlyukhHands-macOS/Walking.gif` shows empty hands on the left and the cube on the right.

**PASS · two local macOS players.** In Development build `build_fe015742036a`, the `--player-prop` check passed. Both senders waited for the other player's gesture before throwing the same cube. Both catches succeeded, as did drop, pickup, the contested grab and recovery after disconnect. Runtime Pipeline was disabled for release `build_9ee7f8d50990`. Both builds had 0 errors and 345 warnings each including shader variants. The launcher started two release windows. After reconnecting across the settings reload, CLI compilation reported no errors. The clean NetworkPlayer scene resolved the shared mask with arms, fingers and hand IK active, and no mask or controller overrides.

### Plyukh sound · 2026-12-16

**PASS · Unity 6000.3.19f1.** The focused Plyukh run passed 12/12 in 11.55 s and the full PlayMode run passed 79/79 in 79.94 s. The [movement fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) checks walking, jump silence, landing, panting, recovery, disable, sniffing on sight, ledge re-entry and the difference between a missed and a clean catch. Explicit compilation succeeded before the tests and again after restoring Runtime Pipeline settings. One intermediate CLI request lost its response during the settings reload. The Editor finished outside Play Mode in a clean NetworkPlayer scene with the same 0 errors and 25 warnings as at the start.

The shared prefab resolves 24 distinct mono clips and three 3D sources with Doppler and play-on-awake disabled. Rebuilding in a temporary directory reproduced every 48 kHz PCM file byte for byte. Voice, Feet and Body each have their own gain and distance settings. A second recording after softening the running steps and adding a voiced exhale kept the breath audible as the pace increased.

**Replay.** In NetworkPlayer create a run, wait quietly, walk, jump, then sprint back and forth for about seven seconds. Stop and listen through recovery. For the impact, approach a wall squarely at full speed. In `Builds/NetworkPlayer/PlyukhSound-macOS/`, `Plyukh.mp4` pairs a preview camera with the actual game listener, and `Plyukh.wav` contains the stereo mix captured with AudioRenderer. The 26.6 s take includes one landing at 7.76 s, recovery near 16 s, a double sniff at 20.84 s and one stumble with a cry at 22.42 s. Peak amplitude was 0.309 of full scale.

**PASS · two local macOS processes.** In Development build `build_548359427cf5`, the first sprint left from spawn gave a glancing Wall cue in both windows. The direct path to the partner was obstructed at spawn. Moving both players forward about 3 m first gave a clear lane. The host backed away and sprinted into the guest. The host and guest each played exactly one Stumble and Startle on the host rig, followed by a sniff and quiet breathing. Sampling AudioSource changes showed 13 footfalls on the host and 12 on the guest. Each peer follows its displayed stride and picks variations locally. This checks playback events, not four-person loudness or latency across machines.

Development and release `build_ac7eb313f274` each reported 0 errors and 345 warnings including shader variants. Runtime Pipeline was disabled before release. The launcher started two release processes.

### Recovery after sprinting · 2026-12-16

**PASS · Unity 6000.3.19f1.** Explicit compilation succeeded. The focused Plyukh run passed 9/9 and the full PlayMode run passed 76/76 in 60.44 s. [Character fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) · [Host reserve test](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs)

In the final 50 Hz fixture a 6.9 s sprint depleted the normal reserve. Starting 0.62 s after release the chest crossed the high threshold three times in 2.72 s. The head dropped 18.4 cm below rest, the upper gills reached 96% and lateral hip displacement stayed within 7 mm during the deepest breaths. The public effort parameter passed through 0.5 and returned to zero. A second fixture used accelerated drain and slow recovery to check the catch gesture, immediate movement and jumping during recovery. The host test also checked the parameter against the stamina bar.

The NetworkPlayer host repeated five straight sprint segments with four reversals at 50 Hz. The recorded reserve, speed, height and forward travel matched the earlier run frame for frame. From release the bar filled in 4.2 s, including braking. Early intervals between chest peaks were about one second, increasing to nearly three seconds as the stance relaxed. [Reproduction and tuning](Movement.md#после-спринта)

**PASS · macOS loopback.** In Development build `build_941f4b82eb11`, the guest sprinted back and forth along world Z, then rested. The host and guest each observed all eight effort bands and zero. The guest's head dipped to 41.3 cm and 40.9 cm above the controller centre in the two windows. Upper gill motion peaked near 93% on both. The host's own effort stayed zero and its stamina bar remained full. The lowest guest bar sample was 1.7%. Both peers saw the guest return to rest. The breath phase is local. This check covered two players on one Mac.

Release build `build_6326691c6b59` and the Development build both succeeded with zero errors and 345 warnings each. Runtime Pipeline was disabled before the release. The launcher in `Builds/NetworkPlayer/PlyukhRecovery-macOS/` started two game processes. `Recovery.gif` shows the previous version on the left. `Breathing.gif` shows the new pose and a simultaneous close-up. The Editor reported a clean NetworkPlayer scene, the same seven parameters on both animators, synchronization enabled for Exertion and no relevant overrides.

### Plyukh at rest · 2026-12-16

**PASS · Unity 6000.3.19f1.** Explicit compilation succeeded. The final PlayMode run passed 74/74 in 58.54 s. In the 50 Hz fixture the left and right ankle rises were 4.2 and 3.7 cm. At least one ankle stayed within 1 cm of its starting point throughout. Inhale ranged from 0 to 100%, with resting gill motion peaking at 43%.

The [movement fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) tracks chest expansion, gill motion, the loaded ankle, the lifted heel and the controller. With Girth at 60% and GillFan at 100%, the idle shapes cycled independently. The readiness gesture and walking cleared the four channels. A wall hid a partner. Removing the wall triggered the top fins first. A similarly distant second face kept focus on the first, then disabling the first transferred attention. Jumping interrupted the display.

The [Blender source](../../Art/Characters/Creatures/Ochre/PlyukhOchre.blend) and export retain the previous mesh, skin weights, UVs and existing shapes. With calculated shape normals, a single moving pair of gills affected 6,151 normal vectors and produced bands across the chest. Importing the authored normals reduced that to 48 per pair. Repeat the close-up with a partner in motion and check the shaded side of the torso. [Idle playtest](Movement.md#плюх-в-покое)

The first expanded run passed 73/74. At 40 ms per frame the two comparison rigs started different idle shifts after falling, leaving 1.52° of spine difference against a 1° limit. Deferring the idle clock until both landing bends finish kept the existing limit. The focused partial ragdoll rerun passed 4/4.

The NetworkPlayer host repeated a short walk and a seven-second wait at 50 Hz. The pelvis travelled 13.6 cm from side to side compared with 3.8 cm previously. In a separate take a temporary Player approached from beyond the 3.8 m attention range, stopped nearby and walked away. The host briefly fanned all three pairs, tilted its head, leaned back and then resumed quiet breathing. The two camera views in `Greeting.gif` show the same frames. `Idle.gif` shows the previous version on the left.

**PASS · macOS loopback.** Development build `build_0a1a568c1dec` ran a playing host and guest on one Mac. The guest moved sideways until the range exceeded 4 m, waited and returned. Both peers sampled the host for 23 s. On return GillLow crossed 80% about 0.13 s after GillHigh in both windows. The chest completed full cycles, hip travel was 13.8 cm and body yaw stayed fixed. Each peer evaluates attention and breathing locally. Internet latency and a full group of four remain untested.

Release build `build_c8ffc8a294a6` and the Development build both succeeded with 0 errors and 345 warnings each. Runtime Pipeline was disabled before the release. The launcher in `Builds/NetworkPlayer/PlyukhIdle-macOS/` started two game processes. The release includes both comparison recordings. NetworkPlayer remained clean with the effective 3.2 s breath period, 13° heel lift, imported shape normals and no mesh or weight overrides.

### Plyukh gait and gaze · 2026-12-16

**PASS · Unity 6000.3.19f1.** Explicit compilation succeeded. The focused Plyukh run passed 4/4. The full PlayMode run after blending the gaze with Blink passed 71/71 in 68.61 s, including the two ragdoll wall cases. NetworkPlayer resolves the ochre mesh with the existing five shapes and LookRight, LookLeft, LookUp and LookDown. The scene remained clean. [Character tests](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs)

The [gait fixture](Movement.md#как-узнать-плюха-по-шагу) starts two actors on the same frame and disables PlyukhGait on one. An earlier comparison used different clip phases and measured a spurious 8.3 cm discrepancy. At matching phase the maximum planted left ankle difference rounded to 0.000 m, the free foot swung out by 7.7 cm and the upper chest added up to 9° of local rotation. The controllers travelled together. This compares the two poses at contact, without measuring absolute foot sliding.

The NetworkPlayer host in the Editor repeated a 50 Hz input sequence with the component off and then on. Walk, jog, turn 90° and release. At 1.68 m/s the lateral travel of the pelvis increased from 7.5 to 16.4 cm. At 4 m/s it increased from 7.7 to 13.7 cm. For the close-up a temporary second Player walked across the host's field of view. The eyes led the head in each direction. The fixture also checked that jumping clears all four eye shapes.

**PASS · macOS loopback.** In Development build `build_0cf8f7abd203` the guest joined the host and stepped about 1.1 m to the side using MoveRpc. Both windows saw the host turn its head toward the guest. The local X component of the host's head direction was −0.305 and −0.312, with LookLeft weights of 31.7% and 31.3%. Body yaw stayed at 90° in both windows. To reproduce, start a run, join by IP from the other window, move the guest sideways at the spawn point and wait for both players to stop. Gaze is cosmetic and evaluated independently. Simultaneous targets and internet latency remain untested.

Release build `build_3bd035a1081c` and the Development build both succeeded with zero errors and 345 warnings each. The release report includes Sentis shader warnings. Runtime Pipeline was switched back off before the release. The launcher started two game processes. The release folder `Builds/NetworkPlayer/PlyukhGait-macOS/` contains `Два окна.app`, `Gait.gif` and `Gaze.gif`. Both comparisons show the original pose on the left and the new pose on the right.

### Stride and support · 2026-12-16

**PASS · Unity 6000.3.19f1.** Explicit compilation succeeded. The final PlayMode run passed 69/69 in 56.01 s, including the two local ragdoll wall tests. The previous intermittent wall failures remain a regression watch. In the first expanded run (68/69), a small hanger's wrist sat 20.7 cm below the lip. Scaling about the grip brought both opposite-size rescues within tolerance. The focused rerun passed 2/2. [Movement fixture](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs)

| Check | Result |
|---|---|
| Release sprint on level ground | 0.907 m at 10, 20 and 40 ms per frame. Full reversal travelled 0.700 m before changing direction. |
| Cadence from the Animator cycle | At 0.7 m/s, 1.94 steps/s. At 4 m/s, 4.09, 3.57 and 3.08 steps/s for 80%, 100% and 125% stature. The capsule travelled the same distance at each size. |
| Carry and release the 60 cm cube | Worst wrist offset from the requested side plane was 3.5 cm across the three sizes. The upper layer faded out and the cube regained physics on release. |
| Rescue across stature extremes | Hanging wrist 1.6 cm below the lip at 80%, 3.4 cm below at 125%. Closest hand gap during the pull was 12.5 cm for a large helper and 7.8 cm for a small helper. |

For the side comparison, the NetworkPlayer host issued the same MoveRpc sequence at 50 Hz before and after the changes. Start at normal speed, sprint, reverse, jump, then release after landing. At 60 ms into the reversal, yaw changed by 11.9° versus 92.4° previously. During the first five grounded frames the maximum height of the lower ankle fell from 28.7 to 20.8 cm. These measurements track the bones. Inspect the skin and fingers separately. [Playtest plan](Movement.md)

Development build `build_c7b5e777d582` ran on macOS loopback. The two-process `--characters` test passed. Both windows measured the same walk/run weights at normal input (39.5% and 60.5%). Host and guest measured the guest jump at 1.189 and 1.184 m. Camera isolation, sprint, focus loss and rebinding to a new run passed.

The `--player-prop` regression passed a late join with the cube held, both passes, independent satiety, release and pickup, a throw, contested pickup, guest disconnect and host recovery. The two landing positions were within 6 mm of each other. These runs used the default rig size on one Mac.

Release build `build_1d23d3434644` succeeded and its launcher opened two game processes. Both builds reported zero errors and 345 shader warnings each. Runtime Pipeline was disabled after the diagnostic build. The local release and comparison recordings are under `Builds/NetworkPlayer/Footing-macOS/`. In `Stride.gif`, `Turn.gif` and `Landing.gif` the original is on the left. The latter two clips show slow motion.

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

To reproduce, start NetworkPlayer as the host. With the spawn camera unchanged, move right with D up the ramp. Stop at the rear wall, then move about 3 m with W across the upper platform. Use A to walk towards the exposed edge overlooking the starting area. In the [current version](#ramp-and-edge-movement), release movement as the character looks down and back away with D. Repeat with the cube or run off and press Space just past the lip. For a downhill run, return to the ramp before heading back to spawn.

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
| T01 | R03, R06 | Pure inheritance. Exercise all valid parent pairs with repeatable seeds and validate resulting alleles. For the trial AA/Aa/aa model, check forced outcomes and distributions over many trials. | [PASS · original pairs](#first-evolugen--2026-12-16) and [all ordered proportion pairs](#opposing-proportions--2026-12-22) |
| T02 | R03, R06 | Pure inheritance. An unexpressed recessive allele is passed on and manifests in an offspring. | [PASS · ordinary recessive arms](#first-evolugen--2026-12-16) and [hidden opposing variants](#opposing-proportions--2026-12-22) |
| T03 | R03, R07 | Rules and in-world pickup. Mutate the intended creature once. For the trial single-allele mutation, exactly the selected allele changes. | [PASS · random spores](#random-spores--2026-12-16) |
| T04 | R04, R05 | Recalculate the same phenotype twice and in different configuration order. Check stable slots, flags and modifiers. Apply the agreed slot conflict rule. | [Partial · gameplay factors and 625 size combinations](#opposing-proportions--2026-12-22) |
| T05 | R05, R11 | Change maximum HP and stamina and verify current values stay in range. [P] Check the agreed response to a higher maximum. | NOT RUN |
| T06 | R03, R08 | Mutate a parent after conception and verify the offspring retains the original result. | [PASS · independent snapshots](#nest-and-inheritance--2026-12-21) |
| T07 | R07–R10, R12, R13 | Repeat mutation use, reproduction, death and deposit requests at the game authority. Each valid operation applies once. | [Partial · spores](#random-spores--2026-12-16) and [conception](#nest-and-inheritance--2026-12-21) |
| T08 | R12 | Two participants attempt to pick up the same prop simultaneously. Verify both processes report one item ID and one holder. After a normal release, the other player can pick up that ID. Repeat with a remote client holding the item and a second client observing. Disconnect the holder while the host stays. The host and remaining client must see exactly one free item with the original ID. Have the remaining client pick it up and verify both processes agree on its ID and new holder. | [Two remote contenders](#p12--network-pickup-on-loopback) · [Prototype0 prop in NetworkPlayer](#p12--testprop-and-playerhud-in-networkplayer) |
| T09 | R08–R10 | Show the sender before consent. Confirm one egg and reject another player's use and duplicate replies. Repeat with reciprocal invitations. Check private inspection, both parents, exact child, partner continuity, death during selection and a fresh founder. | [PASS · local host and guests](#world-eggs-and-rebirth--2026-12-21) |
| T10 | R09, R13 | Compare inherited lifespans, extend one, change host and reach the [final limit](SPEC.md#старость-и-долголетие). Verify a new founder with and without eggs, one charge even at simultaneous zero HP, lineage history, simultaneous deaths and no return after defeat. | [Partial · zero HP](#world-eggs-and-rebirth--2026-12-21) |
| T11 | R08 | Competing partners, refusal, cancellation, timeout, leaving and stale replies produce no offspring. Any two distinct players can consent. | [PASS · three processes](#nest-and-inheritance--2026-12-21) |
| T12 | R08–R10 | Disconnect or kill the invited partner before consent, then repeat after acceptance. After conception, the sender can still choose rebirth alone while the run continues. Check that departure of the owner never reassigns the egg. | [Partial · partner departure before and after consent](#world-eggs-and-rebirth--2026-12-21) |
| T13 | R09, R13 | Exhaust population as deaths or births are pending. One loss outcome reaches all players, with no later birth or respawn. | NOT RUN |
| T14 | R01, R04, R06–R08 | Inspect actual peer data, logs, lobby metadata and UI. Hidden alleles stay private while expressed adult appearance agrees. Offspring traits remain hidden. | [Partial · public expression and owner copies](#opposing-proportions--2026-12-22) and [nest privacy](#nest-and-inheritance--2026-12-21) |
| T15 | R01, R02 | Real Steam accounts in the target build. Private lobby, invitation/join, roster, readiness, host starts one map, four independently controlled characters, shared state. Try a late join and disconnect a client. Exercise host loss and verify that each player's saved progress carries over when another participant hosts a fresh world. [Procedure](#host-exit-and-local-player-progress) | [Partial · LAN profiles and host loss](#character-profiles--2026-12-21) |
| T16 | R01, R12 | Introduce and record measured RTT and packet loss. Example diagnostic conditions are 100–150 ms RTT and 1–2% loss. Move, interact concurrently, drop and deposit. Verify convergence with one item and one credit. | [PASS locally](#guest-movement-and-loss--2026-12-21) · Steam pending |
| T17 | R01–R14 | Play for 30–60 minutes on four separate Steam accounts. Traverse both biomes, use the nest, mutate, reproduce and rebirth across several generations. Trace a harmful allele to its visible effect. Record players' interpretation and choices separately. | NOT RUN |
| T18 | R03–R05, R07, R14 | Designer adds a gene and an evolugen using supported effects and edits biome spawn rules. Artist attaches a cosmetic using the shared rig contract. Verify the resulting behavior in play without editing gameplay code. | NOT RUN |

### Host exit and local player progress

For T15, record two distinct characters and a change to the shared nest. Include a playable descendant with a known parent and a visible inherited trait. Exercise normal host exit and abrupt host loss. The remaining players return to the menu with a reason. Restart the game and let a former guest host a fresh run without one of the parents. Check identity, appearance, trait behavior and lineage against the last confirmed saves. Check T14 privacy. Verify initial stores and population viability, fresh spore availability and empty hands. Repeat with the same host and roster to confirm the reset is independent of host changes. [ADR-030](../../Decisions.md#adr-030--characters-and-lineage-across-sessions)

**T15 egg storage and reset · PARTIAL.** [PlayMode](#world-eggs-and-rebirth--2026-12-21) covers nine eggs for one owner and a same-host restart. The [LAN profile check](#character-profiles--2026-12-21) covers a changed host and an unused egg. The Steam check remains pending. Have A send nine successful invitations and B send one in return. Check after each acceptance that the sender gains one egg, earlier eggs remain available and the partner’s count stays unchanged. Nine is a sample count. Check that the implementation imposes no gameplay cap. End the run with nine and one unused eggs. Repeat the host exit and restart cases above. Both players must start with zero eggs and retain their confirmed characters. In a separate run, confirm rebirth before host exit and verify that the descendant and both parent links survive the restart. [ADR-037](../../Decisions.md#adr-037--unlimited-eggs-within-a-session)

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
