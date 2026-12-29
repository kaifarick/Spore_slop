# Prototype testing

## Hatching and inherited traits

**2026-12-29 · NetworkPlayer, Unity 6000.3.19f1 on macOS.** [Recording with game audio](Art/Playtest/Hatching.mp4) · [Shell opening](Art/Playtest/Hatching.jpg) · [Trait reveal](Art/Playtest/Inheritance.jpg) · [Player guide](Generations.md#как-узнать-что-передалось). Build the local [EggRun fixture](#physical-eggs) and choose a new output directory per replay. The HATCH option gives the four test parents specific pairs before conception. Standard inheritance and group consent still run. The two-player case uses unmodified founders.

```sh
LEAF_TEST_CLUTCH=1 LEAF_TEST_HATCH=1 python3 -B Tools/Tests/network_eggs.py Builds/DawnTrial/Group.app Builds/DawnTrial/four --profile 3
LEAF_TEST_CLUTCH=1 LEAF_TEST_HATCH=1 LEAF_TEST_DROP=1 python3 -B Tools/Tests/network_eggs.py Builds/DawnTrial/Group.app Builds/DawnTrial/three --profile 3
LEAF_TEST_PAIR=1 python3 -B Tools/Tests/network_eggs.py Builds/DawnTrial/Group.app Builds/DawnTrial/two --profile 3
```

**Final local checks.** All three passed under the simulated 140 ms RTT, ±10 ms jitter and 2% packet loss profile. Four clients received the same public lists. The first Longsnout had gills and amplified long arms. The second had gills, a heavy belly and long arms. The two other children had running fins with either belly or long arms. Every child matched the ID selected before the transition. The cancellation showed no child data. A fourth player leaving before the vote completed reduced the recap to three after renewed consent. In the pair, both children had empty trait lists. Approaches and some grips are scripted. No Steam or human group session was run.

**Picture and sound.** Captured 370 frames at 800 × 500 from the first guest, timed by actual frame delivery. Recorded the Unity listener mix at 48 kHz on that client. The 12.4 s file has one audio track. Peak before encoding was 0.404 of full scale. The fixture used a temporary capture component, removed from Assets after building. Changed the initial shell spread and staggered breath cues after reviewing the first take. Moved the roster to the less occupied side of the screen and delayed it until after the first stretch. Check legibility in motion with friends.

**Editor.** The original recap used a different time source from the shell animation. The initial focused test missed the trait row. The revised test passed after synchronising both to game time. Final PlayMode results were 20 passes across 18 distinct tests, filtered by OffspringOfMutated, Hatch, Egg, PlyukhSound, MutationPose and Fresh. Included hidden opposing variants, ×2 for matching copies, disabled abilities, movement during the birth, removal of six collider-free pieces and current-body traits on L. The original Console was clear. The first Development build reported 345 warnings. The final build and explicit recompile had zero errors and warnings. After the last test the Console had zero errors and two missing-font warnings from UnityEditor.EditorGUI while starting editor handles. Neither warning appeared in any of the final standalone player logs. Verified all three audio references and the unchanged five-second timer on NetworkForage. Restored automatic ticking to off and left the only scene clean and stopped.

## Group rebirth

**2026-12-29 · NetworkPlayer, Unity 6000.3.19f1 on macOS.** [Rules](SPEC.md#общий-финал-у-гнезда) · [Disconnect options](Generations.md#если-друг-отключился) · [PlayMode](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) · [Local network fixture](../../Tools/Tests/EggRun.cs). The personal-clutch and physical-egg results below describe the earlier individual transition.

**PlayMode.** Passed 15 distinct cases across Egg (5), NestBuild (5), Fresh (3), OffspringOfMutated (1) and NestCountdown (1). The single-host tests press the egg controls, check that a lone vote has no deadline and invoke the private world switch separately for birth and cleanup. The countdown and agreement checks use separate processes. The initial and final Editor Console each showed zero warnings and errors. Final explicit recompile and local Development build succeeded with zero warnings and errors. Restored automatic ticking to off. NetworkPlayer was the only open scene, stopped and clean.

**Standalone replay.** Follow the [temporary build steps](#physical-eggs) with a new result directory for every run. The two Runtime Pipeline options stay off. Profile 3 simulates 140 ms RTT, ±10 ms jitter per direction and 2% packet loss.

```sh
LEAF_TEST_PAIR=1 python3 -B Tools/Tests/network_eggs.py Builds/FlockTrial/Group.app Builds/FlockTrial/pair --profile 3
LEAF_TEST_CLUTCH=1 python3 -B Tools/Tests/network_eggs.py Builds/FlockTrial/Group.app Builds/FlockTrial/crew --profile 3
LEAF_TEST_CLUTCH=1 LEAF_TEST_DROP=1 python3 -B Tools/Tests/network_eggs.py Builds/FlockTrial/Group.app Builds/FlockTrial/drop --profile 3
LEAF_TEST_PAIR=1 LEAF_TEST_DROP=1 python3 -B Tools/Tests/network_eggs.py Builds/FlockTrial/Group.app Builds/FlockTrial/pairdrop --profile 3
```

**Pair.** Each player issued and accepted an invitation. The fixture placed each egg in the other player's grip. Each courier deposited it. After the first vote the parent stayed in play and helped with the other egg. Both players reached generation two with the correct parents, six fresh supplies, a new fruit and no previous eggs or nest. The final guest link lost 25 of 917 packets.

**Four players.** The host arranged nine conceptions and gave one courier the eggs in reverse order. Counts were 3, 2, 1 and 3. A change of nearest partner originally invalidated B. Separated the choice ticket from the invitation. On replay, only the owner saw [egg 4 rise](Art/Playtest/Flock-choice.png). Reopening withdrew that vote. Choosing egg 6 and reaching [three ready](Art/Playtest/Flock-three.png) left everyone unchanged. Tested [the countdown](Art/Playtest/Flock-all-0.png), G, renewed agreement, stepping out, five fresh seconds on return, and each actual ID against its selected child. Checked [the next run](Art/Playtest/Flock-dawn-1.png) in all four views after resetting the camera at the beach and removing overlapping messages. Guest RTT samples were 183, 300 and 284 ms. Guest links lost 34/1574, 31/1254 and 27/978 packets.

**Leaving.** After a fourth player left at three votes, the remaining three kept six eggs, lost their votes and confirmed again. B reopened egg 6 for its owner. All three received the selected descendants. Separately, a guest quit during a two-player countdown. The host retained the parent and one egg. Confirming again and waiting past five seconds produced no birth.

**Two passes.** Run the same launcher without the scenario variables. All four saw egg 27 through two throws across the gap. After the carrier left, it dropped once. The fixture positioned the survivors and loose egg at the nest. A friend picked it up and delivered it. Only the owner could browse. One vote left the three players in generation one without a deadline.

**Scope.** These are scripted local checks with staged movement. The long return on foot, human reactions, Steam, host loss during the transition and persistent cross-host profiles remain unverified in this pass. The separate Runtime Pipeline scripts for generations and lineage were updated and syntax checked only.

## Personal clutches

**2026-12-29 · NetworkPlayer, Unity 6000.3.19f1 on macOS.** [Rules](SPEC.md#одно-гнездо-на-стаю) · [Scripts](../../Tools/Tests/EggRun.cs). Use the same Development build as [physical eggs](#physical-eggs). Select the extra scenario with the environment variable below. Use a new directory for each replay.

```sh
LEAF_TEST_CLUTCH=1 python3 -B Tools/Tests/network_eggs.py Builds/ClutchTrial/Group.app Builds/ClutchTrial/crew --profile 3
```

**Mixed delivery.** Two players competed for the location, then completed the same nest. All four saw empty marked sections. To isolate ownership, the host arranged nine conceptions across four players and put the eggs directly in one courier's grip in reverse order. The courier deposited each through NetworkNest. Compared the four layouts to 1 mm, counted four meshes and four tints, and verified the travelling mesh matched the delivered one. The four counts were 3, 2, 1, 3. Only player 1 saw egg 4 rise on B. After Y egg 4 was gone and egg 6 moved to the middle. After player 3 left, four live eggs remained for players 0 and 2. Reviewed the game cameras and moved captions outward with pointers after the first views covered the nearby shell and the local face.

**[Four-player view](Art/Playtest/Clutches.png).** Passed on a direct connection and with simulated 140 ms round trip, ±10 ms jitter per direction and 2% loss. The final delayed replay also checked all four owner labels and counts on every screen. Guest RTT was 150, 283 and 284 ms. Close to the centre, looking horizontally can put a section below the viewport or behind a body. Turn or tilt down to see the rim. The number of delivered eggs remains visible in the owner's nest prompt when available. Check with friends whether a label near a character's feet reads as a clutch or a player name.

**PlayMode.** Passed 15 distinct cases across Egg (5), NestBuild (5), Fresh (3), OffspringOfMutated (1) and NestCountdown (1). Added checks for an empty marked rim only after completion, the same mesh at delivery, nine eggs inside one section, an empty section for the new body and removal of the rim and labels at shutdown. The physical checks include throwing, recovery from the sea, stale deposit, selection, ageing and reset. The Fresh filter also picked up a shoulder carry control case.

**Pass and recovery.** Without the extra environment variable, the same Development build played two throws across the gap on profile 3. Egg 27 retained player 1's pattern. The carrier saw the owner's number, player 3 disconnected while holding it, player 2 picked it up and used Q, and only player 1 could inspect and hatch. Measured guest RTT at the second catch was 150, 300 and 166 ms. The transport dropped 81 of 3,366 datagrams. The return to the nest uses staged positions. Local scripted sessions, without Steam or human players. Final build, recompile and Editor Console were free of errors and warnings.

## Free nest placement

**2026-12-29 · NetworkPlayer, Unity 6000.3.19f1 on macOS.** [Rules](SPEC.md#одно-гнездо-на-стаю) · [PlayMode](../../Assets/_Project/Tests/PlayMode/NestConstructionTests.cs) · [Four local players](../../Tools/Tests/EggRun.cs).

**On foot.** The first grass bundle came to rest behind the log. From (1.79, −3.62) the character stood on the log and missed the bundle 51 cm ahead. Moved its start to (3.2, −1.47) on open sand, keeping normal reach. The host then walked from spawn to the actual starter fork, picked it up, chose a place with Q twice, walked to the grass and carried it back to finish. No item or actor teleport in this case.

**Placement.** The five NestBuild tests passed. The arch, clearing, northern path and crown had usable ground. The channel, gap, unsupported rim and obstruction failed placement. Checked N, G, drop during preview, item identity, duplicate material, delayed revision, remote target, retrieval of the foundation, sea recovery and restart. In the grass-first case an egg conceived before building could only be deposited at the new location. Egg passed 5/5, Fresh 3/3, OffspringOfMutated and NestCountdown 1/1 each.

**Network.** Replay the macOS development fixture as [below](#physical-eggs) with a fresh output directory for each run. The current fixture also tests free placement. The host confirms the camera preview in the clearing. A guest submits the same empty revision for a different location. All four must see one fork and the guest must still hold the grass. The guest completes it. Two pieces disappear and the other four remain. Then pass an egg across the gap, disconnect the carrier, deliver the egg with another player and hatch as its owner. The harness stages positions for these events. This does not measure continuous multiplayer travel or enjoyment on repeat visits.

**Observed.** Both the direct connection and the simulated 140 ± 10 ms profile with 2% packet loss passed. All four saw the centre at (2, 0, 1) and the same egg, network ID 27. After moving the grass, the delayed replay again passed. Guests measured 150, 284 and 166 ms RTT at the second catch. An earlier diagnostic sent a point directly and did not verify the preview. The replay uses the host's normal held-item action for both presses. ReachAndPush passed 6/6 and HostWalksLongRoute 1/1 after the move. Across the focused runs 22 distinct PlayMode cases passed. A recompile timed out after refreshing the scene. The next compile completed with zero errors and warnings and the test runner confirmed the new walking test by name. The development build reported 345 shader warnings in ConvGeneric and Hidden/Sentis, zero build errors.

## Physical eggs

**2026-12-29 · NetworkPlayer, Unity 6000.3.19f1 on macOS.** [Rules](SPEC.md#личное-перерождение) · [PlayMode](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) · [Four local players](../../Tools/Tests/EggRun.cs).

**First assembly pass.** 386/396 PlayMode passed in 435.72 s. The initial egg appeared 90 cm from the parent, beyond the network prefab's 49 cm forward box plus 17 cm shell radius. Reduced the initial offset to 59 cm and retained the ordinary grab reach. Eight other cases used the first MeshCollider below BrineRun for the ramp. The nest arch now comes first, so SetRolling explicitly uses Ground. The camera test found the same arch mesh both in gameplay physics and in the local scenery set. Removed the redundant camera entry. Both posts retain collision and the opening stays clear.

**Reruns.** Egg passed 5/5 including the new mixed-clutch case. E picks up and drops, throwing restores collision, going below the recovery limit preserves the same object, proximity and stale Q cannot deposit, and leaving cancels inspection. Out-of-order delivery skips travelling eggs. Hatching releases a sibling held by a different body. BoulderHill passed 7/7, CameraClearance 3/3, ReachAndPush 6/6 and ShoreContact 3/3. These targeted runs covered all ten initial failures. The full assembly was not repeated.

**Final checks.** Passed 27 distinct PlayMode cases across the reruns, including FreshHostGrants, OffspringOfMutated and NestCountdown. EditMode passed 38/38. The last compile had zero errors and zero warnings. Verified a single prefab registration, matching grip references, an imported hash of 1360226762, four remaining camera decorations without gameplay colliders and no unsaved scene edits. The initial Console was clear. The final Console reported zero errors and the expected damaged-profile recovery warning from the EditMode test. Left Play Mode stopped with temporary ticking off.

**Standalone replay.** For a local development build only, copy [EggRun.cs](../../Tools/Tests/EggRun.cs) into `Assets/_Project/Tests/`, outside the PlayMode assembly. Recompile, build NetworkPlayer for StandaloneOSX with Development enabled, then move the temporary source and meta out of Assets and recompile. Both Runtime Pipeline switches stay off. [The launcher](../../Tools/Tests/network_eggs.py) needs a fresh output directory for each run.

```sh
python3 -B Tools/Tests/network_eggs.py Builds/EggTrial/Group.app Builds/EggTrial/clean --profile 0
python3 -B Tools/Tests/network_eggs.py Builds/EggTrial/Group.app Builds/EggTrial/delayed --profile 3
```

All four processes agreed on a single egg, network ID 21, through two catches across 3.5 m, an interrupted hold and a new pickup. Slot 1 invited the host on the upper ledge. The host picked up the resulting egg, passed it back, then the owner threw to slot 3. Disconnecting slot 3 dropped it. The fixture placed the survivors and loose egg at the arch. Slot 2 picked up and deposited it on behalf of slot 1. Only slot 1 could inspect and hatch generation two. Commands used the same player methods as live input. The first staging attempt put a loose egg over the gap and it fell to the lower shelf before pickup. The passing runs pick up where it spawned. The control lost 0/3064 datagrams. With 140 ms added round trip, ±10 ms jitter per direction and 2% simulated loss the links dropped 74/2970 datagrams. Build succeeded, zero errors and 345 warnings from Unity inference shaders. This covers local scripted play, without Steam, a continuous walk back or a human group. The optional Runtime Pipeline generation and profile launchers were updated for explicit delivery but were not run to completion.

## Nest site study

**2026-12-29 · [Nest proposal](NestBuilding.md) · [Interactive comparison](NestSites.html).** Offline geometry and document checks only. The [NetworkPlayer](../../Assets/_Project/Scenes/NetworkPlayer.unity) ground collider points to [Clearing.asset](../../Assets/_Project/Models/BrineRun/Clearing.asset), 2,101 vertices and 3,367 triangles. Decode the first three floats of each 56-byte vertex and map local (x, y, z) to world (100x, 100z, −100y). Sample top triangle height in XZ using the [previous clearance test](#sandbox-terrain-survey). Of the 0.25 m grid samples, 11,821 pass. The shortest paths reproduce the four [island crossing results](#island-crossings) to 0.01 m. The existing nest snaps to (−2, −3.75), the northern candidate is (24, 12). At both sites, 1,961 terrain samples at 0.10 m spacing inside a 2.5 m radius varied by less than 0.01 m in height.

| From X, Z | Arch, ground only | North, ground only | Arch with estimated den walls | North with estimated den walls |
|---|---:|---:|---:|---:|
| Clearing (−2, 3.75) | 7.50 m | 29.42 m | 7.50 m | 29.42 m |
| Shelf (17.25, 0) | 30.44 m | 15.09 m | 30.44 m | 15.38 m |
| Crown (37.5, 0.5) | 53.82 m | 21.78 m | 54.26 m | 21.78 m |

For the last two columns, exclude three earlier den wall bounds in XZ expanded by 0.30 m on every side. The original bounds are (17.89–20.67, 5.93–7.12), (18.17–20.88, 9.44–10.38) and (15.69–16.54, 8.46–10.12). The arch-to-north trip changes from 33.70 to 34.13 m. These are horizontal path estimates. They omit the roof, other colliders, traffic, jumps, carrying and camera clearance. The map uses the second estimate over a previous overhead view. Nine condition and origin combinations passed a Node check with a minimal DOM against the path data. No browser rendering, live Editor, PlayMode or player study in this pass.

## Expedition length study

**2026-12-29 · [Proposed pacing](ExpeditionLength.md#сколько-времени-съедает-последнее-яйцо).** Independent design calculation only. For each party size n = 2, 3, 4, enumerate all (n − 1)ⁿ choices with one distinct invitation per owner. Each owner chooses any other participant. Assume consent. For each choice, assign a round to every invitation. Reject simultaneous invitations sharing either participant. Keep the smallest feasible round count. Reciprocal invitations are separate.

All 90 choices checked. The pair needs two rounds in its only case. All eight trios need three. For four players, 9 of 81 choices need two, 60 need three and 12 need four. These are counts of possible choices, not player frequencies. At two hypothetical minutes per round plus six minutes to return and reveal, closing takes 10, 12 or 14 minutes. With 7 + 12 + 8 minutes of setup, search and play, totals are 37, 39 or 41. At one minute per round all three endings fit within ten minutes. No Unity, Steam, player timings or actual handoff tested. [Planned checks](ExpeditionLength.md#как-выбрать-после-плейтестов).

## Expedition resumption study

**Historical alternative.** [ADR-088](../../Decisions.md#adr-088--free-travel-and-aging-across-islands) selects a fresh island and free travel. The following model examined resumption of a saved world. Its checks are separate from T15.

**2026-12-29 · [Design model](HostContinuity.md).** An independent rule simulation covered 39 combinations. For each initial party of 2, 3 or 4, enumerate every nonempty proper subset of returning players and try each returner as the host. This gives 2, 9 and 28 cases respectively. Start with everyone ready, reopen, reject a write with the prior authority and revision, clear readiness and reject a partial ending. Reject a roster change with a missing consent. A sole returner needs a new partner in this proposal. Once all continuing players agree to the roster, require fresh readiness and a separate egg per owner. Reject another owner's egg, accept one valid group ending and reject repeat delivery as a new ending or a restart of the finished run. All assertions passed.

Two independent copies at revision 42 each accepted the same update. A shared record with a revision check accepted it once. This models competing writes only. Real storage, Steam, Unity, reconnection, player identity, disclosure of private data and recovery after a crash remain untested. [Existing host-exit test](#host-exit-and-local-player-progress).

## Arch and crab contact

**2026-12-29 · Windows, Unity 6000.3.19f1.** The active NetworkPlayer scene was clean. The Editor reported zero errors and zero warnings before the change. All three new [ShoreContact tests](../../Assets/_Project/Tests/PlayMode/DenCoverTests.cs) reproduced the issues. The player crossed the carapace to x = 20.34 m and the seaward post to x = −6.36 m. Circling a frightened crab produced a peak turn rate of 570°/s and a jump of 570°/s between frames.

After explicit recompilation, ShoreContact passed 3/3 in 4.56 s. Walk into both supports and through the middle using the player’s CharacterController. Walk into the carapace, pick up at contact, release, and verify that the walking collider switches off and returns on landing. Circle the crab by the cave for 3.8 game seconds. The crab must continue to turn, stay below 250°/s and change speed by less than 90°/s between sampled frames. The tracking setting is 215°/s with 1350°/s² acceleration. The grip has its own turning limits.

The final local host run covered 25 distinct passing PlayMode tests. In addition to ShoreContact, DenCover passed 4/4 in 9.04 s, SaltBay 13/13 in 33.76 s, Habitat 4/4 in 10.63 s and SpringLeafCrab 1/1 in 5.10 s. Verified the saved Arch collider, shell and grip references, kinematic body and single registered crab root. The full suite, a remote guest and a visual playtest were outside this pass.

## Multiple animal habitats

**2026-12-29 · Windows, Unity 6000.3.19f1.** [Placement guide](SaltBayNature.md#зоны-обитания) · [ADR-082](../../Decisions.md#adr-082--multiple-animal-habitats) · [PlayMode tests](../../Assets/_Project/Tests/PlayMode/HabitatTests.cs). The opening Console retained one warning from a deliberate damaged profile check. Explicit recompilation completed without diagnostics.

**Habitat passed 4/4 in 11.25 s.** The first attempt to double the original beach population found just one valid home. The second grid point was on higher terrain. The revised search tries more sites, rotates the den, and samples the actual wall supports and stone. On the saved terrain, temporarily setting both counts to two produced two walkable crab homes and two grazers. Feeding the second crab left the first unaffected.

Another fixture duplicated the beach, added a pasture through Configure, supplied one rotated child home and disabled a spare zone. Six distinct network objects lived in four active areas. Two crabs shared one beach survey. One stayed in the player's hands while a simulated shell impact on the other's stone triggered Listen on that crab alone. Only the approached grazer warned. Reset released the grip, restored each home and kept the same objects. An undersized 2 × 2 m pasture requested three animals and placed one with the expected warning. Moving both original areas still passed.

**Regressions.** Bodun passed 23/23 in 84.98 s, SaltBay 13/13 in 36.74 s, DenCover 4/4 in 8.88 s and SpringLeafCrab 1/1 in 5.26 s. The Bodun filter includes its own leaf check. All 45 distinct PlayMode cases passed on the local host. Read-only probes compiled both authoring scripts and verified the scene references, unique registered prefab hashes, separate network roots, grip, cave, rock, six cache slots and damage. A remote guest, populated-map profiling, procedural terrain and the full suite were outside this pass.

## Habitats and charge damage

**2026-12-29 · Windows, Unity 6000.3.19f1.** [Rules and map controls](SaltBayNature.md#зоны-обитания) · [ADR-081](../../Decisions.md#adr-081--animal-habitats-and-charge-damage) · [PlayMode fixtures](../../Assets/_Project/Tests/PlayMode/HabitatTests.cs). The opening Console retained one warning from a deliberate damaged profile check. Explicit recompilation succeeded with zero errors and warnings.

**Moving homes.** HabitatMove passed 1/1 in 7.51 s. Restarted a host with both homes translated and rotated on an isolated flat patch of the loaded map. A 14 × 6 m beach turned 90° kept its cave, rock and cache in local coordinates. The collector ignored a rock outside the smaller area. On a 4 × 6 m pasture at −35° the visitor provoked a 3 m charge to the forward boundary. The grazer returned and both animals reset to the new homes. On the original map SaltBay passed 13/13 in 37.49 s and DenCover 4/4 in 9.83 s, including shell collection, transfer, feeding, sightlines and carrying through the cave.

**Attack.** The first Bodun run passed 20/21. The old jump test cleared the horns but came down on the newly active back. Kept that timing as a damaging contact and tested a clean jump separately. Bodun then passed 23/23 in 86.45 s. Direct hits, grazes, flank contact, a late jump and armour each incurred one 10 HP loss. A clean jump, standing against the grazer, warning and recovery were safe. The owner received the new health through NetworkPlayerVitals. A fatal hit triggered a single replacement with full health.

**Final checks.** Clay passed 18/18 in 34.03 s, bringing the focused PlayMode total to 59 distinct passing tests. EditMode passed 38/38 in 2.66 s. Both authoring scripts compiled in read-only probes. The saved NetworkPlayer scene pointed at NetworkForage with both habitat markers, one network root, the configured damage and all eight den references intact. The original PlyukhDebug scene remained clean. This pass did not include a standalone build, a second client or the full PlayMode suite.

## Step and ramp support

**2026-12-29 · Windows, Unity 6000.3.19f1.** The [25 cm stair trial](#jump-and-stairs) passed before the [rock edge fix](#island-jump-routes). The later rim check could discard a real step when the rounded capsule reached a riser before its centre. At 60 Hz with 42% input, both failures had CollisionFlags.Below. The centre was 9.21 cm above the floor on entry to the ramp and 12.90 cm above it on the first step. Both exceeded the 8.5 cm flat-ground probe tolerance.

[PlayerMovement](../../Assets/_Project/Scripts/Player/PlayerMovement.cs) now checks the same walkable static surface and remaining step allowance when resolving a rim and following a descending tread. A grounded player may stop partway up a step. Only movement can trigger the descent correction. A jump or an existing fall cannot borrow the previous tread. No change to the 27 cm step offset, 45° slope limit, physics assets or jump timing.

**PlayMode.** Both failures reproduced before the change. The final WalkWithoutJump filter passed 3/3 in 11.51 s. [PlyukhDebug](../../Assets/_Project/Tests/PlayMode/PlaytestSceneTests.cs) covered both directions on the ramp and stairs at 60 Hz with 42% input, 144 Hz full input and 30 Hz sprint. The new [riser test](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) stops on a 25 cm step and retreats. CharacterMovementTests passed 153/153 in 92.32 s and ShoulderRide 17/17 in 19.52 s, including missed and successful rock landings. Together the three filters covered 172 distinct cases. EditMode passed 38/38 in 1.95 s. The initial Editor Console was clean and the explicit recompile reported zero warnings or errors.

**Live input.** In [PlyukhDebug](../../Assets/_Project/Scenes/PlyukhDebug.unity) a temporary virtual keyboard sent W and S through LocalPlayerInput with the camera turned 6° across the route. Each direction started separately. The stairs rose 1.00 m and the ramp 1.60 m. No airborne frames on stairs (213 up, 210 down) or ramp (348 up, 305 down). No standalone or separate network clients in this check.

## Animal interactions

**2026-12-29 · Windows, Unity 6000.3.19f1.** [Rules](SaltBayNature.md#краб-собиратель) · [Decision](../../Decisions.md#adr-080--handling-animals-and-provoking-a-rush) · [Grip at the nest](Art/SaltBay/CollectorCarry.png). The starting Editor Console was clean. Explicit recompilation after removing the temporary camera and diagnostics reported zero warnings and errors. A read-only check compiled the authoring source and opened NetworkPlayer as a preview. PickupSession references NetworkForage with two residents, one network root, a parked grip, valid display links and no upper plate. The original PlyukhDebug scene remained clean.

**PlayMode.** First assembly run passed 381/384 (566.29 s). The collector could immediately react to a player at its old position after an outing reset. Apply the home pose before the next attention scan. Final focused runs passed SaltBay 13/13 (38.47 s), Bodun 20/20 (73.79 s) and Crab 6/6 (16.09 s), covering 36 distinct cases. Checked grip, drop, throw, recovery below the map, interruption, relocation, reset, feeding, a single shell, unchanged player satiety, shell collection, negative mutation cases, warning, contact, cover and recovery. Inspected Unity frames of the carry, release, feeding and warning. EditMode passed 38/38 (1.74 s). The captured profile recovery warning came from the deliberate damaged file test.

**[Resolved in the movement follow-up](#step-and-ramp-support).** DebugRampWalkWithoutJump and DebugStairsWalkWithoutJump failed in isolation at 60 Hz with 42% forward input. With animals absent and PlayerGrab and PlayerInteraction disabled the same failures occurred at (5, 1.09, −2.61) and (−5, 1.13, −1.78). CharacterController reported Below while PlayerMovement reported no support. The full assembly was not repeated after the reset fix.

**Pair check pending.** Start NetworkPlayer with two processes. Have a guest lure the collector with a shell and the host carry it home, then swap roles. Check the same holder on both screens, a single release on disconnect and one shell after feeding. Take turns provoking Bodun and dodging after the scrape. The updated macOS two-process drivers have not been run on this Windows machine.

## Session scenarios

**2026-12-27 · [Interactive scenarios](SessionStories.html), documentation only.** In Chrome, checked all 27 combinations of scenario, player count and outcome at both 1220 and 390 px. Each view rendered the selected number of roles, a goal and a continuation without horizontal overflow. All three images loaded and local clip paths resolved. Inspected one screenshot per size. The [proposed playtest](SessionGoals.md#как-отличить-удачную-цель-от-послушного-выполнения) is pending. No new Unity runs or player observations.

## Island layout study

**2026-12-29 · Design only.** [Comparison](IslandConcepts.html) · [Notes](LevelDesign.md). Compare the art, routes and metric plans. In the 64 × 40 m diagrams the selected walking routes measure 63.2, 70.4 and 60.8 m. The alternatives across the 2.6 m gap measure 51.9, 58.7 and 71.4 m. These are horizontal polylines. The mixed route through the middle of B is 51.0 m without jumping. Checked the comparison and individual views in headless Chrome, including a 390 px wide frame. No Unity or player test of these layouts. The current terrain survey follows.

**Diagram checks.** Exercised the 12 layout and layer combinations and the distance calculations in Node. Sampled the two route lines and connector paths at intervals of 0.1 m or less against each drawn land outline and its water holes. No sample fell in a water hole or beyond the coast. The gap is drawn over its catch shelf. This is a 2D check only. Heights, corridor widths, step clearance and the actual jump remain untested.

## Island crossings

**2026-12-27 · Unity 6000.3.19f1, macOS, Metal.** [Trial](../../Decisions.md#adr-077--island-crossings) · [Interactive map](IslandRoutes.html) · [Video](Art/SaltBay/IslandRoutes.mp4) · [Loopback results](NETWORKING.md#island-crossings). NetworkPlayer, ordinary founders. The initial console had a stale missing temporary BrookRun.cs error. Explicit recompile cleared it. The scene and its references stayed unchanged. Built the new [terrain](../../Tools/BakeBrook.cs) with `BakeBrook.BuildCrossings`. Clearing is shared by the renderer and MeshCollider. Banks supplies the clumps and gravel. The existing headlands and channel are unchanged. The road material compiled on Metal.

**Compare.** At X 11.45 and 24.77, Z 2.38, pick up a cone and throw north. Both fell into water and returned to spawn before the changes. At the same sample on the new slopes the first reached Z 9.49 and lit one cup, the second rolled on the east bank at Z 7.10. Facing east from X 24.70, Z −1.31, the old throw stopped at X 29.21. The same throw on the new sand tongue reached X 29.92 and pressed the leaf. The first narrow east bank trapped stones at the side. Widened it to the old lane. A west approach too close to the inlet at X 10.96 can still miss.

**Play it.** Walk to the stone from spawn, push it up the long road and walk around it near the white arrows. Push north from behind and stop as it passes the crest. In two Editor trials the stone alone triggered six and five lamps. In a separate take start by the far tree, take a ripe nut, drop it on the south side of the slope and race it via the inside lane. Wait on the leaf until the nut arrives and jump. The loose nut reached Y 4.57 after touchdown. The 35 s silent video uses an external camera, scripted movement at 30 fps and three excerpts, including the den passage. It does not show the normal player camera or a continuous network run.

**Walkable distances.** Repeated the [ground survey](#sandbox-terrain-survey) in the Editor on the real collider. Horizontal metres on a 0.25 m grid, ignoring props and den walls. From (17.25, 0) to (20, 1) the east return changed from 36.80 to 27.00 m. The west return stayed 13.43 m. The nest to crown and nest to shelf estimates stayed 53.82 and 30.44 m. Measured slopes on the new tops peaked at 25.71° west, 30.60° east and 41.43° at the leaf approach. The steep banks below the walking surface are excluded. The gap still measures 2.6 m.

**Verification.** [Five IslandCrossings tests](../../Assets/_Project/Tests/PlayMode/IslandCrossingTests.cs) cover the seams, a complete out-and-back walk with the same cone, a stone released into the reeds, the former slot and a live throw onto the leaf followed by a jump. [SpringLeaf](../../Assets/_Project/Tests/PlayMode/SpringLeafTests.cs) initially passed 22/23. Walking off during compression ended at Y 1.885 on the raised bank. Replaced the old fixed ceiling of 1.86 m with grounded support and vertical velocity below 1 m/s while retaining the separate launch and horizontal clearance checks.

**Final passes.** 87 distinct PlayMode cases in 97 passing executions across filters IslandCrossings (5), SpringLeaf (23), ReedLanterns (5), ShelfPath (3), DenCover (4), Sand (52 including overlapping names), BrookApproach (4) and HostWalksLongRoute (1). EditMode 38/38. The local development build succeeded with 345 shader warnings in ConvGeneric and Hidden/Sentis, zero errors. One clean two-seat and two impaired four-seat trials, two active seats. The first run exposed a timing assumption in the trace verifier, detailed in [network checks](NETWORKING.md#island-crossings). Removed the staged fixture, recompiled and verified the map controls in Chrome. No human group, Windows or Steam test.

## Clearing to brook

**2026-12-27 · Unity 6000.3.19f1 on macOS, NetworkPlayer.** [Trial](SaltBayNature.md#от-поляны-до-ручья) · [Decision](../../Decisions.md#adr-076--clearing-to-brook) · [View from the bank](Art/SaltBay/ClayRun.jpg) · [11.23 s capture](Art/SaltBay/ClayRun.mp4). One continuous Play Mode take at 30 frames/s with a temporary tracking camera and scripted movement. The game camera is unchanged.

**Repeat.** With the founder facing the striped stone, wait for the upper nut. Start forward and turn about 26–32° left past the arch hazel. Stop when the stone crosses the crest. Try a shallower angle to lose the stone onto dry sand. With a friend, have one walk around the plate to the spring and intercept the fruit. The right branch stays accessible. The pocket and stone diversion still require their own physical contacts.

**Comparison.** Same release line at Z 7.23 m, four directions (X per metre forward −0.29, −0.41, −0.52, −0.65), aligned start behind the stone, free rigidbody after release. At frame 209 the old surface left all four stones at Z 8.34–8.48. On the final surface three reached Z 11.84–12.29 and the shallow approach stopped on sand at Z 8.14. For a separate sample take a cone with E at each of six set positions from Z 3.80 to 6.65 and throw toward X −5.09, Z 10.22. After four seconds two original throws and all six final throws were past Z 11. The shortest stopped near the inlet at Z 10.32 on an earlier pass. Results describe these trials only.

**From spawn.** First grade pass allowed the stone through but the falling nut came back. Raised the west side earlier. Three final solo runs from the pad with movement alone (−0.49, −0.57 and −0.635 after the opening steps) dropped the fruit at frames 43–45. All three nuts drifted to Z 22.27–22.38 on the right, with the stone at Z 14.49–15.06 after 14 s. In two further runs walked to the original cone, picked it up, carried it left, then threw from the wet side or beside the plate. Both reached the fork in the live Editor. On the final repeat the throw from the wet side reached the right shoal and the diagonal one stopped at the waterline at Z 9.62. No prop reposition after the start of those runs.

**Geometry.** Rebuilt the sand top, kept the imported ground's other submesh and the UV2 surface tags. Only 117 of the 11,165 shore vertices changed, all between Z 8.5 and 10.5. The shared edge matches within 0.002 mm at the sampled vertices. The first west shoulder reached 50.49°. A single taper brings the steepest of the 828 clearing triangles to 40.33°, within the controller's 45° limit. Both renderers and both ground colliders use the same respective mesh in Play Mode.

**Regression.** A first pass gave 71/72. The old return test expected a dry stop at Z 8.1. The player was still moving at 0.274 m/s after 0.6 s on the new wet slope. Check the wet coast and stop separately, then step onto the dry side and require the short braking distance there. Repositioned the old near-water push fixture to sit on the new surface. [Approach tests](../../Assets/_Project/Tests/PlayMode/BrookApproachTests.cs) · [Brook tests](../../Assets/_Project/Tests/PlayMode/BrookTests.cs).

**Final checks.** Editor Console initially clear and still clear on stopping the live host. After the scene changed on disk the main Editor stopped answering. Ran the final checks in two temporary copies with separate Libraries. Compared the scene, all three meshes and four runtime files byte for byte with this checkout. Unity batch mode passed 73/73 PlayMode cases filtered by `Brook;Clay;Hazel;Sand;Boulder;ReedPocket`, 38/38 EditMode cases and a separate recorded replay. The development build passed [two and four local windows](NETWORKING.md#clearing-to-brook), with the latter using a simulated delayed link. No Steam session or human playtest.

## Reed pocket

**2026-12-27 · Unity 6000.3.19f1 on macOS, NetworkPlayer.** [Rules and controls](WorldChanges.md#камышовый-карман) · [Decision](../../Decisions.md#adr-075--reed-pocket) · [Network checks](NETWORKING.md#reed-pocket) · [PlayMode cases](../../Assets/_Project/Tests/PlayMode/BrookPocketTests.cs).

[Approach along the sandbar](Art/SaltBay/ReedApproach.jpg) · [Capture, 11.8 s](Art/SaltBay/ReedPocket.mp4). Four staged Play Mode takes at 30 frames/s show dropping a cone, sprinting through two loaded cones, throwing from the bar and pushing the boulder. The silent video uses a separate observation camera. The still uses the follow camera pose and field of view, rendered at 16∶10 without the HUD. After a successful sprint the fold drops to the bottom of the view as the runner passes it.

**Repeat.** Follow the sandbar toward the sea. At X −4.42, Z 19.63 face east and release a cone with E. Try E, Q and E with a ripe nut to leave its shell. For the throw, start around X −4.3, Z 17.45 with a cone, face downstream and press the left mouse button or Enter. Sprint down the sandbar edge with Shift or push the stone straight down the right channel. Walk into the gap, wait past the return time, step away, then try interrupting the rise.

**Placement and contact.** The inlet cone crossed Z 19.40 at X −3.18, moving about 2.9 m/s downstream. The three boxes leave that line free. A short upstream lip catches side feeds while the water still flows. First the runner opened the catch but even a fast cone bounced off. Using the magnitude of the horizontal velocity projected onto each contact normal fixed the static face convention. Three real throws from Z 17.15, 17.76 and 18.10 opened the catch. One player could push the boulder through. A slow approach left the stems upright.

**Corrections.** An initial compile error came from using a Boolean check on the waist carry helper. The first pair missed the dry fold after brushing the loaded cones. At 60 Hz with the same two cones the actor starting at X −4.26 passed X −4.64 near the fold. Widening the visible bundle and matching face 26 cm toward the sandbar changed successful breaks from 5/8 to 8/8 on eight scripted lines. The centre, bed and water settings stayed the same. A rising fold now needs 0.34 s of continuous clearance and yields if someone enters during that time.

**Editor.** The final Brook filter passed 13/13 in 46.21 s, including five new cases. Coverage includes two retained cones and a central bypass, normal pickup, eating, dropping and releasing the same shell, single-player stone push, simultaneous opposite hits, waiting on a body or prop, interrupted rise, stone diversion and group restart. Boulder passed 19/19 in 29.65 s. The two filters share the brook diversion case, so 31 distinct PlayMode cases passed. EditMode passed 38/38 in 1.47 s.

**Build.** Development player `build_7d5bee1bc7b9` succeeded with zero errors and 345 Metal shader warnings (320 ConvGeneric, 25 Hidden/Sentis). Removed the temporary driver from Assets and recompiled. Checked the serialized reference, dry and green hinges, three solid boxes, three baked meshes (2,834 vertices in total), both reused hazel clips and the four Inspector settings. Stopped Play Mode with NetworkPlayer clean and restored automatic ticking to off. Auto Refresh remained disabled. The live Console reported zero errors and zero warnings at the beginning and end.

**Limits.** Real objects can beach on dry sand after contact. They stay available to pick up. No item receives a scripted launch. No Steam session, human playtest or before/after performance benchmark in these checks.

## Island jump routes

**2026-12-27 · Unity 6000.3.19f1 on macOS, NetworkPlayer.** [Rules](PartnerCarry.md#куда-можно-прыгнуть) · [Decision](../../Decisions.md#adr-074--shoulder-ride) · [Map](IslandJumps.html) · [Video](Art/SaltBay/IslandJumps.mp4). The three takes show the brook, the shelf by the nest arch and the run to the den. Two scripted actors on the Editor host, inspection camera, 30 fps. Route trials do not measure human timing or internet latency.

**Reproduction.** Start a fresh run. Use the ordinary host founder and a spawned Stout with empty paws. Start the passenger 0.48 m ahead and 0.91 m to the right of the lower player. Settle, offer and accept T, then use movement and jump requests. For each line try the route alone, from the shoulders without a lower jump, then with the passenger leaving 4 and 8 frames after the lower jump at 30 Hz. Steer towards the target after takeoff. Track both bodies through the first landing and for another third of a second. Heights are relative to the starting root of the lower player, so they include 0.57 m for the seat. A wall contact or falling past the lip does not count as a landing.

| Start X, Z in metres | Direction and target | Solo | From shoulders | Both jump |
|---|---|---|---|---|
| 17.25, 1.45 | ±X, either bank out of the gap | Miss | Yes | Yes |
| 32.25, 1.50 | +X, high shelf to the side of the leaf | Miss | Yes | Yes |
| −2.84, 8.35 | +X, brook stack | Miss | Miss | Yes |
| −5.95, 1.26 | −X, ledge beside the arch | Miss | Miss | Yes |
| 16.15, 6.85 | +Z, freestanding rock near reeds | Miss | Miss | Yes |
| 19.45, 4.22 and 19.60, 12.10 | +Z and −Z, den roof from below | Miss | Miss | Miss |
| 19.45, 0.42 | +Z, sprint 2.2 m to jump for roof | Miss | Awning | Roof, lower lands by entrance |
| 13.50, 1.65 | +X, sprint 2 m to jump across normal gap | Yes | Upper crosses | Both cross |
| 26.30, 11.90 | −Z, sprint 2.15 m to jump from north shore | Miss | Miss | Upper crosses, lower falls |
| 31.27, −2.61 | +X, crown leaf towards shelf | Yes | Miss | Yes |

**Height.** The first pass included 45 trials at 30 Hz with the old cap. On sand the solo jump peaked at 1.20 m and the shoulder exit at 1.77 m. A paired jump with a 4-frame delay peaked at 4.21 m and bypassed the entire den from below. The 8-frame leaf exit reached 5.52 m. With the new rule the flat launches at delays of 0, 2, 4, 5, 7 and 9 frames reached 2.97 m and the late 12-frame exit reached 2.37 m. The leaf exit reached about 4.22 m. On the first revision the controller still stepped up by 0.27 m from midair onto the 3.24 m awning. Repeating the same inputs with auto-step suppressed during the passenger's flight kept the trail and upper-bank approaches distinct.

**Final replay.** 63 attempts at 30 Hz including the flat timing sweep, paired and unpaired controls, additional front awning timings and earlier takeoffs on the north shore. Another 14 at 60 Hz repeated the two rising exits on sand, brook rock, fin, den front, upper bank, wide crossing and spring with 8 and 16 frames of delay. The same landings held at both rates. The wide crossing consistently split the pair. Jumping about 0.56 m earlier at 30 Hz sent both down for 0 and 4 frames of delay, while the 8-frame passenger still crossed. One of the early misses returned the carrier to spawn before the passenger finished falling. At 16 stationary drop points across the brook stack and the den fin every final ankle-to-surface gap was at most 0.107 m. The video was recorded before the final inward-progress refinement. Its three destinations were rechecked after that change.

**Foot contact.** Reproduced the earlier [side jump](#shoulder-ride) beside the brook at X −1.343, Z 8.039. Both ankles stayed about 1.69 m above the sand. The unsupported side of the rounded capsule no longer grants a landing. A clean drop at that location now settles on the sand. At X −0.48, Z 7.99 the body remains on the rock. The unsupported ankle moved from 29 cm to about 10 cm above the surface, matching the other ankle. These are bone heights. The paw pad lies below the ankle. At X 16.75, Z 9.50 the box edge on the freestanding rock produced a second false landing with both ankles 2.42 m above the trail. The same check now covers static boxes and triangle meshes. The physical geometry, player radius, body scale and ordinary edge-jump grace are unchanged.

**Solo regression.** Forcing an immediate outward slide on first contact also pushed the solo jumper away from the crown shelf after starting at the centre of the leaf. At 30 Hz the capsule advanced at 4 m/s towards the shelf, then the correction sent it backwards at 2 m/s. At 60 Hz it bounced against the rim. Use actual horizontal progress into the landing to let the player finish the step. The contact grants no fresh jump until the centre is supported. [Permanent checks](../../Assets/_Project/Tests/PlayMode/ShoulderRideTests.cs) cover that approach, the den awning, the two missed edges, a supported two-paw landing and both takeoff heights.

**Verification.** Recompiled cleanly before and after the temporary standalone driver. Initially the Editor Console showed no errors and one earlier temporary-profile warning. A combined name filter matched no tests, so each filter ran separately. After the final movement change 195 distinct PlayMode cases passed. CharacterMovementTests 152/152 (55.13 s), ShoulderRide 17/17 (17.63 s), SpringLeaf 23/23 (34.69 s), ShelfPath 3/3 (6.49 s). All 38 EditMode cases passed (1.31 s). The full PlayMode suite was not run.

**Standalone.** Development build `build_1af05d322109` succeeded with zero warnings and errors. The [four-window test](NETWORKING.md#island-jump-retest) passed with two simultaneous pairs, switched roles and a normal set-down. The observed rise above the seated root was 2.38–2.40 m. This covers the separate input paths on level sand.

## Shoulder ride

The [island route trial](#island-jump-routes) above supersedes this first build's jump heights and the limitation at the brook edge.

**2026-12-27 · NetworkPlayer · Unity 6000.3.19f1 on macOS.** [Rules](PartnerCarry.md#как-сыграть-вдвоём) · [Decision](../../Decisions.md#adr-074--shoulder-ride) · [Frame](Art/SaltBay/ShoulderRide.jpg) · [Clip](Art/SaltBay/ShoulderRide.mp4). Two scripted players on the Editor host, one continuous take with an inspection camera. No Steam session or human assessment of feel.

**Replay.** Face one another with empty hands on the sand at X −4.8, Z 4.7 and 5.8. Both start at Y 1.08. The lower player presses T. Wait for the crouch and have the other player press T. Walk toward the brook. Try Space with no passenger input, then repeat with directional input while the lower player is still rising. Try T on the lower player in flight and on sand. Repeat on the arch clay and at the centre of the spring. Press E with a loose cone between two independent players.

**Editor.** [ShoulderRideTests](../../Assets/_Project/Tests/PlayMode/ShoulderRideTests.cs) uses a temporary second spawn of the NetworkPlayer prefab and an isolated roof fixture. The first run exposed non-unit cast directions, and the cone fixture needed to wait for physics after repositioning an interpolated body. The forward jump originally got caught on the carrier and reached only +0.16 m after 0.65 s. A clear shoulder exit passes +0.77 m without moving the carrier. At the arch the forward view originally put the hazel over both players. The camera now corrects the lateral offset locally once both agree. At yaw 0°, tilt 16°, the test requires a crown-to-head gap greater than 23% of viewport height. No steering or physical changes to plants. On a side jump at the edge of the stone stack near (−1.34, 8.04), a restored capsule can rest on the edge while the centre ray reads ground farther down. The feet can appear unsupported from the side. The stack collision mesh and ground solver were left unchanged.

**Local players.** Stage [PartnerRun](../../Tools/Tests/PartnerRun.cs) only for the temporary macOS development player. [Loopback launcher](../../Tools/Tests/network_partner.py) starts distinct windows at 800 × 500 with isolated profile directories. It swaps roles for the second take. Each owner sends T and ordinary movement or jump requests. Each window reads the replicated roles, trajectory, head and wrist-to-ankle distance. The server stages starting positions between takes. See [network evidence](NETWORKING.md).

**Final checks.** After removing the temporary driver, recompilation succeeded. PlayMode filters ShoulderRide 12/12 (8.41 s), Camera 11/11 (18.49 s) and ReachAndPush 6/6 (5.10 s) cover 27 distinct tests. All 38 EditMode tests passed (1.42 s). Two overlaps are the hazel framing case and the downhill catch camera. Full PlayMode and the deferred log run were skipped. The initial Console showed zero errors and two warnings. The prefab variant kept its 33 overrides. Unity also synchronized the existing AirPhase parameter on save. Editor procedures follow the [same CLI checks as the brook](#brook-return).

**[Four-player view](Art/SaltBay/ShoulderPairs.jpg).** Final build ca1c0499b189 passed all three takes for two windows on a clean link and four windows with 140 ms added round trip, ±10 ms jitter and 2% packet loss. With the delayed link, the two pairs measured 1.18–1.30 m rise for a running exit and 3.39–3.63 m rise when leaving a rising partner. Both are measured from the occupied seat before takeoff. Letting the lower player end the ride added no positive launch. The hand-to-ankle measurement was at most 12.1 cm in the sampled seated windows. That measures the wrist above the ankle, not mesh separation. Check height against unintended route shortcuts before tuning. The new camera clears the arch crown in the tested view. The camera check does not cover every orbit.

Play stopped with NetworkPlayer clean and the original refresh and tick settings restored. Final Console had zero errors. The single warning came from the deliberate temporary-profile corruption in ProfileFileReplacesAtomicallyAndRecoversLatestBodyAfterDamage.

## Brook view

**2026-12-27 · NetworkPlayer · Unity 6000.3.19f1 on macOS.** [Rules](SaltBayNature.md#ручей-у-поляны) · [Comparison](Art/SaltBay/BrookView.mp4) · [Frame](Art/SaltBay/BrookView.jpg) · [Guest](Art/SaltBay/BrookGuest.jpg) · [Regression tests](../../Assets/_Project/Tests/PlayMode/BrookTests.cs). The 12 s split screen compares three paired Editor runs through Main Camera at 607 × 574. The host address strip was hidden for capture. The camera keeps the player's heading. Near the spring it rises up to 1.7 m and moves forward up to 1.15 m with 0.3 s smoothing. Less lift on the bar and shoals keeps the far player below the control strip. The broken foam line starts bending before the tip of the bar, using the existing flow split. No additional network messages, physics or changes to the strength of the current.

**Occlusion check.** At 30 Hz stage a cone at (−4.80, 0.26, 11.38) after 0.9 s with the stone on sand, then repeat with the stone in the right pocket. Face downstream at X −4.8, starting on sand at Z 9.27 or wading at Z 10.3. Look back from the bar at (−5.34, 18.45). Use 21° input tilt, plus a second wading run at 13°. Every second frame, intersect the actual posed local skin with the segment from the camera to the centre of the cone. Count samples at Z 12.5 up to 16.2. The table counts local body occlusion only. The first diagnostic used a scaled collider which disagreed with the rendered frames and was discarded. Final comparisons used the baked triangles at world scale.

| Camera | Before, blocked / samples | After, blocked / samples |
| --- | ---: | ---: |
| Spring on sand, both directions | 0 / 55 | 0 / 55 |
| Drifting, 21° | 23 / 53 | 0 / 53 |
| Looking back from the bar | 13 / 55 | 0 / 55 |
| Drifting, 13° | 22 / 53 | 0 / 53 |

**Four local windows.** In a temporary macOS development player staged from [BrookRun](../../Tools/Tests/BrookRun.cs), put the first two players at the wading and bar positions, then swap them. The third and fourth stand at X −2.25 and −7.70, Z 22.9, with yaw −159° and 161°. Repeat both stone positions per pair. All 16 views at 800 × 500 passed. At Z 14.2 to 15.65 all 722 rendered samples kept the item and designated partner in frame. Minimum vertical separation of cone centre above the local head marker was 4.7% of the screen. Maximum yaw error rounded to 0.00°. Loopback added 140 ms round trip with ±10 ms jitter and 2% packet loss. Links lost 72/3715, 67/3445 and 61/3127 datagrams. Build 34f946d47443 succeeded with 345 inference shader warnings and zero errors. This run predates the narrow-window change below, which does not apply at 16∶10. The standalone driver and its metadata are outside Assets. No human or Steam session. To check comprehension, have the receiver predict the outlet before the thrower lets go.

**Editor checks.** The original Free Aspect regression reproduced at 607 × 574. The held fruit projected to X 0.09943. The camera now reduces forward movement during carry below 4∶3, retaining the shoulder offset. The same test passed with unchanged assertions. PlayMode filters Brook 8/8 (22.76 s), Camera 10/10 (13.28 s) and ReachAndPush 6/6 (4.96 s) cover 21 distinct cases. The latter two reran after the narrow-window change. All 38 EditMode cases passed (1.41 s). The full PlayMode suite and log replay were skipped. Initial Console was clean. Explicit recompiles succeeded. Two Metal memoryless depth warnings appeared during screen capture, with no shader error. The scene diff is limited to the two new camera fields. Unity CLI and Pipeline followed the [same procedures as the return test](#brook-return).

**Carry and release.** Four additional host trials at 30 Hz used the ordinary interaction method to take a cone from the clearing, walk forward and release at Z 10.31 or 11.30, with both stone positions. With the window at 607 × 574 the minimum horizontal coordinate of the held centre improved from 9.5% to 13.6% of the width. During the carry, the local pose sometimes covered the centre but the top remained visible. Immediately after release the centre was covered for up to three frames, the upper sample for up to two. All four passed the bend in view and reached a shoal. This is separate from the staged bend measurements. No forced camera cut on release.

## Brook return

**2026-12-27 · NetworkPlayer · Unity 6000.3.19f1 on macOS.** [Rules](SaltBayNature.md#ручей-у-поляны) · [Decision](../../Decisions.md#adr-073--island-and-brook) · [22 s capture](Art/SaltBay/BrookReturn.mp4) · [Frame](Art/SaltBay/BrookReturn.jpg). The clip is one continuous Editor host run with two scripted actors and an inspection camera. At the start the stone is in the right pocket, both actors are on the central bar and one cone is at the spring. All subsequent motion comes from movement, ordinary grab/release and the simulation.

**Replay.** From the spring look out to sea. With the right pocket blocked, let a cone drift to the left shoal. Stand abreast on the bar at Z 17.2 and 18.1. Push right together and release at the crest. Follow the stronger foam on the right. Pick the cone up on the left, carry it up the bar, drop it near the spring and catch it with the other player. Walk around the upstream side of the stone to push downhill for another diversion. [BrookTests](../../Assets/_Project/Tests/PlayMode/BrookTests.cs) covers the return walk and both directions, including after the second actor despawns.

**Slope.** The original direct pair started at X −3.24, reached −3.09 in 3 s and rolled back. After grading the exit, a diagonal push could still run straight into the sea. Added four solid rocks behind the hollow. In the final six trials at 30 Hz, straight and ±18° tandem pushes settled on sand with split +0.38, without continuing input. A solo direct push rolled back to split −1. At about 33° toward the spring the stone returned to the channel. At about 33° toward the sea it went past the lip and reset to the clearing. In a separate walk from the water side, one player rounded the parked stone and restored −1 in 3.67 s. No lock, special input or saved state.

**Travel times in seconds.** In separate controlled passes start the player at X −4.8, Z 10.48 with full walking input. Start the free cone at X −4.8, Z 11.38. Time until within 68 cm of each resting point. Same stone arrangements as the return run. One sample per path without sprint, jumps, a partner in the way or time to turn and press E.

| Destination | Free cone | Through the channel | Via central bar | Via outer bank |
| --- | ---: | ---: | ---: | ---: |
| Right, stone on sand | 4.60 | 3.17 | 3.57 | 3.47 |
| Left, stone in water | 4.27 | 3.10 | 3.33 | 3.77 |

**Standalone.** Rebuild using [the staging procedure below](#island-brook) with the current [BrookRun](../../Tools/Tests/BrookRun.cs). The [verifier](../../Tools/Tests/network_brook.py) now expects a fourth phase after the original three starts. Run `python3 -B Tools/Tests/network_brook.py Builds/BrookReturn/Trial.app Builds/BrookReturn/pair --players 2 --profile 0` and repeat in a fresh directory with `--players 4 --profile 3`. First two seats act, the others observe. Both runs passed all four phases in every window. Each pair made contact together for 104 rendered host frames in the return phase. The same cone went from the left shoal to host hands, back through the spring and into the guest's hands on the right. Host catch times for the guest were 18.93 s and 20.50 s. Final stone X was −0.33 and −0.32 m respectively.

The impaired run added 140 ms round trip with ±10 ms jitter and 2% independent packet loss. Links lost 166/7938, 160/7756 and 150/7377 datagrams. Median reported guest RTT was 174, 549 and 566 ms. On the second drift, guests displayed Z 14 through 20 crossings 155–178 ms behind the host, compared with 75–105 ms for the direct guest. This measures visible motion only. All clients agreed on the catch within 90 ms of the host. These scripted local checks leave human recognition, ordinary camera framing and Steam unverified.

**Editor.** Initial and final live Console counts were zero errors and zero warnings. Explicit recompiles succeeded, including after removing the temporary driver. Build 41baab395d49 succeeded with zero errors and 345 ConvGeneric and Sentis shader warnings. The profile recovery test also logged its expected damaged fixture warning. PlayMode filters Brook 6/6 in 27.52 s and Boulder 19/19 in 35.01 s share one case, for 24 distinct passes. EditMode 38/38 in 1.38 s. Full PlayMode and the deferred log scenario were skipped. Used Unity CLI and Pipeline procedures in `common-workflows.md`, `build-run-test.md`, `playmode-verification-loop.md`, `scripts.md`, `editor-lifecycle-and-observability.md`, `build-and-compilation.md` and `runtime.md`.

**Geometry.** Rebuilt Headlands, Channel, Banks and Outcrops using the [shore generator](../../Tools/BakeBrook.cs) without resaving NetworkPlayer. All 1,432 triangles crossing sea level kept their original vertices. No ocean bake needed. The original outcrop vertices were preserved. All four meshes were finite, shore and rock colliders matched their render meshes, both scene links resolved and the brook shader reported no errors. Of 2,907 rays over the wider rectangle, the 84 misses matched the pre-existing open sea exactly. All 2,193 rays over the exit and hollow hit ground. Worst deviation from the analytic bed across 879 wet samples was 2.56 cm.

## Island brook

**2026-12-25 · NetworkPlayer · Unity 6000.3.19f1 on macOS.** [Rules](SaltBayNature.md#ручей-у-поляны) · [Decision](../../Decisions.md#adr-073--island-and-brook) · [Terrain](Art/SaltBay/Island.jpg) · [Host capture](Art/SaltBay/Brook.mp4) · [Scene tests](../../Assets/_Project/Tests/PlayMode/BrookTests.cs). The 16.13 s clip uses three separate starts and an inspection camera. The two drops use the same cone, placed at (−4.80, 0.26, 11.38). The boulder is preset for those two shots. The separate push test rolls it in from the sand.

**Iteration.** Initial Console had zero errors and warnings. Metal rejected a reserved shader identifier. A negative base raised to a fractional power also produced invalid terrain near the spring. Renamed the shader variable, clamped the radius and added a finite-height guard. The initial focused run passed two of four. It sampled the cone before the fork and reached for the seed too late. Measure past the split and catch while the prompt is in range. The second run passed four of four. In a separate live movement replay, straight pushes from X −5.31 and −4.87 both put the boulder in the right pocket. With a natural left bias neither changed the destination. Reversed the bias and extended the ordinary push test to cover the diversion. The nut case initially reached too soon. The live detection trace picked up at 0.64 m separation after nine physics steps. At the edge of detection, pressing on the first target frame could still miss. The final test waits for the target to be within 65 cm and uses E, Q, E on a virtual keyboard. An interrupted Pipeline request during domain reload was cancelled and rerun.

**Standalone.** To reproduce, temporarily stage [BrookRun.cs](../../Tools/Tests/BrookRun.cs) as Assets/_Project/Tests/BrookRun.cs by itself, recompile and build NetworkPlayer as a development macOS player. Move the staged script and its meta back out of Assets, then recompile. Run `python3 -B Tools/Tests/network_brook.py Builds/Brook/Trial.app Builds/Brook/tide --players 4 --profile 3` with a fresh output directory. The [driver](../../Tools/Tests/network_brook.py) uses the loopback launcher, ordinary movement and grab RPCs, temporary profiles and three independent starts. Build 0b4e25e3fe6e succeeded in 13.08 s with 345 warnings from inference shader variants and zero errors.

| Check | Two windows, direct | Four windows, impaired |
| --- | --- | --- |
| First drop, second drop | Right, left | Right, left on all peers |
| Guest takes and releases at each shoal | Both | Both |
| Host frames with both pushing | 177 | 174 |
| Furthest stone Z on host from 7.80 m | 16.30 m | 16.36 m |

The impaired run added 140 ms round trip with ±10 ms jitter and 2% independent packet loss. The three links dropped 82/4190, 79/4024 and 74/3757 datagrams. Each of the 48 guest cone crossings at Z 14 through 21 appeared 147–179 ms behind the host. This measures displayed position, not input latency. The guest transport RTT medians were 171, 283 and 283 ms. The two host pickup points differed by 5.43 m in X. At the end of the approach the clients agreed with the host within 0.02 m. No cross-machine or Steam run.

**Host results.** All five brook tests passed in 11.86 s. Idle drift was 0.87 m in 0.84 s. The player walked upstream and jumped back to sand. The moving fruit travelled at 1.55 m/s before pickup, remained held, then travelled 1.88 m downstream in 51 physics steps after release. The nut and its shell both floated. After 70 steps the shell had moved 2.53 m downstream. In the push from the clearing the stone reached (−3.36, −0.08, 16.74) with a split of −1. The separate restart test restored +0.38.

**Return push.** In a live host session a single player approaching from downstream moved the stone from Z 17.61 to 14.94 in three seconds and the split went from −1.00 to +0.35. Pushing the other pocket diagonally upstream also restored +0.38. The stone can roll back when released on a slope. This check started in each pocket. Parking the stone on the bank through ordinary play remains open.

**Scene checks.** The active route links Island shore and its Brook renderer. The bed and headland use the same rendered and collision mesh. All three shore collider meshes have finite vertices. A ray every 12 cm from the old lip down the right arm found no missing ground in 122 samples. Maximum difference from the analytic bed in the 107 channel samples was 1.91 cm. Mean sea Y was −1.32 m. Use [BakeBrook](../../Tools/BakeBrook.cs) before [BakeOcean](../../Tools/BakeOcean.cs) on a clean NetworkPlayer scene. The full ocean bake also reapplies the existing sun and sky settings. Check the camera diff before keeping a scene resave.

**Regression checks.** PlayMode filters Brook 5/5 in 11.86 s, Boulder 19/19 in 24.27 s, Ledge 24/24 in 9.44 s and Clay 16/16 in 20.93 s. That covers 63 distinct passing cases after removing one overlap. All 38 EditMode cases passed in 1.48 s. The full PlayMode suite and dedicated log replay were left out. Editor verification used Unity CLI and Pipeline as in [den cover](#den-cover), including explicit recompilation. The Blender bridge was offline. The shore was authored with Unity tools.

## Alternating pivot steps

**2026-12-27 · [Slow replay](Art/SaltBay/LogStep.mp4) · [Gait](../../Assets/_Project/Scripts/Player/LogCarryPose.cs) · [PlayMode](../../Assets/_Project/Tests/PlayMode/LogCarryTests.cs).** In NetworkPlayer on the local host, take one cut with E, turn sideways for two seconds, stop, reverse for two seconds, stop and release. At 30 Hz both recordings have 23 contacts. Before, the left paw landed twice in succession on frames 80 and 87, then the right on 159 and 165. After, neither repeated. The replay labels show the two latest contacts in each view.

**Regression.** The previous pose failed the extended LogCarrySoloPlantsPawsInBothDirections check on step nine for soft-plyukh, longsnout and stout. The check compares the actual ankle lifts with the ordered paw signs in the sand mesh, including the last footfall at each stop. The pose keeps the newly planted paw down during a continuous turn. After 0.16 s at rest the next turn can start on either side.

**Live checks.** Unity 6000.3.19f1, macOS, main Editor. Started with a clean console and explicitly recompiled. For each cut at simulated 30, 60 and 120 Hz, let the grip settle for two seconds, turn for two seconds and immediately reverse for two seconds. Stop for one second, then use 12% input for three seconds and stop again. Across six runs, all 179 contact events matched the ankle lifts in order. No consecutive repeats within either movement sequence. All stops ended with both paws down. No separate guest capture.

**Final checks.** PlayMode filters LogCarry 8/8, NetworkPlayerSceneTests.Sand 6/6 and PlyukhSoundFollowsFoot 1/1 passed. EditMode 38/38 passed, with the expected warning from the damaged test profile recovery case. No full PlayMode run.

## Solo log pivot

**2026-12-27 · [Before and after](Art/SaltBay/LogPivot.mp4) · [Gait](../../Assets/_Project/Scripts/Player/LogCarryPose.cs) · [Checks](../../Assets/_Project/Tests/PlayMode/LogCarryTests.cs).** Used Unity 6000.3.19f1 on macOS, Metal. The main NetworkPlayer Editor had a live host and zero console errors or warnings. Kept it running and used a separate copy with a fresh Library and isolated test profiles for compilation, recording and tests.

**Reproduce.** Face the left cut, press E, move perpendicular to the trunk for two seconds, stop, walk back and release. A second player lifting the far cut should restore the shared gait. The video pairs the same scripted run from a rear three-quarter camera at 30 Hz, followed by a slower replay. The camera follows the character. Use the marks on the sand as stationary references.

**Motion.** Tracked ankle bones in world space, not the sole mesh. Compare consecutive horizontal positions of the lower ankle over seconds 1.25–2.95 and 3.75–5.45. Before, median speed was 0.60 and 1.10 m/s. After, 0.047 and 0.038 m/s. The lower ankle can switch during a landing. As a second measure, at least one foot moved below 0.20 m/s on 98% and 100% of sampled frames after the change. The 95th percentile of the larger wrist distance to the log box was 3.1 and 3.2 cm. This checks reach, not finger contact. An early version crossed feet at the start. Added leading-side selection, spacing limits and phase carry between steps. The new tests sample both directions on three forms, require both feet to lift and check hold, settle and release.

**Regression.** The first uninstrumented run passed 83 of 87. The same four failures reproduced on the original code. Two [reed checks](../../Assets/_Project/Tests/PlayMode/ReedLanternTests.cs) read the material before the 0.21 s opening animation on the network clock completed. Wait for 0.23 s on that clock and a render update. Two [shoulder checks](../../Assets/_Project/Tests/PlayMode/ShoulderRideTests.cs) still assumed flat sand on the raised approach. Compare the dismounted player to their own ground, require support and put the low lintel over level sand. All four passed separately, then 87/87 PlayMode in 41.37 s on the final sources without timers. EditMode 38/38. No changes to the shoulder or lantern runtime. The live Editor remained in the original session with auto refresh disabled.

### Island mechanics CPU

[Measurements by component](Art/SaltBay/IslandMechanicsCPU.csv). Same scene and scripted cases before and after. Six phases at a captured 60 Hz with one host, then three additional locally spawned player objects. No remote clients. Idle, side steps with one cut lifted, four stationary players, repeated side-to-side passes in reeds, wading and shared leaf recoil. Warmed each phase for 20 frames and excluded the first 11 recorded frames. 1,542 sampled frames per version. Temporary method timers used Stopwatch.GetTimestamp and GC.GetAllocatedBytesForCurrentThread. Frame sums are inclusive within a component. Some methods call other measured components, so do not sum rows. No managed allocations detected in the timed calls after warm-up. These samples exclude general rendering, native physics, unmeasured code and memory retained by the scene. The figures describe main-thread costs in the Editor, not a standalone frame rate.

| ShorePlants mean per frame | Before, ms | After, ms |
|---|---:|---:|
| One standing | 0.506 | 0.056 |
| One pivoting | 0.524 | 0.056 |
| Four standing | 0.555 | 0.092 |
| Four in reeds | 0.853 | 0.727 |
| Four in brook | 0.581 | 0.190 |
| Four on leaf | 0.642 | 0.602 |

**Diagnosis.** With a stationary player, 200 vertices were processed per frame and uploading the affected meshes took 0.381 ms on average. [PlantMesh](../../Assets/_Project/Scripts/NetworkPlayer/PlantMesh.cs) now compares against the last uploaded bend. Changes below 0.01° accumulate. Release or reset still writes exact rest vertices. [ShorePlants](../../Assets/_Project/Scripts/NetworkPlayer/ShorePlants.cs) first rejects roots outside the swept contact bounds. Idle uploads fell to zero in the sample. Moving through reeds still updates the full affected meshes. The leaf trial showed no meaningful improvement at the 95th percentile. During the turn, log physics and steering averaged 5.93 µs and the pose methods averaged 7.10 µs. The four-seat trial did not stage carrying on shoulders or opening the pocket, so timings for those components represent background work.

## Shared log

**Walk across the gap.** In an isolated NetworkPlayer Editor host check, place the existing free 3.8 × 0.48 × 0.48 m driftwood at XYZ (17.3, 2.29, 0), long axis X. It settled at Y 2.24 across the two Y 2 shelves. From X 14.3 a walk stopped at X 15.10 against the cut. Starting on top allowed a continuous walk across. From each bank, jumping onto the near end and walking at 65% input crossed the gap in both directions. The player's feet stayed supported by the log through the centre. Measured log drift rounded to 0.000 m. Setup placed the log directly, so carrying it into place with a partner remains untested. No runtime or scene edits. Unity CLI and Pipeline references included `common-workflows.md`, `build-run-test.md` and `playmode-verification-loop.md`.

**2026-12-25 · NetworkPlayer, Unity 6000.3.19f1, macOS.** [Rules](SharedLog.md) · [Decision](../../Decisions.md#adr-072--shared-log) · [PlayMode tests](../../Assets/_Project/Tests/PlayMode/LogCarryTests.cs) · [Silent two-player recording](Art/SaltBay/SharedLog.mp4) · [Four seats](Art/SaltBay/SharedLogTeam.png) · [Guest view](Art/SaltBay/SharedLogGuest.png)

**Reproduce.** Face either cut of the log on sand at XZ (2, −3.65). Press E. Try to walk straight away, then side-step around the grounded cut. Have a second player take the opposite end. Walk in parallel, then side-step in opposite directions. Drop one end and recover it. Have the other player jump or quit. Check that the free end returns to the sand and another player can take over. LMB has no log throw. A new run or water return reuses the body and waits for an unoccupied start.

**Iteration.** Initial Console had zero errors and warnings. All three initial cases failed because the ordinary pickup box stopped at 49 cm and the test grip was 57 cm from a cut. Checking the registered log separately preserves ordinary item reach. The next run caught wrists 16–18 cm off the collider. Correcting lean, reach and both wrist targets brought all three through. Added keyboard handoff, axial motion and a post blocking the middle. Five focused cases passed before final stride and bark adjustments. Redirected the walk clip's fore-aft swing with measured movement for backward and side steps. Before the owner limited full transport to a pair, EditMode passed 38/38 in 1.60 s and PlayMode at 16∶10 passed 339/339 in 327.80 s after removing the temporary driver. The revised tests add a solo pull in both directions, a pivot and a disconnect during forward motion.

**Network fixture.** For local QA only copy [LogCarryRun.cs](../../Tools/Tests/LogCarryRun.cs) to Assets/_Project/Tests, run an explicit recompile, then make a macOS Development build of NetworkPlayer. Move the temporary source and its Unity metadata out of Assets, recompile again. Run [network_log.py](../../Tools/Tests/network_log.py) with the app path, a fresh output directory and `--players 4 --profile 3` or `--players 2 --profile 0`. Set `LEAF_TEST_CAPTURE=1` for timestamped host frames. The fixture shares the [loopback launcher](../../Tools/Tests/network_leaf_grip.py), stages players once, uses ordinary owner input RPCs, and disconnects the second carrier. The host camera is staged for inspection. Guests use the gameplay camera. The two extra players watch the same lift. No Steam transport, remote PCs or human input in these runs.

**Pivot trial.** Development build `build_f61c65eff90d` completed with 345 shader warnings and zero errors. All five focused PlayMode cases passed in 6.09 s, including releasing one end mid-stride. With the temporary driver removed, EditMode passed 38/38 in 1.73 s and the five PlayMode cases passed again in 7.77 s. The video shows 391 captured host frames at their original timestamps over 13.07 s, with labels added to identify actions. The checker initially lacked a Python math import. Fixed it and rechecked the original traces. The game processes all finished the trial normally.

The first carrier pulls along the log from 1.15 to 2.24 s, then walks sideways until 3.15 s. Estimate the grounded tip in XZ from the measured heights, axis Z and 1.90 m half-length. Compare its median at 3.41–3.61 s against the spawn point of that cut. The second player joins at 3.62 s. Compare the median Z at 4.64–4.90 s and 6.10–6.33 s. The turn is the additional angle from there to 7.35–7.70 s. Measure the greatest rendered wrist-to-collider gap in each frame between 4.7 and 7.7 s, then take the 95th percentile per seat. The gap is a proxy for reach and does not measure finger contact with bark.

| Players | Link | Solo turn | Far tip drift | Team travel | Further turn | Wrist gap by seat |
| --- | --- | --- | --- | --- | --- | --- |
| 2 | Clean loopback | 17.0° | 1.3–1.6 cm | 1.60 m | 22.5° | 7.2, 5.2 cm |
| 2 | Same delayed profile as below. The relay dropped 34 of 1,597 datagrams. | 16.9° | 1.3–1.6 cm | 1.62–1.63 m | 22.5° | 7.3, 5.5 cm |
| 4 | 140 ms, ±10 ms jitter and 2% configured loss. The relay dropped 122 of 6,277 datagrams. | 16.6° | 1.3–1.6 cm | 1.63 m | 22.3° | 7.1, 6.1, 6.3, 6.3 cm |

The log's centre changed by at most 1 mm along X between the early and late parts of the straight pull. Both carriers and both observers saw the grip count go from one to two, one, then two again. The three peers still present after the guest quit saw the abandoned cut settle and the host release the other end.

**Earlier drag trial.** Development build `build_149d2f467831` completed with 345 shader warnings and zero errors. In both trials the first supported end reached 0.98 m and the other stayed at 0.24 m. The pair raised the centre to 0.99 m, moved 1.59 m and turned. Everyone observed the same grip count through release and re-grip. After seat 1 left, the remaining peers saw the other end stay up and the abandoned end settle at 0.23 m. Both ends settled on final release. Gap is the 95th percentile of the largest of the four rendered wrist-to-box distances per frame between 3.0 and 6.0 s. It does not measure finger contact with the bark.

| Players | Link | Turn | Wrist gap by seat |
| --- | --- | --- | --- |
| 2 | Clean loopback | 23.1° | 5.3, 5.5 cm |
| 4 | 140 ms, ±10 ms jitter and 2% configured loss. The relay dropped 101 of 4,695 datagrams. | 24.1° | 6.3, 6.5, 7.3, 6.7 cm |

The earlier two-player delayed run on build `build_9bae14ed420a` passed before the stride change. The first video and measurements were superseded when solo dragging was removed.

## Free prop motion

**2026-12-25 · NetworkPlayer, Unity 6000.3.19f1, macOS.** [Frame comparison](Art/SaltBay/PropMotion.html) · [Decision](../../Decisions.md#adr-071--free-prop-motion) · [PlayMode cases](../../Assets/_Project/Tests/PlayMode/PropMotionTests.cs) · [Driver](../../Tools/Tests/LeafGripRun.cs) · [Verifier](../../Tools/Tests/network_leaf_grip.py)

**Reproduce.** Drop a cone and a seed on the crown leaf. Jump beside them. Watch them rise and return, then take one as the leaf bends, carry it to the ledge and drop it. On flat ground stand 3.6 m apart. Pick up a cone with E, throw it and have the receiver press E upon seeing the release. Throw it back, drop it, then repeat with a nut. The receiver eats it with Q before passing the shell back. Keep the original catch window of 0.65 s. The separate NetworkPickup scene exercises a parented item on the host.

**Measure.** Use the [standalone instructions](#leaf-grip-under-latency). The eight scenarios run in order 0, 1, 2, 3, 5, 6, 7, 4. The last player exits during a lift. The two added passes cover pickup from sand, both directions, a change of form and agreement on the final resting position. Check a pair and four players with profile 3, then four with profiles 0 and 2. Each process runs the actual scene at a target of 60 fps. Inputs use normal owner requests, with host placement between trials. Only the local UDP relay changes delay and loss. This does not exercise Steam.

Frame comparisons use the rendered GripVisual after IK. During the first loose flight, compare adjacent frames between 2.0 and 4.2 s with both heights between 1.25 and 4.10 m. This excludes the apex, leaf contact and rest. A repeated height differs by less than 0.1 mm. At a catch, measure displacement in the X/Y plane from the last free frame to the first held frame. During each pass, also compare regular 12–21 ms frames. Keep the raw rigidbody trace separate. The Editor tests sample at twice the physics rate.

**Baseline.** Build `build_b5721253b2be` had 11/64 stationary steps for the host cone and 10/60 for the seed. The largest host cone step was 16.5 cm. With four players on profile 3 the biggest guest catch step was 70.2 cm. The original six gameplay checks passed despite these visible problems.

**Iteration.** One intermediate build reported 345 shader warnings and no errors. An early four-player check failed on two replicas at the first frame of ascent. The leaf had reached 12.5 cm locally while a deeper sample was still in transit. Bracing now starts earlier on replicas and the deepest received bend still drives the visible dip. The next build passed the delayed pair and group tests. A clean-network run exposed a timing issue in the driver. Pressing E 140 ms before a throw could expire before the pass arrived. The driver now presses on observing a release. The detector, catch window and throw speed stayed unchanged.

**Editor.** NetworkPlayer was stopped with a clean Console before changes. Explicit recompiles succeeded. EditMode passed 38/38 in 0.96 s. PlayMode at 16:10 passed 334/334 in 344.31 s before the final release blend. The four focused motion checks then passed in 3.74 s, including a simulated 65 cm gap at release. The final PlayMode run passed 334/334 in 385.66 s with the standalone fixture removed. Scripted checks include a leaf launch at 100 Hz rendering and 50 Hz physics, a second pickup, interrupted shell carry, landing after an independent NetworkPickup throw and bracing on a partial leaf-depth update.

**Final standalone.** Development build `build_98f80e743183` succeeded without errors or warnings. The driver was removed from Assets after building. The release now follows the moving root immediately and blends only the offset from the hands. In the delayed four-player run the host cone crossed a maximum of 10.8 cm per normal frame during the two passes, down from 17.0 cm on the baseline. Its visible leaf flight had 0/62 stationary steps and the seed had 0/59. The unfiltered host cone body still had nine repeated physics samples. The three guests had no frozen cone or seed frames in the measured window. The cone peaked at Y 4.43 m on the host and 4.38–4.39 m on the guests. No airborne mesh separation was recorded. The largest guest cone step at catch was 15.5 cm. The nut reached 17.1 cm at catch and 23.4 cm on one earlier flight frame. Individual packet gaps can still compress the displayed flight.

| Players | Added RTT, jitter and loss | Last guest RTT | Lost datagrams | Largest guest cone step at catch | Scenarios |
|---|---|---:|---:|---:|---:|
| 4 | 140 ms, ±10 ms, 2% | 150–184 ms | 363 / 17,554 | 15.5 cm | 8/8 |
| 4 | 115 ms, ±6 ms, 1.5% | 133–134 ms | 328 / 22,030 | 12.8 cm | 8/8 |
| 4 | None | 17 ms | 0 / 18,086 | 11.3 cm | 8/8 |
| 2 | 140 ms, ±10 ms, 2% | 150 ms | 89 / 4,370 | 11.5 cm | 8/8 |

The delayed pair's largest shell step at catch was 21.1 cm. After dropping the returned cone or shell, the final reported X/Y coordinates on guests were within 4.9 mm of the host in these four sessions.

The [comparison](Art/SaltBay/PropMotion.html) uses 36 consecutive measurements per panel. The first pair starts at the host cone's first crossing of Y 1.25 m. The second aligns the first guest's return pass at the frame of the grant. These are frame samples from two separate sessions with the same network profile. The return pass times differ. The receiver used a pre-timed catch in the baseline and the visible throw cue in the final build. Both return throws were requested at the same trial time.

## Repeated leaf bounces

**2026-12-25 · NetworkPlayer, Unity 6000.3.19f1, macOS.** [Rules and heights](SaltBayNature.md#общий-упругий-лист) · [Decision](../../Decisions.md#adr-070--repeated-leaf-bounces) · [Tests](../../Assets/_Project/Tests/PlayMode/SpringLeafTests.cs)

**Reproduce.** Walk onto the blade below the far crown, jump once, then leave the controls alone. Expect a new compression and takeoff on every return. Move left during the rise to leave or toward the shelf to land there. Try again with a friend, a dropped nut and a shell. Drop a boulder above the blade without jumping. The rock should make short hops and keep lifting players. The cone, seed, nut and shell cannot start a series by themselves. Check the [filtered test workflow](#spring-leaves) after an explicit recompile. No mesh bake is required.

**PlayMode.** The first corrected version passed 22/22 SpringLeaf checks in 32.30 s. The two boulder cases passed in 4.19 s after adding a mixed-rhythm test. Four players shared four launches after two jump inputs in the first cycle. Tests also exercise walking and sprinting jumps, a shallow fall, last-moment grip, passenger escape, airborne release, loose prop heights, a boulder sustaining its own cycles, leaving the edge and resetting during compression. The two animal cases start a timed leg on the blade using a temporary placement. Each animal returns, launches once more and clears the rim. Their ordinary routes do not visit the leaf. The first run of the extended suite passed 19/22. The boulder callback needed the downward component of the reported relative velocity. Disabling the simulated 60 Hz frame step for the animal tests aligned their real NGO clock with the test duration.

**Performance.** In the NetworkPlayer lobby in Play Mode use the [CPU fixture](../../Tools/Tests/LeafCost.cs). Run from the project root.

```sh
unity command script run --file Tools/Tests/LeafCost.cs --entry LeafCost.Measure --project-path "$PWD"
```

Apple M3 Pro, warm Editor. Each entry is the median of three run medians in µs per call to SpringLeaf.Advance. Each run uses 31 measured batches after three warmups. Each batch contains 600 steady steps or 40 releases with four controller supports, one nut and two cones. Each release lifted all seven occupants. No managed allocations were measured in these calls. The fixture samples synthetic stationary contacts in isolation. It excludes Unity's simulation, collision callbacks, AI, rendering, network serialization and fixture setup. These numbers do not estimate frame rate.

| Host work | Previous one-shot | Repeatable |
|---|---:|---:|
| Empty | 0.685 | 0.450 |
| Four players and three loose bodies | 6.358 | 6.020 |
| Release step | 16.018 | 17.063 |

During full compression the target depth is fixed. Seven of the eight 20 ms steps now skip the overlap query. The eighth still rechecks all supports and selects per-type heights. Across those eight steps the new code averaged 2.411 µs per step (median of three runs).

**Multiplayer.** Use the [standalone development instructions](#leaf-grip-under-latency). The [runner](../../Tools/Tests/network_leaf_grip.py) at this stage checked six scenarios in the order 0, 1, 2, 3, 5, 4. Reverse the carrier and jumper roles, lift a group with two cones and the seed, throw in flight, drop a boulder between stationary players, then disconnect the carrier. Each participant uses a separate macOS player on one Apple M3 Pro. Profile 3 adds 140 ms RTT, ±10 ms jitter and 2% loss via loopback UDP. No Steam transport or external players. The temporary driver was removed from Assets after building.

[Compare the boulder traces](Art/SaltBay/LeafBounces.html). The original extended build `build_ac3a56bce76e` compiled with 345 shader warnings and no errors. It passed the first six checks, but inspecting the frame samples showed the blade diving 5.9 cm clear of the stone on the third impact. The earlier threshold also counted a partial hop. The release step now considers the approaching stone that caused the bend if it will meet the rising blade within one step. The updated check counts crossings above Y 1.865 m and requires at least four on the host. The old recording contains only three. In the new four-player recording the stone reached five full peaks in 3.9 s. The group reached three. The first two group peaks agreed to within 1 cm on all four displays.

**Final build** `build_89b2da59bd9e` succeeded with zero warnings and errors. The two-player run passed 6/6 with 184 ms RTT and 73 lost datagrams out of 3,754. On the first four-player run at 166–167 ms, one client saw the loose seed peak at Y 4.29 m against the 4.30 m lower bound. The host reached 4.55 m. The client trace showed a pause in the rise. The verifier stopped in phase 2. A repeat with identical code, traffic profile and tolerances passed 6/6 with 153–171 ms RTT, 279 losses in 13,639 datagrams, client seed peaks of 4.47–4.54 m and a maximum recorded wrist gap of 22.7 mm. A delayed replica can still smooth out part of the arc of free items. No global transport or prefab interpolation settings were changed.

**Regression.** The final editor compile and Console were clean. At 16∶10 the main Editor passed all 330 PlayMode tests in 333.81 s, including 23 SpringLeaf cases. All 38 EditMode cases passed in 1.54 s. The test driver and its metadata were moved out of Assets before these runs. This does not retest the earlier narrow Free Aspect camera failure.

## Shared crown leaf

**Historical one-shot trial.** Replaced by [repeated bounces](#repeated-leaf-bounces).

**2026-12-25 · NetworkPlayer, Unity 6000.3.19f1, macOS.** [Rules](SaltBayNature.md#общий-упругий-лист) · [Decision](../../Decisions.md#adr-069--shared-crown-leaf) · [PlayMode cases](../../Assets/_Project/Tests/PlayMode/SpringLeafTests.cs). The game now uses one convex 3.88 × 4.60 m sole at XZ 31.27/−2.61. To regenerate only the plant, use the [bake and filtered checks](#spring-leaves) after an explicit recompile. The original blade, hull and root assets keep their GUIDs. The old shore body is gone. Check the single blade reference and kinematic body on NetworkForage. The scene uses a spawned prefab.

**Repeat.** Place a seed and two cones between four players on the same leaf. Jump vertically, land and let the recoil lift the group. Repeat while picking up the seed, steering east toward the crown, stepping off the western rim, or jumping independently during compression. An empty leaf settles at Y 0.706. A heavy stone stays down. A player released by the leaf cannot start an automatic chain when returning.

**Host tests.** In an isolated copy with its own Library, all 18 SpringLeaf checks passed in 14.33 s. The four-player case includes two simultaneous landings, two stationary passengers and three loose bodies. Other checks include a run-up, leaving the edge during compression, picking up on the last tick, an early voluntary jump, a late reliable grant, release in the air, a boulder and a restart during compression.

**Standalone replay.** Use the [standalone instructions](#leaf-grip-under-latency). The current fixture places all seats on the same blade in phase 2 and records the lowest player and both cone heights. Phase 0 and 1 exchange the host and guest roles. Phase 3 carries and throws a cone. In phase 4 a passenger disconnects during ascent. The remaining peers must observe a free item. Each phase checks the jumper's own recoil and the absence of a chain. All inputs are scripted through the owning NetworkPlayerController after the host places the actors. These are separate player processes on one Mac using loopback, without Steam.

**Results.** The cold development build reported 345 shader warnings and no errors. Build `build_ac230300342a` with protocol 21 succeeded with zero warnings and errors. The four-player delayed test passed 5/5. Each guest link added 140 ms RTT, ±10 ms jitter each way and 2% packet loss. The links dropped 78/3990, 72/3732 and 60/3096 datagrams. Final transport RTT was 167 ms for each guest. The peak of the lowest player was Y 4.73 on the host and 4.72 on each guest. The seed peaked at Y 3.89–3.97 and the higher cone at 2.97–3.01. Both directed flights reached the shelf near X 35.19. All 828 confirmed held flight samples met the 3 cm wrist and 5 mm mesh tolerances.

The two-player run with the same profile also passed 5/5, with a final RTT of 150 ms and 55 of 2815 datagrams lost. Four players with no added latency passed 5/5.

**Regression runs.** The regular Editor passed 18/18 SpringLeaf checks in 25.05 s and the separate Bodun shell replay. The full regular Editor run in Free Aspect passed 324/325 in 320.63 s. The only failure matched the previous two-leaf result for CameraClearanceFramesHeldPropAndReturnsAfterThrow at viewport X 0.07086. At 16∶10 all three CameraClearance cases passed in 3.58 s. All leaf, Bodun and reed cases passed in the full regular Editor run. EditMode passed 38/38 in both Editors (1.50 s in the regular Editor). Restored Free Aspect and stopped Play Mode and auto tick. Final Console had zero errors and the expected damaged-profile warning. In batch mode 324/325 then 322/325 PlayMode checks passed. The shell harvest counted four items instead of three on both runs. Two reed rendering assertions also failed on the repeat. Reverting the isolated copy to the earlier paired plant, meshes, movement and protocol reproduced the same three failures with the original tests. No changes were made to harvest, reed effects or their assertions.

**Capture.** The first offscreen camera render caused a 407 ms gap across the scripted jump input. The first capture run missed the jump. Reproduced the flight with image capture off, then moved the camera warm-up before the input window for a separate visual pass. [Loaded](Art/SaltBay/CrownLoaded.jpg) · [Recoil](Art/SaltBay/CrownRecoil.jpg) Performance and latency checks exclude capture runs.

## Leaf grip under latency

**Historical two-leaf run.** The current fixture uses the [repeatable shared leaf](#repeated-leaf-bounces).

**2026-12-25 · NetworkPlayer, Unity 6000.3.19f1, macOS.** [Spring leaves](SaltBayNature.md#парные-листья) · [Before and after](Art/SaltBay/LeafGrip.jpg) · [Seven-second comparison](Art/SaltBay/LeafGrip.mp4) · [PlayMode cases](../../Assets/_Project/Tests/PlayMode/SpringLeafTests.cs)

**Repeat.** Place a seed at XZ 32.11/−1.40 and stand at 31.41/−1.40 facing east. Have a friend jump on the shore leaf at 30.59/−3.82. Press E as they land, steer toward the shelf on the way up, then drop the seed. Repeat with E just before release. Watch both hands and the seed through the first frame of visible lift. An unclaimed seed should fly separately. A remote peer must wait for host confirmation and should never replay a pickup from the floor once aloft.

**Editor capture.** The comparison shows two actors on the same host, recorded at 30 fps from the side with a follow camera. First playback at 1×, repeat at 1/8×. Both runs use the same positions and press Interact on frame 45. On frame 49 the left/right wrist distances to the authored grip targets fell from 0.740/0.717 m to below 0.001 m. With a nut the worst sample fell from 0.022 m during iteration to 0.005 m in the final capture. The cone and seed stayed within 0.001 m. All five runs reached the ledge with the item, including a seed taken four frames later at 30 fps and seven frames later at 60 fps. Distances measure wrist targets. Fingertip contact with the mesh still needs visual inspection.

**Iteration.** In an earlier standalone build, NGO moved the player between IK and the prop's final update. A one-frame discrepancy reached 0.27 m despite clean Editor captures. Retaining the entire pose in HoldPoint space fixed that case. Two delayed approaches hit the edge near X 33.74 before the steering adjustment. The next four-player run exposed late pickup grants and animator flags. Checking only the airborne animator missed a 0.411 m error in the first displayed frame. A further replay exposed compressed and released depths received between two physics steps. Two observers saw the loose seed launch without the deep dip. The replica now observes each depth change, preserves the first deep dip for up to 50 ms and braces once. In another trial a late ground pose moved both wrists up to 8.4 cm after the grip solve. CarryPose now follows the common wrist motion within a 10 cm limit, without feeding that correction into the next animation frame. The host still owns the launch and grip. Protocol 17 is unchanged.

**Standalone replay.** Check the checkout and Console using the [Editor workflow](#den-cover). For this test only, copy [LeafGripRun.cs](../../Tools/Tests/LeafGripRun.cs) to `Assets/_Project/Tests/LeafGripRun.cs` outside the PlayMode assembly. Use an unused output path. Recompile, check the result, run the build and wait for success. Move the temporary source and its generated meta file together outside Assets and recompile again. The fixture runs only in an explicitly launched macOS development player. It reads local launch parameters and uses the ordinary host, joins, movement and grab RPCs. The host sets each starting position. Runtime Pipeline stays off.

```sh
unity command build run --target StandaloneOSX --output-path Builds/LeafGrip/Trial.app --options '["Development"]' --scenes '["Assets/_Project/Scenes/NetworkPlayer.unity"]' --confirm true --project-path "$PWD"
unity command build status --project-path "$PWD"
python3 -B Tools/Tests/network_leaf_grip.py Builds/LeafGrip/Trial.app Builds/LeafGrip/team --players 4 --profile 3
```

[Launcher](../../Tools/Tests/network_leaf_grip.py) · Each replay needs an empty destination that does not exist yet. Use `--players 2` for a pair and `--profile 0` for the control. Profile 3 uses [one local UDP link per client](../../Tools/Tests/network_latency.py), 140 ms added round trip, ±10 ms jitter each way and 2% loss per datagram. The script tests guest and host pickups during compression, a loose seed, a carried cone thrown after landing and disconnecting mid-flight with a seed. In a group the second pair performs the cone test and everybody observes. The last player exits in flight. Inspect the per-seat CSVs and logs. A grant may arrive after the initial rise. Report that wait separately and require uninterrupted possession from confirmation to release. Compare both wrists within 3 cm and the visual centre within 5 mm of the solved pose, including when interpolation leads the animator.

**Standalone result.** Build `build_0985c4a0274f` succeeded with zero warnings and errors. The first cold build reported 345 shader warnings. All 20 scenarios passed across four scripted sessions on one Mac with separate Unity processes. No client exceptions or assertion failures were logged. Each row counts held flight samples across all screens. RTT is the transport's last reading on each guest. Wrists are measured against the final pose after hand alignment. All visual centres matched to the 0.1 mm resolution of the trace.

| Team | Link | RTT, ms | Held samples | Worst wrist error, mm | Passed |
| --- | --- | --- | ---: | ---: | ---: |
| 2 | Clean | 16 | 409 | <0.1 | 5/5 |
| 2 | Delay and loss | 166 | 402 | <0.1 | 5/5 |
| 4 | Delay and loss, first | 183, 167, 183 | 845 | <0.1 | 5/5 |
| 4 | Delay and loss, repeat | 166, 166, 152 | 824 | 27.7 | 5/5 |

The largest wait to see a confirmed pickup after visible lift was 119 ms on one observer. All eight directed launches reached Y 3.13, with less than 2 mm between the final X coordinates on different screens in the same trial. Loose seed peaks ranged from Y 3.69 to 3.80. Nobody bounced the partner back after landing. The last departure freed the seed for the remaining players. These are local transport trials. Steam connectivity, different devices, human reaction time and pressing E after the server's release remain outside these measurements.

**Regression.** The Editor Console started clean. Explicit recompile completed successfully. Before the final replica adjustments, a Free Aspect run passed 321/322 PlayMode tests in 390.38 s. All 15 leaf cases passed. The previously documented narrow Game view failure in `CameraClearanceFramesHeldPropAndReturnsAfterThrow` reproduced at viewport X 0.07086 against a lower limit of 0.10. The final project at 16∶10 passed 322/322 in 415.84 s, including the camera case and all 15 leaf cases. The five added cases cover pickup during recoil, last-moment pickup with midair release, late interpolation, a delayed grant and two depth messages before one physics step. EditMode passed 38/38 in 0.82 s. The final Console had no errors and one expected warning from the damaged temporary profile test. Restored Free Aspect and capture timing, stopped Play, disabled auto tick and verified a clean NetworkPlayer scene. The temporary fixture is outside Assets. No change to camera settings or the narrow-window issue.

## Spring leaves

**Historical two-leaf run.** The same build entry now bakes [one shared leaf](#shared-crown-leaf).

**2026-12-25 · Unity 6000.3.19f1, macOS.** [Rules](SaltBayNature.md#парные-листья) · [Decision](../../Decisions.md#adr-068--spring-leaves) · [Tests](../../Assets/_Project/Tests/PlayMode/SpringLeafTests.cs) · [Film](Art/SaltBay/Leaves.mp4) · [Plant](Art/SaltBay/SpringPlant.jpg) · [Rebound](Art/SaltBay/Rebound.jpg).

**Repeat in NetworkPlayer.** Select an ordinary founder. At the second hazel take a nut. Walk to the foot of the crown and use E to drop the nut near the centre of the seaward leaf at X/Z 30.59/−3.82. Stand on the leaf at 31.95/−1.40 and press Space without moving. Watch the nut after landing. Repeat with an empty shell, then a cone. Jump east toward the fruit to clear the 1.55 m step. For a paired check leave a player on the seaward leaf and compare a hop onto the other leaf from a walk and a sprint. The second player can jump before recoil. They should never get a second kick in the air.

**Editor.** Confirm the checkout and use the [Unity CLI and Pipeline procedures](#den-cover). The scene spawns [NetworkForage](../../Assets/_Project/Prefabs/NetworkForage.prefab) on the host. Change the shape in [BakeCove](../../Tools/BakeCove.cs) and tune the two SpringLeaf components on the prefab. Only run the bake after an art change. Run from the project root and wait for compilation and each test run to finish.

```sh
unity command editor status --project-path "$PWD"
unity command console status --project-path "$PWD"
unity command script recompile --project-path "$PWD"
unity command script recompile_status --project-path "$PWD"
unity command script run --file Tools/BakeCove.cs --entry BakeCove.BuildLeaves --project-path "$PWD"
unity command test run --mode playmode --async-tests true --filter-type testName --filter SpringLeaf --project-path "$PWD"
unity command test status --project-path "$PWD"
```

**Iteration.** Initial Console showed no errors and a warning from the temporary profile test. Moved both leaves along Z by 0.455 m to clear a tuft. The original seed test passed while a ripe nut barely hopped. The moving support pulled away from the hull by 53 mm at the original 0.12 s release. The authoring pass preserved the old prefab delay even when the code default changed. Verified eight cases after setting both prefab values to 0.16 s and checking convex hull clearance. Loads are sampled again on release. The step, ordinary ledge grace and route around the step are unchanged.

**Partner.** Replaced the initial voluntary timing test with a strong-landing launch. The first early jump test measured only 0.96 m at 26 physics steps. At 60 fps the support could descend between the last grounded frame and takeoff. Restricted the extra probe clearance to takeoff from a moving leaf. A scripted host repeated the manual jump for each delay from zero to seven frames after a friend's landing. At frame 33 relative to that landing all eight heights were 2.34–2.44 m. A stationary partner rose about 3.1 m and never relaunched the first player. The ten focused cases passed in 12.24 s, including the sprint comparison, ordinary jump after stepping off, boulder, restart, held seed, released nut, shell and cone.

**Regression and references.** Explicit recompile succeeded. All 317/317 PlayMode tests passed in 292.04 s, including the ten new leaf cases. All 38/38 EditMode tests passed in 1.37 s. No skips. After reimport the two serialized fields referenced distinct leaves. Each has a kinematic body without gravity, one solid convex SpringHull and a SpringBlade using Cove. Both reported 0.16 s and 8.5 m/s. Combined art uses 12,548 vertices. Each hull has 50. Verified that the prefab change only adds records and references. NetworkPlayer stayed clean with zero placed instances.

**Recording.** Two player objects on a single local host. The second is a spawned network prefab with the Stout appearance. The script set up props and starting positions, drove the movement components and rendered two game views and two external views. In the third take the Stout player never requests a jump. In the fourth take the roles switch. Captured 463 frames at 30 fps. Checked 21 decoded H.264 frames at 1280 × 800. Silent. No external client, Steam session or human group took part. Latency and how players feel about a surprise launch remain open.

**Last-second pickup.** With the seed centre 0.88 m ahead of the feet, Interact missed. The player and free seed went up together and the player briefly stood on it. At 0.70 m the host picked up the seed on frame 45 as the partner landed. On frame 50 recoil launched the holder. Steering east took them to X 34.14, Y 3.13 on frame 78 with the same held seed. The physical grip stayed intact. The visual reach was still finishing for a few frames at takeoff. See the later [grip correction and multi-process checks](#leaf-grip-under-latency). The Console showed one warning after EditMode and zero errors or warnings after the final live check. Restored the Game view, automatic tick and capture timing, stopped Play and verified no dirty scene.

**Map.** Ran six [map views](Art/SaltBay/index.html#current), four story selectors and both throw calculations in Node. Inspected the rendered current and sandbox views. Updated the [2400 × 1620 plan](Art/SaltBay/Playground.png).

## Den cover

**2026-12-25 · Unity 6000.3.19f1, macOS, Metal.** [Rules](SaltBayNature.md#засада-у-норы) · [Decision](../../Decisions.md#adr-067--den-cover) · [Film](Art/SaltBay/Ambush.mp4) · [Tests](../../Assets/_Project/Tests/PlayMode/DenCoverTests.cs).

**Repeat in NetworkPlayer.** Select an ordinary founder. From the gap follow the pale stones toward the crab. Turn right beyond the cache. Wait at X/Z 19.25/8.14. A partner can approach along X 17.3 from the gap, or from the reeds. Check both ends of the passage and run around the wall at X 21.13. Repeat with a held seed. Leave a second player on the den side of the fin at 17.04/9.33. Have them sprint around the north end as the pursuer reaches the corner, then run through the flowers.

**Authoring.** The active Editor project matched the checkout. The Console initially had no errors or warnings. The original 1.2 m box left a standing player visible above the rocks. The first roof cut off the approaching player's face when looking out. Raised the underside from 2.84 m to 3.16 m above the sand. The prefab uses the original Cave object and mesh GUID, one Cove material, 20,202 vertices, 27,758 triangles and four solid boxes. The two wall colliders flank a 2.325 m wide opening. No scene instance overrides. Inspected before and after the prefab bake and reimport. The scene file did not change.

**Crab.** A live art preview changes geometry after the crab has sampled the beach. A second issue was that its old 2.2 m survey ray started inside a tall wall. Start 5 m above sand and ignore colliders whose entire bounds clear the load by starting more than 1.2 m above sand. Start a new host to verify navigation. The shore must reject the direct path from the cache, admit the side route and keep the path to the striking stone.

From the project root use the [Unity CLI and Pipeline procedures](#base-sandbox), including `common-workflows.md`, `build-run-test.md`, `playmode-verification-loop.md`, `scripts.md`, `editor-lifecycle-and-observability.md`, `build-and-compilation.md`, `runtime.md`, `runtime-setup.md`, `prefabs.md` and `capture.md`. Only run BuildDen after changing the [authoring source](../../Tools/BakeCove.cs). Wait for compilation, then for each test run to complete.

```sh
unity command console status --project-path "$PWD"
unity command editor status --project-path "$PWD"
unity command script run --file Tools/BakeCove.cs --entry BakeCove.BuildDen --project-path "$PWD"
unity command script recompile --project-path "$PWD"
unity command script recompile_status --project-path "$PWD"
unity command test run --mode playmode --async-tests true --filter-type testName --filter DenCover --project-path "$PWD"
unity command test status --project-path "$PWD"
```

**PlayMode.** Forced recompilation succeeded. Four focused cases passed in 5.22 s before raising the roof. Tests cover sightlines from sampled cameras to three heights, the side reveal, throwing against a wall and through the opening, carrying the seed through both openings and back via the narrow edge, releasing it, crab routing and the transition from hidden to visible.

**Final geometry.** All **307/307 PlayMode tests passed in 284.74 s**, including the four DenCover cases, three shelf paths, five reed and ten SaltBay checks. All **38/38 EditMode tests passed in 1.47 s**. Zero skipped. In two unsaved habitat rebuilds with temporary asset outputs, the same mesh, anchor and four boxes survived. Independently regenerated the den in memory and compared vertices, triangle indices, UVs and box dimensions to the imported prefab.

**Sightlines.** A separate ray check against the rendered triangles used five heights from 0.65 to 2.42 m above world zero, at five offsets across a 0.58 m wide sample. This approximates a standing silhouette. From the recorded gap, northern and reed cameras the rock hid 25/25 points at the central waiting spot in each case. Each side view hid 0/25. Stepping onto X 17.3 exposed 24/25 to the gap approach. The separate fin hid 25/25 from the reeds at X/Z 17.04/9.33. Different camera angles and wider heads or props can expose the player sooner.

**Recording.** Two player prefabs on one Editor host. The second uses the stout model. Set up the start poses and directed the movement inputs in each take. The [17.4 s clip](Art/SaltBay/Ambush.mp4) uses the gameplay camera for the approach from the gap and for the fin ambush. Two independent staged takes use an external camera to show the waiting spot and the water route. In the last take the escaping player opens flowers. Captured 522 frames at a fixed 1/30 s step, added captions during H.264 export and checked 16 decoded samples at 1280 × 800. Silent. [Outside](Art/SaltBay/Den.jpg) · [Inside](Art/SaltBay/DenInside.jpg) · [Behind the fin](Art/SaltBay/DenSurprise.jpg).

**Scope.** Automatic approval review declined enabling Runtime Pipeline in development builds because it would expose a local command interface. Verified that both build toggles stayed off. Stopped Play and restored the Game view and tick settings. NetworkPlayer stayed clean. The final Console reported zero errors and one expected warning from [the damaged temporary profile test](../../Assets/_Project/Tests/EditMode/GenotypeTests.cs). No separate client, Steam session or human group took part. This test establishes geometry and physical reactions. It does not measure surprise or network latency. Ran all six [map](Art/SaltBay/index.html#current) handlers, four story selectors and both throw calculations with a minimal DOM in Node. Inspected both rendered map layers and updated the 2400 × 1620 plan.

## Reed lanterns

**2026-12-25 · Unity 6000.3.19f1, macOS, Metal.** [Rules](SaltBayNature.md#камышовые-фонарики) · [Decision](../../Decisions.md#adr-066--reed-lanterns) · [Three takes](Art/SaltBay/ReedLanterns.mp4) · [Tests](../../Assets/_Project/Tests/PlayMode/ReedLanternTests.cs).

**Repeat in NetworkPlayer.** Select an ordinary founder, take a cone from the pasture and walk north. Face east near X 6 and Z 10.45. Compare walking the stones at Z 12.5 and crossing the inner bed at Z 10.43. Jump partway, stand still for six seconds, turn and walk back. Throw the cone east from the near end. Ask a partner at the shelf exit to point out where each trail started. Start another outing and check the whole strip is closed.

**Authoring and verification.** The active Editor path matched the checkout. The Console initially had zero errors and warnings. Built the bed with [BakeSaltBay.BuildReeds](../../Tools/BakeSaltBay.cs) on the existing NetworkForage prefab. The points, buds and narrow plumes are baked together. After a forced synchronous import, 24 roots were within 0.000003 m of the Ground collider. One renderer, 19,176 vertices, 22,560 triangles, zero additional colliders, one material. The [shader](../../Assets/_Project/Models/SaltBay/ReedLanterns.shader) compiled on Metal. The scene file did not change. The new component follows the existing network behaviours. Active mutations stayed off.

From the project root, run the first command only to replace this bed after editing the layout. After a C# change explicitly recompile and wait for completion. Use the same CLI and Pipeline procedures as [the base sandbox](#base-sandbox).

```sh
unity command script run --file Tools/BakeSaltBay.cs --entry BakeSaltBay.BuildReeds --project-path "$PWD"
unity command script recompile --project-path "$PWD"
unity command script recompile_status --project-path "$PWD"
unity command test run --mode playmode --async-tests true --filter-type testName --filter ReedLanterns --project-path "$PWD"
unity command test status --project-path "$PWD"
```

**PlayMode.** Initial test compilation used LINQ directly on NetworkList. Replaced that call with enumeration and recompiled successfully. In the first four-case run the fade check sampled too early. The keyboard fixture advances captured game frames independently of the unscaled network clock. The revised check waits for 6.25 seconds on the same host clock as the cups, bounds the wait and checks both timestamps and the actual material property block. Final focused run **5/5 in 10.91 s**. The complete PlayMode assembly at 16∶10 passed **303/303 in 280.89 s** with no skips. EditMode passed **38/38**. Walk and reverse bend, idle closure, jump gap, dry bypass, airborne seed followed by a landing, held and thrown cone, restart and rolling boulder passed.

**Network.** StandaloneOSX Development build `build_0efdae12fc5d` succeeded, no errors. Of 345 shader warnings, 320 were ConvGeneric and 25 Hidden/Sentis. Verified the new behaviour, mesh, material and shader in the build. Disabled Development Runtime Pipeline afterward. Fresh base sessions used protocol 13. Scripted checks used temporary launch fixtures with [the process harness](../../Tools/Tests/pickup_contention.py) and [the localhost relay](../../Tools/Tests/network_latency.py). Each guest had 140 ms added round trip, ±10 ms jitter and 2% simulated loss. Host placement set up each trial. The local controllers sent real move and grab requests. Each count below is from one trial.

| Run | Result | Packets dropped |
|---|---|---:|
| Host and guest | Guest joined a six-cup trail with matching expiry times. The dry path added zero. Walking through the reeds lit 13 cups, throwing a cone updated indices 2, 4 and 6. The restart cleared all 24 on both peers. | 34 / 1,653 |
| Opposing walks and throws | Two players walked in opposite directions and two threw cones. All four saw the same 17 touched indices, directions and deadlines to four decimal places. The trail survived one thrower's departure on the host. | 74 / 2,780 |
| Nut and shell | Guest picked up and threw a ripe nut. After restart the guest ate another and threw the shell. Both peers agreed on indices 4, 6, 8 and 4, 6 respectively. | 24 / 778 |

These were delayed local processes without graphics. Matching state does not establish frame-by-frame visual sync or whether people will fall for the decoy. No Steam session or human group participated. The choice of six seconds and the contact radius remain [P].

**Gameplay camera.** Separately staged two player prefabs on one Editor host. From the den fork the other player and the nearest lights were visible, while the stems overlapped some of the distant cups. [View from the dry lane](Art/SaltBay/TrailPartner.jpg). The final Console reported no warnings or errors. Restored the Editor settings and stopped Play with a clean scene.

**Recording.** Staged Editor host with a moving external camera, hidden HUD, ordinary movement and real cone pickup and throw. Recorded 382 frames at a fixed simulation step of 1/30 s, added captions during H.264 export, then decoded twelve sample frames and verified a 12.73 s silent clip at 1280 × 800. The capture step and network clock differ. Use the PlayMode check for timings. Verified the six [map](Art/SaltBay/index.html#current) handlers, four story buttons and two throw calculations in Node, and inspected the rendered current and sandbox layers.

## West shelf return

**2026-12-25 · Unity 6000.3.19f1, macOS, Metal.** [Trial](../../Decisions.md#adr-065--west-shelf-return) · [Sightlines](SandboxWorld.md#первая-проверка-рельефа) · [Map](Art/SaltBay/index.html#current) · [PlayMode checks](../../Assets/_Project/Tests/PlayMode/ShelfPathTests.cs).

**Reproduce.** In NetworkPlayer start a fresh outing with an ordinary founder. Take the west run-up and step into the gap without jumping. Head toward the crab den. At the pale stones turn left, then back uphill. Walk down with a nut or release it just over the lip with E. From the fork continue north, or walk around the den. To check the view, place a second player on the slope, face west from the opposite ledge and turn back toward the nest from the north fork. Keep the east approach for a separate jumping attempt.

**Terrain.** Blender MCP did not respond. Used Blender 5.3.1 in background mode. A control FBX export matched the original geometry and model streams. Reopened the edited [source](../../Art/Environments/BrineRun.blend), exported the same nine meshes and compared their geometry and model data to [the import](../../Assets/_Project/Models/BrineRun/BrineRun.fbx). Only Ground, Shingle, Waymarks, Fronds and Pollen changed from the control. Ground still supplies both the MeshFilter and MeshCollider. It has 143 triangles after import, two material slots and heights 2.00, 1.25, 0.50 m across the descent. No new scene object or trigger. The original seed and nut still use their own physics.

Re-ran the [same ground grid](#sandbox-terrain-survey) against actual collider heights, without the virtual slope. Values are horizontal metres on the grid, not player travel times. The lower bends allow a slightly tighter turn than the linear estimate.

| Walk only | Before | Imported ground |
|---|---:|---:|
| Shelf to west takeoff | 35.80 | 13.43 |
| Shelf to east rim | 36.80 | 36.80 |
| Nest to crown | 56.01 | 53.82 |
| Nest to shelf | 35.82 | 30.44 |

**Editor.** Started with a clean Console and explicitly recompiled after C# changes. Focused PlayMode filter `ShelfPath` passed **3/3 in 6.97 s**. Walked off the edge, picked up the fallen seed, carried it back up and down to the north trail without jumping. Released a ripe nut using the ordinary grab action and observed it pass the foot on its own. Sampled three lines down the incline and the flat north corridor. Checked the crab's straight approach to the gap and rejection of the slope. Full PlayMode assembly at 16∶10 passed **298/298 in 274.36 s**, no skips. After the run NetworkPlayer was stopped and clean, active mutations disabled. The Editor Console reported zero errors and warnings.

**Views.** Staged two player prefabs on one Editor host for the [overview](Art/SaltBay/WestSlope.jpg) with a free camera and the [north](Art/SaltBay/WestFromNorth.jpg), [downhill](Art/SaltBay/WestToDen.jpg) and [east](Art/SaltBay/WestFromEast.jpg) views with the gameplay camera at 16∶10, UI hidden. The upper and lower paths are both visible from the north. A companion directly ahead can still overlap the player's head. Exercised six map modes, four story buttons, direct links and both throw calculations in Node with a minimal DOM. Inspected rendered SVG layers.

**Network.** StandaloneOSX Development build `build_ab3c2b3d49fc` succeeded. Verified the packed FBX meshes and Littoral shader. The build had 0 errors and 345 warnings from ConvGeneric (320) and Hidden/Sentis (25). Disabled the development runtime pipeline again. Used temporary movement scripts with the existing [localhost relay](../../Tools/Tests/network_latency.py) and [process harness](../../Tools/Tests/pickup_contention.py). Two separate headless players, 140 ms added round trip, ±10 ms jitter and 2% simulated loss. The host set initial positions once. Both players used their own move requests.

- **Carry and departure.** Guest picked up seed 2 at the gap and walked via the fork to the west run-up, down to the north trail and back to the middle of the slope. Settled player positions on host and guest differed by 4, 1 and 2.2 mm respectively. These are endpoint samples. On guest departure the host observed the same seed become free, collider enabled. It settled near X 14.58, Z 4.34. The host walked down until the seed became the current interaction target, then picked it up. The same ID now had holder 0. Relay dropped 47 of 2,393 packets.
- **Earlier checks.** One automatic driver overshot the stopping tolerance on the incline. Reduced its approach speed. A fixed waypoint also stopped the host 90 cm from the seed without acquiring it. Following the detected target instead acquired it at about 79 cm horizontal centre distance. No pickup range or movement tuning changed.
- **Passing.** Host sprinted down along X 14.01, guest up along X 15.09. They crossed near Z 5.1. Both players were grounded on all 163 host samples over 2.8 seconds and ended at opposite levels. Final positions agreed to about 1 mm. Relay dropped 15 of 517 packets.

No human group or Steam session took part. Whether players discover the route, prefer to jump or choose to stay with the crab is open. Used Unity CLI and Unity Pipeline with the [project-targeted commands](#wet-clay) and the [verification procedures](#base-sandbox).

## Sandbox terrain survey

**2026-12-25 · Design estimate [P].** [Sandbox plan](SandboxWorld.md) · [Layout 02](Art/SaltBay/index.html#sandbox). Read-only Unity CLI and Pipeline inspection in the open NetworkPlayer scene, macOS, 6000.3.19f1. Verified the project path, scene, ordinary session flags, five spore locations and NetworkForage markers relative to Seed source. ForageRoute and active actions were off. Console showed zero errors and warnings before and after the survey. Play stopped and scene clean. No runtime edits or PlayMode tests in this design pass.

**Method.** Raycast down from Y 9 onto the Ground collider. At X 13.45, 14.55 and 15.65 the high surface ends at Z 3.00 at Y 2.00. The next 0.01 m sample is on Y 0.50. The lower corridor along X 17.30 from Z −0.58 to 12 is level. The older [authored walk](#salt-bay-layout) still measures 63.65 m along its selected centreline. That centreline differs from a shortest walking route.

For the comparison, sample X −7 to 41 and Z −6.5 to 14.5 on a 0.25 m grid. At each point require a centre at or above Y −0.05 and eight heights on a 0.30 m radius within 0.18 m of that centre. Use shortest horizontal distance with eight neighbours, no diagonal corner cutting and at most 0.60 m of rise or fall per metre. Change only sampled heights over existing ground at X 13.45–15.65 and Z 3–6.70 to interpolate from Y 2.00 to Y 0.50. No collider was built.

| Between snapped X/Z points | Existing terrain | With virtual west slope |
|---|---:|---:|
| Shelf (17.25, 0) to west takeoff (14.5, 1) | 35.80 m | 13.58 m |
| Shelf to east rim (20, 1) | 36.80 m | 36.80 m |
| Nest (−2, −3.75) to crown (37.5, 0.5) | 56.01 m | 53.96 m |
| Nest to shelf | 35.82 m | 30.58 m |

This estimates continuous ground support with no jumping or dropping. It excludes other colliders, dynamic actors, ledge tolerance, camera, terrain seams, motion and grip. Check both directions on a mock-up, including crab navigation, item rolls and ordinary player choice. The comparison cannot predict actual recovery time or interest.

**Map checks.** Exercised the six view handlers, four story selectors and both throw calculations in Node with a minimal DOM. Rendered the current and proposed SVG layers separately and inspected the layout. The [full-size plan](Art/SaltBay/Playground.png) is a snapshot of the proposed layer. Browser interactions and in-game feel remain untested in this pass.

## Base sandbox

**2026-12-25 · Unity 6000.3.19f1, macOS.** [Decision](../../Decisions.md#adr-064--base-sandbox-first) · [Player-facing rules](SPEC.md#как-должна-ощущаться-игра) · [Separate lab](ActiveMutations.md#как-попробовать-сейчас).

Start NetworkPlayer, select a founder and create a fresh outing. F1 should show the clay tip and F2 satiety control. Open F2 and check that no gene buttons appear. C and V have no ability. Absorb a spore and check that a passive trait still appears. For an explicit action trial only, enable `Enable Active Mutations` on PickupSession before starting the scene on every peer or launch each development build with `-plyukhActions`. The F2 grants in that trial require a temporary profile. The historical action checks below assume this opt-in. The orchard and action-dependent sandbox scripts opt in automatically.

The Editor Console started clean. Explicit recompilation reported no errors. Both focused PlayMode checks passed. [Fresh outing](../../Assets/_Project/Tests/PlayMode/PlaytestSceneTests.cs) covers F1, F2, direct grant requests and the fixed, all-action and mixed spore pools. [Existing descendant](../../Assets/_Project/Tests/PlayMode/NetworkPlayerSceneTests.cs) reconnects a child with both action genes on a temporary test profile. The initial fixture used an unrelated founder and then tried to add a second copy through a grant limited to one. The final fixture uses the profile's actual parent and homozygous test genotypes. It checks private copies, hidden attachments and ignored action requests. The first assembly run had 11 failures in action fixtures. UnitySetUp loaded the scene before the keyboard setup enabled the trial. A shared scene loader now applies the `ActiveMutations` category to the test instance before session startup and removes the callback immediately after load. The isolated category passed **12/12** after the fix. The final PlayMode assembly passed **295/295** in 257.62 s at 16∶10. EditMode passed **38/38**.

In a separate Editor run the Create run button started a fresh host using protocol 9. Both permission checks and the MutationActions component were off. Opening the cheat panel exposed no mutation lab. The live shore contained one Bodun, one collector, one boulder, three cones, two nuts and a clay strip. No remote client or human group participated in this check. It verifies availability and leaves the [free play question](SandboxActions.md#как-проверить-с-друзьями) open.

Use Unity CLI and Unity Pipeline from the repository root with `--project-path "$PWD"`. Follow the [Editor commands](#wet-clay) and use `--filter-type testName --filter BaseSandbox` for the focused pair. Procedures used include `playmode-verification-loop.md`, `build-run-test.md`, `common-workflows.md`, `scripts.md`, `editor-lifecycle-and-observability.md`, `build-and-compilation.md` and `runtime.md`.

## Wet clay

**2026-12-25 · Unity 6000.3.19f1, macOS, Metal.** [Rules and tuning](SaltBayNature.md#скользкая-глина) · [Watch the comparison](Art/SaltBay/WetClay.mp4) · [PlayMode tests](../../Assets/_Project/Tests/PlayMode/WetClayTests.cs) · [Decision](../../Decisions.md#adr-063--wet-clay).

**Reproduce on the upper shore.** Start NetworkPlayer. Walk across the sand, then along the rusty strip beside the boulder. Release movement at full walking speed. Repeat with reef plates. Push across the strip with a second player. Try catching the boulder from the far side. To see the animal overshoot, move the boulder clear, ring the edge of the plate nearest the cones and remove the noisemaker during the warning.

**Editor.** Started with a clean Console and explicitly recompiled after C# changes. The final PlayMode assembly passed **293/293 in 267.69 s** at 16∶10. The earlier focused run passed 7/7 in 17.37 s. Checked turning, jumping out of a push, grip on exit, a real eat/drop/pickup sequence, airborne and restart cleanup, a miss and an obstructed skid with no second kick. An early shell test missed a pickup. The revised test waits for settling and checks the actual target before requesting pickup. Verified one WetClay reference, one mesh with 1,911 vertices, SlickSilt dynamic friction 0.065, no added collider and no dirty scene. Rebuild only this strip with [BakeSaltBay.BuildClay](../../Tools/BakeSaltBay.cs).

| Check | Dry sand | Wet clay |
|---|---:|---:|
| Walk at 4 m/s then release | 0.296 m | 1.234 m |
| Same release with reef plates | — | 0.509 m |
| Rolling boulder at 3 m/s, 40 fixed steps | 1.485 m | 2.083 m |
| Upright cone launched horizontally at 3 m/s, 30 fixed steps | 0.758 m | 1.506 m |
| Unobstructed missed charge, distance beyond the planned stop | — | 1.050 m |

**Regressions found.** The first full run passed 291/293. Uniform traction loss left too little sprint speed on the short run to the hazel, and an outer pusher on clay lost contact at step 19. Let aligned forward strides retain 62% acceleration at full slip while braking and sharp turns retain 24%. Both cases passed separately. The first four-process test at 80 ms still showed all four contacts on only 51/63 host frames. The stone drifted about 15 cm across the row. A trace showed one outer player passing the edge of the contact arc after 1.45 s. Stopped the intermediate rerun to fix that case. The four-wide arc needs about 49° at the ends. Allow 52° of steering during a group push, retaining the existing 40° when alone. Extended [the four-player PlayMode check](../../Assets/_Project/Tests/PlayMode/BoulderTests.cs) to 80 steps and added a 6 cm lateral limit at the end.

**Network.** Final StandaloneOSX Development build `build_372e4dbfd8fa` succeeded with zero errors and zero warnings. On the first build `build_195e2e4f97f6`, 345 shader warnings comprised 320 ConvGeneric variants and 25 Hidden/Sentis warnings. Verified the material, physics material, texture and mesh in its packed assets. Disabled Development Runtime Pipeline again. The two-process [boulder fixture](../../Tools/Tests/network_boulder.py) stages the release at the same time on both peers. The host simulates the rigidbody. The guest sends its own movement requests. At 1.02 s both stop pushing. The position comparison below uses one sample four seconds after release. Peak error during the slide was not measured.

| Added round trip | Dropped packets | Simultaneous contact frames, host and guest | Stone x on host | Position difference |
|---|---:|---|---:|---:|
| 0 ms | 0 | 29/29 and 28/28 | 5.566 m | 1.9 cm |
| 80 ms | 0 | 29/29 and 29/29 | 5.565 m | 2.8 cm |
| 140 ms, ±10 ms jitter, 2% simulated loss | 13 | 29/29 and 29/29 | 5.566 m | 3.6 cm |

**Four players.** From the original stone start, one outer pusher is on clay while the other feet are on dry sand. With 80 ms added round trip the host and three clients reported all four pushing together on 63/63 samples each, twice. Lateral displacement after coasting was 0.009 m both times. The largest final position difference rounded to 6 mm.

Also passed dry-ground boulder pushing, ramp catch, release, back impact and opposing pushes with a disconnect. The delayed Bodun pair passed both interceptions and produced one harvest when the guest left during the final warning. The relay dropped 30 of 1,161 packets in that run.

**Additional two-player check.** In a separate scripted run on build `build_06b780a5c907` before the group steering change, at 140 ms added round trip with jitter, the guest moved for 0.98 s and released. Final host/guest x differed by 0.9 mm on sand and 1.4 mm on clay. Then the host cleared the original boulder, rang the right rim and moved away the cone. Both saw Miss end at (−1.369, 5.986) in x/z. A second attempt put a loose cone 5.72 m along the line. Both saw Butt end at (−2.359, 3.913) after a short follow-through. The relay dropped 33 of 1,447 packets. These observations used a temporary fixture.

**Recording.** Staged Editor host before the group steering change, with one active character and an external camera, 382 frames at 30 fps. Verified 11 decoded frames and 12.73 s duration. The first two shots use the same release speed with less than 4 cm between release points along x. The distance graphic uses the same constant braking rates as the measured stops. The third uses a real push into a placed cone. The fourth clears the stone and removes a cone after it rings the plate. Captions are added on export. Silent clip. Automated sessions use localhost and provide no human assessment of feel.

From the project root use the Unity CLI and Pipeline procedures in [the Bodun run](#bodun). References included `playmode-verification-loop.md`, `build-run-test.md`, `scripts.md`, `editor-lifecycle-and-observability.md`, `build-and-compilation.md` and `runtime.md`.

```sh
unity command script run --file Tools/BakeSaltBay.cs --entry BakeSaltBay.BuildClay --project-path "$PWD"
unity command test run --project-path "$PWD" --mode playmode --async-tests true --filter-type testName --filter NetworkPlayerSceneTests.Clay
unity command test run --project-path "$PWD" --mode playmode --async-tests true --filter-type assembly --filter SporeSlop.PlayModeTests
python3 Tools/Tests/pickup_contention.py Builds/Clay/Slide.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --clay
python3 Tools/Tests/pickup_contention.py Builds/Clay/Slide.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --boulder-four
python3 Tools/Tests/pickup_contention.py Builds/Clay/Slide.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --boulder
python3 Tools/Tests/pickup_contention.py Builds/Clay/Slide.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --bodun rough
```

## Bodun contact

**2026-12-24 · Unity 6000.3.19f1, macOS, Metal.** [Trial rules and measurements](SaltBayNature.md#столкновение-с-плюхом) · [Watch five impacts](Art/SaltBay/BodunContact.mp4) · [PlayMode cases](../../Assets/_Project/Tests/PlayMode/BodunTests.cs) · [Delayed pair](../../Tools/Tests/network_bodun.py)

**Final result.** Explicit compilation succeeded. The full SporeSlop.PlayModeTests assembly passed **286/286 in 241.09 s** at 16∶10. Includes 152 movement cases and 114 NetworkPlayer scene cases, 19 of those covering Bodun. Both plates alone and plates combined with fins kept the character grounded. A carried nut retained its holder. Health was unchanged in the measured contacts. Verified NetworkForage with the original plate reference and two serialized values, 0.44 m lift and 0.74 m displacement. Restored Free Aspect, capture step, background, runtime pipeline and auto tick settings. NetworkPlayer was clean in Edit Mode with zero Console errors or warnings.

**Reproduce.** In NetworkPlayer place one player between the animal and the first bush, about 2.3 m ahead of the animal. Have the other release a shell on the plate or throw a cone at the centre. Wait for the first flinch. Try a sidestep, then try standing about half a metre off the line. Compare a centred hit with fins, a belly or reef plates. On dry ground the first two change height and the last keeps the player on their feet. Hands occupied with an ordinary prop should keep their grip.

**Capture.** Recorded a staged Editor host at 1280 × 800. Each take uses a cone dropped on the plate, an external camera and the same test position except for the side hit. For the last three takes restored the original individual before applying each selected trait through TryAbsorb. The separate PlayMode cases use actual spore pickup. The silent video has 570 frames at 30 fps. Order from the start is direct, grazing, heavy belly, fins and plates. Each take runs 3.8 s. The observed root rises were 0.439, 0, 0.285, 0.659 and 0 m.

**Network.** Final macOS Development build `build_414ccc3a0494` succeeded with zero errors or warnings. The earlier build `build_6f3a061603e6` reported 345 Inference shader warnings. Used two headless local processes and Unity Transport via a loopback relay. The host stepped across the line after a remote shell drop. For the other direction the fixture positioned the guest in the lane and released a cone above the plate. On both peers the poses progressed from Startle to Toss. The guest then disconnected during a third warning and the host completed the harvest. These runs exercise replicated motion and pose events. They do not measure how human players judge the timing.

| Added round trip | Packet loss | Host / guest warning on first rush | Largest difference in observed peak | Largest difference in position on return |
|---|---|---|---|---|
| 80 ms | 0 of 1560 | 1.498 / 1.497 s | 4 mm | 3 mm |
| 140 ms, ±10 ms jitter | 31 of 1196 | 1.508 / 1.314 s | 5 mm | 4.2 cm |

**Plated guest.** In a separate 80 ms run a guest picked up a spore restricted to ReefPlates. Both peers read the expressed trait before the cone drop. Both recorded Startle → Stumble on the guest and a maximum root height of 1.080 m, equal to standing height. Positions on return differed by 1 mm. The guest left during the third warning and the harvest completed.

**Jumping guest.** In the jump scenario the guest sends a real jump request 1.17 s after observing the warning. At 140 ms added round trip and ±10 ms jitter the relay dropped 28 of 1103 datagrams. The host and guest saw a rise of 1.200 m and 1.196 m respectively. Both saw the animal continue to the bush. No second impulse occurred.

**Viewer.** Open [the local comparison](Art/SaltBay/BodunContact.html) beside its MP4 and poster. Ran headless Chrome at 1280 and 390 px. All five chapter starts, contact stills, height labels, replay, playback rate and page widths passed.

**Jump timing.** The first full run passed 284/285. A single late-jump check reported an apparent apex of 0.174 m. The live host trace showed a 1.2 m jump and two possible animal paths. The controlled early/late pair initially disagreed with that trace. The keyboard fixture advanced gameplay by 1/60 s per rendered frame while NGO kept server time. For these two cases we disable the forced capture step, record the entire arc and distinguish a clean jump from a horn stop beneath a rising capsule. The keyboard fixture restores its previous step on teardown. Both cases retain the 1.2 m jump assertion. The Jump filter then passed 33/33 in 32.39 s.

Use the [Editor workflow](#bodun) with a fresh NetworkPlayer Development build from this revision. The `--bodun` fixture now checks two player contacts before the disconnect. To repeat the network conditions from the project root, run the following commands.

```sh
python3 Tools/Tests/pickup_contention.py Builds/Contact/Horns.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --bodun pair
python3 Tools/Tests/pickup_contention.py Builds/Contact/Horns.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --bodun rough
python3 Tools/Tests/pickup_contention.py Builds/Contact/Horns.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --bodun plates
python3 Tools/Tests/pickup_contention.py Builds/Contact/Horns.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --bodun jump
```

## Bodun

Historical first trial before player knockback. For current results see [Bodun contact](#bodun-contact).

**2026-12-24 · Unity 6000.3.19f1, macOS, Metal.** [Watch three throws](Art/SaltBay/Bodun.mp4) · [Trial rules](SaltBayNature.md#бодун-на-поляне) · [PlayMode cases](../../Assets/_Project/Tests/PlayMode/BodunTests.cs) · [Delayed pair](../../Tools/Tests/network_bodun.py)

**Reproduce.** Host NetworkPlayer and approach the three cones. Face the first bush across the ringing plate at XZ (−2.83, 5.43). Take a cone with E and throw with the left mouse button from about three metres away. Aim near the centre for the bush and towards the near rim for the striped stone. The exact approach varies as the animal grazes. For a reliable drop, eat the low nut with Q and release the empty shell over the plate with E. A second player can step in during the warning. Try the same object on plain sand and the shell on the collector's rock below.

**Authoring and capture.** [BakeSaltBay.BuildBodun](../../Tools/BakeSaltBay.cs) replaces the Pasture subtree of NetworkForage and writes nine shared meshes. The runtime instance comes from that prefab. Verified one animal, one dispatcher, 12 mesh filters and all serialized animal object references. No new scene registration. Staged three takes on an Editor host with an external camera, resetting the clearing between takes and placing the player in the path for the second take. All throws used PlayerGrab, normal gravity and contact. The bush dropped its upper nut only in take one. The second stopped at Snort and the last moved the stone from XZ (−1.90, 2.10) to (−1.30, 3.42). The silent recording contains 450 frames at 30 fps.

**Network.** macOS Development build `build_5f3371074217` succeeded with zero errors and 345 Unity Inference shader warnings. Used separate host and guest processes with 80 ms added round trip on loopback. The guest picked up the nut, ate it and dropped the shell. The host started walking across the line 0.35 s into the warning. Warning durations were 1.507 s and 1.478 s. Both observed Warn → Rush → Snort → Return and the same stop at XZ (−4.008, 0.337) to the nearest millimetre. The guest reused the same shell and disconnected during the second warning. The host finished one rush against the ripe bush. The separate orchard check passed on both peers, covering shell collection, gestures, taking the shell back and the remote harvest. These are scripted tests on one Mac. Readability for a pair of friends and Steam transport remain untested.

**Packet loss.** Repeated the interception and guest departure with 140 ms added round trip, ±10 ms jitter and 2% configured independent loss. The relay dropped 24 of 791 datagrams in this run. Warning durations were 1.499 s on the host and 1.498 s on the guest. Both saw a stop at XZ (−4.058, 0.339). The second charge still harvested once after the guest left.

**PlayMode.** Explicit recompile succeeded. NetworkPlayerSceneTests passed **105/105** at the project's usual 16∶10 in 151.51 s. All ten Bodun cases also passed at Free Aspect. They exercise an actual throw and shell drop, a second knock during wind-up, picking a cone back up in time, player and boulder interception, the plate's rim, a miss, the gust direction and restarting mid-rush.

**Open camera issue.** Free Aspect at 566.5 × 574 passed **104/105** in 151.28 s. CameraClearanceFramesHeldPropAndReturnsAfterThrow measured viewport x = 0.071 against a minimum of 0.10. On a separate host, grab the test fruit at the spawn and project it 0.95 s later. Repeated with the animal component and pasture disabled during play. The x values were 0.071 and 0.073 at the narrow aspect, 0.236 and 0.237 when reprojecting those poses at 16∶10. Camera code and assertions are unchanged.

From the project root use Unity CLI with the project open. For the Python scenarios supply a NetworkPlayer Development build made with Runtime Pipeline enabled and point `--unity-cli` at the same CLI. Restore the original development setting after building.

```sh
unity command test run --project-path "$PWD" --mode playmode --async-tests true --filter-type testName --filter NetworkPlayerSceneTests
unity command test status --project-path "$PWD"
python3 Tools/Tests/pickup_contention.py Builds/Bodun/Trial.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --bodun
python3 Tools/Tests/pickup_contention.py Builds/Bodun/Trial.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --bodun rough
python3 Tools/Tests/pickup_contention.py Builds/Bodun/Trial.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --orchard
```

## Nest and terraces

**2026-12-24 · Unity 6000.3.19f1, macOS, Metal.** [Six matched comparisons](Art/SaltBay/Clifftop.html) · [Watch the clutch and crossings](Art/SaltBay/Clifftop.mp4) · [Art notes](ArtDirection.md#гнездо-и-уступы)

**Reproduce.** Host NetworkPlayer with the ochre founder. From XZ (1.43, −3.43) turn to yaw −86°, tilt 10° and walk west into the nest. Look at the pressed entrance and the three suspended pods. Follow the rising sand toward the marked lip at X = 16. Jump east to X = 18.6, return west, then walk onto the lower shelf and follow the pale stepping stones around the green route.

**Authoring.** Follow the [triangulated export](#open-water) for [BrineRun](../../Art/Environments/BrineRun.blend). Keep UV0 on Arch, Cradle, Shingle and Waymarks. Its integer U bands select the surface in [Littoral](../../Assets/_Project/Models/BrineRun/Littoral.shader). Wood uses the fractional U for angle and V for distance along the stem. Stone uses V for tone. Ground keeps its atlas cells, beach UV and UV2 footprint tags. The shader reads the existing Chop texture. To restore the materials and arch fill light on a clean scene, run `unity command script run --file Tools/BakeTide.cs --entry BakeTide.Build --project-path "$PWD"` from the project root. [BakeTide](../../Tools/BakeTide.cs) now binds Littoral to the four decorative meshes and the secondary ground slot, superseding the earlier Estuary assignment below.

**Asset checks.** Blender 5.3.1 compared the exported transforms and all five untouched FBX geometry streams, including Ground, against the starting file. Checked mesh intersections for disconnected details, excluding the raised shell markings. Lowered a chip at the nest after checking the [hand and swing clearance](#grip-at-the-nest). Confirmed in Unity after reloading that the collider and MeshFilter share the 178-vertex Ground mesh. The scene diff contains five material reference changes. Final imported vertex counts were 16,441 on Arch, 11,919 on Cradle, 45,416 on Shingle and 3,904 on Waymarks. The initial Shingle revision with turf had 115,169. This comparison measures vertices only.

**Scripted host.** At 30 Hz, with normal movement and no sprint, the two jumps launched at X = 15.656 and 18.964 m. The peak root height was 4.278 m from 3.08 m. The player came to rest on the opposite sides at X = 19.152 and 15.468 m. The [egg view](Art/SaltBay/ClifftopEggs.jpg) used NestShells with six temporary display entries, one spent and one selected. This exercise checked layout without breeding or changing saved characters.

**PlayMode.** Started with a clean Console. The first lit pass produced three Metal errors from an HLSL reserved word. Renamed it, reimported and verified the live shader with zero messages. Explicit recompile succeeded. NetworkPlayerSceneTests passed **95/95** at 16:10 in 115.53 s after reopening the scene, including the nest rescue span, camera clearance and sand tests. Restored Free Aspect, background and auto tick settings. NetworkPlayer was clean in Edit Mode and the live Console reported zero errors and warnings.

**Capture.** The HUD was hidden. The six pairs match camera position, rotation and field of view at 1440 × 900. Play and Run use the gameplay camera. The two nest shots and [return crossing](Art/SaltBay/ClifftopLeap.jpg) in the film use staged cameras. The outbound crossing uses the gameplay camera. Encoded 450 frames and checked seven decoded H.264 frames at 1280 × 800. The comparison slider and all six tabs passed in Chrome at widths 1280 and 500. No remote-client run or frame time benchmark.

Unity CLI and Pipeline references used were `playmode-verification-loop.md`, `build-run-test.md`, `scripts.md`, `runtime.md`, `build-and-compilation.md` and `editor-lifecycle-and-observability.md`.

## Open water

**2026-12-24 · Unity 6000.3.19f1, macOS, Metal.** [Five pairs of views](Art/SaltBay/Swell.html) · [Watch the swell](Art/SaltBay/Swell.mp4) · [Above the reefs](Art/SaltBay/SwellSurf.png) · [Art notes](ArtDirection.md#море-за-гнездом)

**Reproduce.** Start a local host in NetworkPlayer. Take the ochre founder to XZ (−1.72, −5.51), just inside the lip at the nest. Turn the gameplay camera to yaw 161°, tilt 14°. Check for the arch on the right, glints on open water and white swash moving around individual reefs. Walk back to XZ (−2.75, 2.72) and look west past the hazel. Check the fruit against the cooler cliffs. The new water has no collider. The existing fall return still owns the outcome.

**Export.** In [BrineRun.blend](../../Art/Environments/BrineRun.blend) export triangulated meshes with −Z forward and Y up. Exclude AmberSeed and Offshore for [BrineRun.fbx](../../Assets/_Project/Models/BrineRun/BrineRun.fbx). Export just Offshore to [Offshore.fbx](../../Assets/_Project/Models/BrineRun/Offshore.fbx). Preserve UV0 on both cliff meshes for surface type and tone. Blender 5.3.1 compared the FBX transforms and eight unchanged geometry streams against the pre-edit file. Only Stacks changed there. Keep Offshore outside the camera clearance list.

**Rebuild.** Open a clean NetworkPlayer scene in Edit Mode. From the project root run `unity command script run --file Tools/BakeOcean.cs --entry BakeOcean.Build --project-path "$PWD"` via Unity Pipeline. [BakeOcean](../../Tools/BakeOcean.cs) also sets the scene lighting. For a different sun direction change the rotation in Build before rebaking. Shoals holds the distance to the intersection with Y = −5.3 m and the projected shadow. Its 128 m square covers the play area and nearby shoals. It fades toward open water outside that patch. Chop supplies tileable ripple slopes and height. There is no live shadow or reflection from moving props in the sea.

**Checks.** Started with a clean Console. Three asset version warnings appeared on importing a shader include ahead of its dependants. Reimported all three shaders and checked their support and messages after reloading the saved scene. All three reported support with zero messages. Explicit recompile succeeded. Checked Ground still uses CoveSand and Estuary with its MeshCollider. Stacks uses Strata with 32,848 vertices. TideArch/Horizon uses Offshore and Strata with 66,012 vertices. TideArch/Tide uses the 25,921-vertex Swell mesh and OpenWater, with both textures assigned. Neither sea nor islands have colliders. In Play Mode the camera proxy for Stacks spanned 56 × 38 m in XZ, down from 126 × 110 m before the work.

**PlayMode.** NetworkPlayerSceneTests passed **95/95** at 16:10 in 112.12 s after reopening, including nest clearance, fast turns, hanging, rescue framing and return from a fall. Restored Free Aspect, auto tick and background settings. NetworkPlayer was clean in Edit Mode. The final live Console reported zero errors and zero warnings.

**Capture.** Scripted solo host. All five before and after pairs match camera position, angles and field of view at 1440 × 900. Edge and Game use the shoulder camera. The other views use fixed cameras. The 15 s clip starts with four seconds of the gameplay camera, then uses three staged views. HUD hidden. Captured 450 frames at a fixed 30 Hz and decoded seven samples of the H.264 file. Checked all five views and the slider in Chrome at widths 1280 and 500. No frame rate benchmark or remote-client run.

Unity CLI and Pipeline references used were `playmode-verification-loop.md`, `build-run-test.md`, `scripts.md`, `runtime.md`, `build-and-compilation.md` and `editor-lifecycle-and-observability.md`.

## Arch beach

**2026-12-24 · Unity 6000.3.19f1, macOS, Metal.** [Five pairs of views](Art/SaltBay/Headland.html) · [Watch the harvest](Art/SaltBay/Headland.mp4) · [Art notes](ArtDirection.md#берег-у-арки)

**Reproduce.** Host NetworkPlayer with the ochre founder. Look past the striped stone at XZ (−3.9, 3.55). Compare the loose nut on sand and the high one in the crown. With empty hands, face the trunk from (−3, 3.60). Press E twice in quick succession to shake and catch, then Q to eat. Check both palms against the uneven rim, drop the shell and pick it up again. Follow footsteps over both halves of the beach and onto the ramp. Roll the stone past the new roots through the grass. Compare the other rosette by the ridge.

**Art sources.** In [BrineRun](../../Art/Environments/BrineRun.blend), Ground now has a distinct material slot for the first 13 × 15 m quad. UV0 spans its colour and normal maps. The second UV layer (Surface, Unity UV2) retains the previous palette coordinates for all triangles, including the ramp. Preserve both layers when exporting with triangulation and exclude AmberSeed and Offshore as described in [Open water](#open-water). Blender 5.3.1 removed the old floating sand flecks from Shingle. Compared the FBX transforms and all seven other mesh streams with the prior export. The collision surface keeps its shape.

**Rebuild in Edit Mode.** Run each entry via Unity Pipeline from the project root with the NetworkPlayer scene open. [BakeCove.Build](../../Tools/BakeCove.cs) owns the trunk, fixed roots, stone ledges and palette. [BakeSaltBay.BuildFruit](../../Tools/BakeSaltBay.cs) updates Ripe, Hollow and Dune in place. The centre row sampled by existing props still matches all 24 original swatches. The crown mesh, both hulls, NetworkForage and SaltNut prefab files matched their starting bytes. [BakeTide.Bake](../../Tools/BakeTide.cs) writes the 1024² sand maps and URP Lit material. BakeTide.Build binds both ground materials and places the shadowless warm light. At this point the two beach triangles used CoveSand and the other 97 used Estuary. [Nest and terraces](#nest-and-terraces) replaced that second assignment with Littoral. Leaving the second slot on the embedded FBX material had looked similar in the Inspector.

**Checks.** Clean Console before editing. Explicit recompile succeeded with no errors or warnings. The first PlayMode filter matched 34 tests, all passed including all six sand checks. After saving and reopening, NetworkPlayerSceneTests passed **95/95** at 16:10 in 114.77 s. The suite includes both beach triangles, the ramp transition, the rock exclusion, the palms on the nut and shell through a second pickup, eight hazel checks and nine plant checks. Toggling only the new light on consecutive renders with a fixed camera changed the red channel by more than three levels in 70,975 of 256,000 pixels. Restored Free Aspect and the original Editor background and tick settings.

**Capture.** Scripted solo host. All five image pairs use matching camera positions at 1440 × 900. The shoulder view uses the gameplay camera with the HUD hidden. The other views and silent clip use staged camera positions. The script drives the creature, shakes, catches, eats via ConsumeRpc and launches the stone at 5.7 m/s. Checked five pairs, the range control and the active view at 1280 and 500 px in Chrome. Decoded seven frames of the 15 s, 450 frame H.264 recording at 1280 × 800. The second camera pass shows the [caught nut](Art/SaltBay/HeadlandHeld.jpg) and its [shell](Art/SaltBay/HeadlandShell.jpg) clear of the leaves. Unity was stopped on a clean scene with no Console errors or warnings. No new multiplayer session or performance measurements. Check the additional material and light in a Development player before widening the area.

Unity CLI and Pipeline references used for this run were `playmode-verification-loop.md`, `build-run-test.md`, `scripts.md`, `runtime.md`, `build-and-compilation.md` and `editor-lifecycle-and-observability.md`.

## Coastal grass

**2026-12-24 · Unity 6000.3.19f1, macOS, Metal.** [Four matched comparisons](Art/SaltBay/Meadow.html) · [Walk, shake, catch and roll](Art/SaltBay/Meadow.mp4) · [Visual goals](ArtDirection.md#прибрежная-трава)

**Reproduce.** Host NetworkPlayer, select the ochre founder and walk from XZ (−5.22, 1.79) toward (−5.22, 4.78) by the arch hazel. Watch the grass part, a small pollen cloud rise and the stems recover. Aim at the trunk from (−3.0, 3.60) with empty hands and press E twice to shake and catch. On a fresh run, roll the boulder through the same patch. Compare the leaves at the start of the sandy climb with the ones by the arch.

**Assets.** Reworked Fronds and Pollen in [BrineRun](../../Art/Environments/BrineRun.blend) using Blender 5.3.1 in background mode. Compared FBX transforms and the other seven mesh streams against the pre-edit export. Unity found 405 grass groups and 58 flowers with 140 vertices each. Fronds went from 2,835 to 4,308 blades, 71,372 to 69,958 imported vertices and 31,500 to 52,728 triangles. The thinner blades have two sides and more segments. No new material, renderer or gameplay component. [BakeCove.Build](../../Tools/BakeCove.cs) regenerates the first hazel, low static tufts on the rocks and their palette. Its three meshes total 28,096 triangles. Rebaking refreshes texture pixels and applies URP material settings. The material, NetworkForage prefab and NetworkPlayer scene matched their pre-edit files.

**Host capture.** In a scripted solo outing at XZ (−5.22, 3.37), a sampled grass tip moved 0.26 m, a flower tip moved 0.66 m and 18 pollen particles were live. Both tips returned within 1 cm after the player moved on. A second Interact put the nut in hand. A boulder launched along +Z at 5.7 m/s displaced the same grass tip by 1.25 m, then the blade rose behind the stone. The resting stone still partially pressed the flower. The over-shoulder image uses the gameplay camera with HUD hidden. Other views and the silent 10.4 s clip use staged cameras. Decoded four frames at 1280 × 800. Checked all four comparison pairs, selection and slider at 1280 and 500 px in Chrome.

**Tests.** Clean Console at entry and exit. Explicit recompile was up to date. NetworkPlayerSceneTests passed 94/94 at 16:10 in 110.4 s. After normalizing URP settings on rebake, repeated ShorePlants (9/9) and Hazel (8/8) at the original Free Aspect. Play Mode stopped, capture rate reset, background override and automatic ticking disabled. The previously documented near-square carry framing issue remains open.

**Scope.** No multiplayer run or fresh CPU or GPU timings. Earlier performance numbers predate this change. Unity CLI and Pipeline references used here were `playmode-verification-loop.md`, `build-run-test.md`, `scripts.md`, `runtime.md`, `build-and-compilation.md` and `editor-lifecycle-and-observability.md`.

## Arch hazel shore study

**2026-12-24 · Unity 6000.3.19f1, macOS, Metal.** [Slide between three pairs of views](Art/SaltBay/Cove.html) · [Watch the interactions](Art/SaltBay/Cove.mp4) · [Art notes](ArtDirection.md#орешник-у-арки)

**Reproduce.** In NetworkPlayer start a host and choose the ochre founder. Look past the striped boulder toward the hazel at XZ (−3.9, 3.55). Compare the loose nut on the sand with the high nut. Walk through the yellow flowers on the seaward side. Stand just under a metre from the trunk facing it with empty hands, press E to shake and E again to catch. Restart and roll the stone into the stem. Check the bent branch and the empty cup, then check the other rosette by the ridge.

**Art checks.** Compared an unmodified triangulated Blender export against all nine original FBX meshes before editing. The new [BrineRun](../../Art/Environments/BrineRun.blend) export changes only Fronds, Pollen and Shingle. Compared polygon positions and UVs to bound the changes to the first beach. The two flower heads still use 140 imported vertices each including their stems and caps. The Fronds batch increased from 68,040 to 71,372 vertices. The sand flecks sit at 1.8 mm, below the 4 mm print offset. Keep AmberSeed out of the FBX export.

**Hazel authoring.** Run [BakeCove.Build](../../Tools/BakeCove.cs) through Unity Pipeline in Edit Mode for changes to this patch. CoveShore combines the rosette, stone groups and static tidal plants on the fixed base. CoveStem and CoveCrown follow the existing bend pivots. These three meshes total 28,416 triangles including scenery, up from 6,938 for the old plant alone. They share one URP Lit material and a 128 × 14 colour ramp texture. Only six art links changed on NetworkForage. The active scene, colliders, high and loose nut meshes and ridge rosette are unchanged. The earlier wind timings predate these art assets.

**Verification.** Recompiled cleanly, checked the active scene and both prefab branches in Unity and verified the art binding from [BakeSaltBay](../../Tools/BakeSaltBay.cs) on a disposable prefab copy. NetworkPlayerSceneTests passed **94/94 at 16:10**. This includes eight hazel, nine shore plant and fifteen boulder tests. With Free Aspect at roughly 567 × 574 the same suite passed 93/94. CameraClearanceFramesHeldPropAndReturnsAfterThrow expected viewport X ≥ 0.1. Retested in isolation with both the original FBX and prefab, then compared with the updated assets. Both returned 0.08124. The nearly square carry framing remains open. Kept the camera settings and assertions intact. Restored Free Aspect.

**Final capture.** Lifted a crossing leaf after the full run and refreshed the GPU buffers when rebaking an existing mesh. Reopened Play Mode, checked the saved crown from above and repeated the eight Hazel tests, all passed. A scripted solo host captured three matching pairs at 1440 × 900 with the HUD hidden. The over-shoulder view uses the gameplay camera. The two other views and [silent clip](Art/SaltBay/Cove.mp4) use staged camera positions. At XZ (−5.22, 3.37) the moving player displaced the sampled grass tip 0.50 m and the flower tip 0.72 m. Both returned within 1 cm of their initial positions after the player moved on. A second Interact [caught the released nut](Art/SaltBay/CoveCatch.jpg). On restart a rolling stone at an initial 5 m/s detached the ripe fruit. A stone can still roll through the nonblocking stem. Decoded four frames of the 10.4 s H.264 recording and checked the three comparison pairs in Chrome at 1280 and 500 px. No multiplayer session or new performance measurement for this art pass.

## Shore wind on the GPU

**2026-12-24 · NetworkPlayer, Unity 6000.3.19f1, macOS, Metal, Apple M3 Pro.** [Individual runs and combined results](Art/SaltBay/ShoreWind.csv) · [Wind and contact tests](../../Assets/_Project/Tests/PlayMode/ShorePlantsTests.cs) · [Prior investigation](#shell-grip-and-shore-timings)

**Timing.** Two runs per version in the order CPU, GPU, GPU, CPU. Each macOS Development player ran a solo host at 800 × 520 with a 60 fps cap, v-sync off and frame timing enabled. Skip the first three seconds. Spend 16 seconds idle at XZ (1, −0.5), 16 walking between X 2.1 and 5.33 at Z 5.08 and 16 pushing the stone four times from XZ (−1.9, 2.1). Wind was on in both versions. Compare with the [old CPU control](#shell-grip-and-shore-timings) only as a cross-check. The original probes did not collect GPU time.

| Activity | Vegetation CPU before, ms | Vegetation CPU after, ms | Whole frame GPU before, ms | Whole frame GPU after, ms |
| --- | ---: | ---: | ---: | ---: |
| Idle | 2.585 | 0.037 | 1.933 | 1.968 |
| Through flowers | 2.691 | 0.257 | 1.704 | 2.024 |
| Push stone | 2.603 | 0.088 | 1.782 | 2.010 |
| All frames | 2.627 | 0.127 | 1.806 | 2.001 |

Timed ShorePlants.LateUpdate including PlantMesh.Render with Stopwatch.GetTimestamp. Across 5,755 baseline frames and 5,750 updated frames, vegetation CPU p95 fell from 3.821 to 0.462 ms. No managed allocations registered inside these calls. FrameTimingManager reported whole-frame GPU p95 of 2.719 and 2.600 ms respectively. The mean GPU increase was 0.195 ms with substantial variation between runs. The mean frame interval stayed near 16.7 ms at the cap. CPU and GPU overlap. These measurements do not establish an uncapped FPS gain, a Windows result or the cost with four players. The new streams add 28 bytes per vertex to the three temporary meshes, about 2.12 MiB across 79,435 vertices. Contact frames still update positions and normals on the affected batches.

**Verification.** Recompiled C# and checked the three source renderers and the shader reference in NetworkPlayer. The main Editor passed all nine ShorePlants PlayMode cases with a graphics device. The depth test rendered a blade at two phases to check a moving tip, fixed base and contact suppression. A separate ShadowCaster depth check on a 128 × 128 target measured a tip shift of 15 pixels and a base shift of one pixel. The shared Estuary material still draws the loose pollen. Disabling restores the original meshes and materials. The final player was built without the temporary timing probes.

**Regression.** The isolated Editor passed 94/94 NetworkPlayerSceneTests, including the same nine vegetation cases. Both Editors finished with Play Mode and auto tick off and zero current Console errors or warnings. The Development build succeeded with 345 Metal shader warnings from Sentis and ConvGeneric. No warnings named Shore Wind.

**Two players.** Use the [plant fixture](../../Tools/Tests/network_sandbox.py) with a Development player built with Runtime Pipeline enabled. Run `python3 -B Tools/Tests/pickup_contention.py <build.app> --unity-cli <unity-cli> --sandbox plants`. A local relay added 40 ms per direction. No packets were dropped. The fixture samples contact displacement on the CPU. Ambient wind is checked separately by reading the rendered blade in PlayMode and comparing fixed-camera images at matching phases in both players. [Host at phase 0.55](Art/SaltBay/WindA.png) · [Host at phase 1.25](Art/SaltBay/WindB.png) · [Guest at phase 0.55](Art/SaltBay/WindGuest.png)

| Interaction | Maximum tip displacement on host, m | Maximum on guest, m |
| --- | ---: | ---: |
| Walk | 0.964 | 0.955 |
| Sneeze | 1.077 | 1.081 |
| Spring tail | 0.856 | 0.940 |
| Boulder | 1.913 | 1.912 |

The stone pressed the tip down to 0.157 m on both peers. In each trial both players observed pollen, the blade returned to within 0.16 m of its starting point and the airborne particle count returned to zero.

## Shell grip and shore timings

**2026-12-24 · NetworkPlayer, Unity 6000.3.19f1, macOS.** [Before](Art/SaltBay/GripBefore.png) · [After](Art/SaltBay/GripAfter.png) · [Rim from above](Art/SaltBay/GripTop.png) · [Walking](Art/SaltBay/GripWalk.png) · [Host watching the guest](Art/SaltBay/GripHost.png)

**Grip.** Pick up the ripe nut with E, eat with Q and walk. Drop the half with E, pick it back up and throw. Check both palms from the front and look inside the bowl from above. Before the fix the closest pairs of visible hand and shell vertices were 96 and 73 mm apart. The first adjustment put a fingertip through the bowl. With the final [prefab](../../Assets/_Project/Prefabs/SaltNut.prefab) they were 8 and 11 mm apart after eating on the guest, 6 and 12 mm on the observing host. These distances depend on vertex spacing. Check the images as well. This covers the default Plyukh.

**Checks.** Started with a running main Editor and one older warning. Used an isolated copy for the build and tests. The main Editor was stopped by the time the fix was transferred. Recompiled there with zero errors or warnings and checked both grip offsets and the fruit and shell references. The macOS Development build succeeded with 345 Metal shader warnings from Sentis and ConvGeneric. Two local players with 80 ms added round trip saw the guest hold the half. The host counted one active shell collider after the throw. PlayMode filters passed [SaltBay](../../Assets/_Project/Tests/PlayMode/SaltBayFoodTests.cs) 10/10 including walking, releasing and picking up the same shell, and [CharacterMovementTests](../../Assets/_Project/Tests/PlayMode/CharacterMovementTests.cs) 152/152.

**Shore CPU sample.** Two solo Development runs on Apple M3 Pro, Metal, 800 × 520 at 60 fps. Per run, skip three seconds, stand still for 16 s, walk back and forth through the flowers at z = 5.08 for 16 s, then push the stone four times over 16 s. Repeat with breezeDegrees set to zero in the test player only. Each run recorded 2,876 frames. Cells give mean / 95th percentile in ms of main thread elapsed time per frame.

| Activity | Sand with wind | Plants with wind | Plants without wind |
| --- | ---: | ---: | ---: |
| Idle | 0.004 / 0.007 | 2.510 / 3.646 | 0.036 / 0.044 |
| Walk through leaves | 0.006 / 0.018 | 2.601 / 3.735 | 0.228 / 0.425 |
| Push stone | 0.007 / 0.022 | 2.518 / 3.639 | 0.070 / 0.185 |

Timed [SandSurface](../../Assets/_Project/Scripts/NetworkPlayer/SandSurface.cs) step, landing and late update paths, and [ShorePlants](../../Assets/_Project/Scripts/NetworkPlayer/ShorePlants.cs) late update including mesh submission. No landing occurred in these routes. The first print raised sand time to about 1 ms. The plant mesh work averaged 2.52 ms during the walk with wind. No managed allocations were observed inside the sampled calls. The figures exclude GPU time, startup, four-player scaling and the rest of the frame. The probes and wind override were removed before the final build.

## Sand impressions

**2026-12-24 · NetworkPlayer, Unity 6000.3.19f1, macOS.** [Five moments on both screens, 22 seconds](Art/SaltBay/Sand.mp4) · [Diverging tracks](Art/SaltBay/Sand.png) · [Rules](SaltBayNature.md#следы-на-песке) · [PlayMode cases](../../Assets/_Project/Tests/PlayMode/SandSurfaceTests.cs)

In NetworkPlayer, walk along the sand past the nest. Turn the camera behind the player and stop. Check that the alternating prints fade in eight seconds. Jump down the first incline and compare with walking over the stone floor below the gap. Push the striped boulder with free hands, then step sideways. The narrower toe prints should separate from the groove while the boulder keeps moving. Restart the run and look for a clean beach.

**Editor and build.** Initial Console had zero errors and one earlier damaged-profile warning. In the first live host check, the dust blended into bright sand and the track began with a square edge. Adjusted shading, rounded the ends and left paired prints at touchdown. Two memoryless depth-buffer warnings appeared during Editor frame capture. The macOS Development builds succeeded with zero errors and 345 warnings from Sentis and ConvGeneric shaders. No warning named Sand Trace. Explicit C# recompilation reported zero errors and warnings.

**Final checks.** Passed 264/264 PlayMode and 38/38 EditMode cases. The five sand cases cover alternating steps with audio disabled, fade and idle, rock exclusion and hard landing, rolling across an interruption, a restart, clipping to the slope and lip, plus 300 prints in one frame against the 256-mark limit and a disable/enable cycle. Two-player plant regression passed for walking, sneeze, spring tail and rolling contact. Left the Editor stopped on a clean NetworkPlayer with the Ground and shader references verified, no runtime mesh, zero preloaded assets, auto tick off and both Runtime Pipeline build options off. Final Console had zero errors and the expected damaged-profile recovery warning.

**Two local players.** Use a macOS Development build with Runtime Pipeline enabled for that build. The [fixture](../../Tools/Tests/network_sandbox.py) resets the shore and places two players between cases. During each case, the players request movement and jumps through gameplay input. It measures each view's actual mesh and particle system. The relay adds 40 ms per direction. The silent video also includes a controlled drop from about four metres for comparison. Its start height was scripted.

```sh
python3 -B Tools/Tests/pickup_contention.py Builds/Sand/Bay.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --sandbox sand
python3 -B Tools/Tests/pickup_contention.py Builds/Sand/Bay.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --sandbox plants
```

All four sand cases passed twice with no packet loss. Results below are from the repeat. Sampling times include the local animation, interpolation and polling interval. The heights are the topmost vertices of visible marks, which can vary by one stride.

| Trial | Host | Guest |
| --- | --- | --- |
| Walk from X −4.3 to the incline | Both paws, no dust | Both paws, no dust |
| Run and jump from the incline | 10 particles at 1.85 s | 10 particles at 1.95 s |
| Let go of the boulder | Groove first seen at 1.35 s, stone finishes at X 3.30 | Groove at 1.50 s, stone finishes at X 3.29 |
| Guest walks downhill | Highest print at 0.92 m | Highest print at 1.25 m |

The recorded higher fall peaked at 14 particles on both sides. Both paw marks appeared together and the dust dispersed. Each new case started with no live marks. Exact individual footprints are local and cannot be used to validate actions. A human pair has yet to judge whether eight seconds gives enough time to follow a friend.

## Shore plants

**2026-12-23 · NetworkPlayer, Unity 6000.3.19f1, macOS.** [Four scenes with both views, 21 seconds](Art/SaltBay/Plants.mp4) · [Spring launch](Art/SaltBay/Plants.png) · [Rules](SaltBayNature.md#живые-заросли) · [PlayMode cases](../../Assets/_Project/Tests/PlayMode/ShorePlantsTests.cs)

In NetworkPlayer, follow the three cones to the yellow flowers on the sand ramp at XZ (5.43, 5.08). Walk through from the south and return at a sprint. Watch from the west, then try the same patch with a cone dropped on the spring pad, a gust and the original striped stone. F2 grants the two actions for testing. Press C to sneeze or V to deploy the pad. When testing the boulder, release or change direction before walking over the edge.

**Final checks.** Explicit recompile completed with zero errors and warnings. Passed 259/259 PlayMode and 38/38 EditMode tests. The first macOS Development build had 345 shader warnings. The final incremental build reported zero errors and zero warnings. Before and after this work the Console had zero errors and one warning from the intentionally damaged profile test. The Editor stopped on a clean NetworkPlayer scene with the original BrineRun meshes, no loose pollen emitter, no new prefab overrides, zero preloaded assets, auto tick disabled and both Runtime Pipeline build options restored to off.

**Editor.** The active scene uses the existing Fronds, Pollen and Fruiting crown filters. Verified 405 leaf fans, 58 flowers and one large crown in Play Mode. Each flower has its own stem, bud and cap. Fixed a cap on the arch that was closer to a neighbouring stem than to its own. In a live pass before the final pollen adjustment, peak bends at the patch measured 34.7° walking at 80% input, 49.4° sprinting and 82.2° under sustained stone pressure. The `ShorePlants` filter passed 8/8, including gentle entry, no repeated puffs at rest, gust occlusion, tail impact, plates, recovery, restart, disabling and the distant crown.

**Host and guest on the same Mac.** Use a macOS Development player with Runtime Pipeline enabled for the build. The [plant fixture](../../Tools/Tests/network_sandbox.py) positions two players, grants actions and stages one cone. The scripts drive movement, pickup, release, the pad and the original boulder through gameplay commands. Each process samples the actual rendered mesh. The local relay adds 40 ms per direction with no deliberate drops.

```sh
python3 -B Tools/Tests/pickup_contention.py Builds/Plants/Estuary.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --sandbox plants
python3 -B Tools/Tests/pickup_contention.py Builds/Plants/Estuary.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --orchard
```

The first network pass showed motion on both sides but the host missed pollen on entry. Replaced the first-contact speed check with a 14° bend threshold and one burst per continuous contact. The four cases below passed twice, once with window capture and once with the regular fixture. Values are peak distances of the same leaf tip from its initial position in metres.

| Action | Recorded host / guest | Repeat host / guest |
| --- | --- | --- |
| Guest walking through the flowers | 0.96 / 0.95 | 0.96 / 0.93 |
| Guest sneezing from the west | 1.06 / 1.06 | 1.06 / 1.08 |
| Host launching a cone on the pad | 0.94 / 0.84 | 0.90 / 0.98 |
| Host pushing the boulder from its start | 1.91 / 1.91 | 1.91 / 1.91 |

The tip fell from Y = 1.49 m to 0.16 m under the boulder. All tracks peaked at 18 pollen grains and ended at zero. The tip finished within 1 cm of its starting point. Mesh motion and grain timing can differ with interpolation. The recording uses scripted inputs and the rustle clip mixed afterwards. The separate orchard regression also passed. After eating, shell collection and both mutation reactions, shaking the branch added ID 17 exactly once on each peer. Steam, wide-area latency and human discovery remain open.

## Interactive hazel

**2026-12-23 · Unity 6000.3.19f1, NetworkPlayer, macOS.** [Six clips, 26.5 s](Art/SaltBay/Hazel.mp4) · [Boulder contact](Art/SaltBay/Hazel.png) · [Gameplay rules](SaltBayNature.md#как-собирать-орехи) · [PlayMode cases](../../Assets/_Project/Tests/PlayMode/HazelTests.cs)

- **Editor.** Initial Console had zero errors and one earlier profile recovery warning. Explicit recompile finished with zero errors and warnings. Filter `Hazel` passed 8/8. All 251 PlayMode and 38 EditMode cases passed. Console ended with zero errors and one warning from the intentionally damaged profile test. Both branch triggers have matching shoot parents, all six references and zero prefab overrides. No missing scripts. The active scene remained clean. Play stopped, auto tick and both Runtime Pipeline build switches off.
- **Contact.** At the arch, walk across the stem, sprint, roll the striped stone into it and throw a cone from the hands. In the initial Editor run a slow brush peaked at 7.1° and kept the fruit. The faster contacts peaked at 23.3° and dropped it. Check a gust facing away, into a wall and facing the open branch. Check a spring pad under a released nut, one head reaction, returning a lost nut, restart, eating and regrowth. The head test initially grabbed the loose lower nut. The final tests isolate the head impact and verify pickup priority separately.
- **Local network.** The macOS Development build succeeded with zero errors and 345 shader warnings. Two separate processes used a local UDP relay with 40 ms added each way. The guest ate the low nut, the crab carried its shell, both players saw the mutation reactions and the host reclaimed it. After regrowth the guest shook the high branch. Both reported ripe IDs 8 and 16 before the shake and 8, 16 and 17 afterwards, with the branch empty.
- **Recorded play.** Scripted starting positions, mutation grants and timed inputs on separate players. In a near-simultaneous shake the guest caught the only additional nut. In another take the guest caught the thrown cone before the nut. With both nuts present a gust moved the low one into reach first. After the host ate that nut, a gust sent the high one to the guest. Both finished holding shells. For a separate spring check the low nut was moved aside before the shot. The falling high nut rebounded to Y = 1.84 m on the host. A trial placing the catcher at X = −7.49 m started outside the ledge. The missed nut fell into the water and returned to the bush. Repeat toward the clearing for a stable landing.
- **Limits.** The film uses captures of the two game windows and selected project sounds mixed afterwards. It shows the outcomes of scripted inputs. Discovery, timing by people and Steam connections remain untested.

Run the repeatable network check from the repository root with a local Development build that includes Runtime Pipeline.

```sh
python3 -B Tools/Tests/pickup_contention.py Builds/Hazel/Grove.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --orchard
```

To repeat the two-snack exchange, start near the arch with one player at XZ (−3.40, 3.84) facing west and the other at (−6.67, 3.84) facing east. Give the first player Sneeze via F2, take the lower nut with E and eat it with Q. Press C while holding the shell. Have the other player press E as the upper nut approaches and Q after catching it. Keep the second player back from the edge.

## Pickup and push camera

**2026-12-23 · Unity 6000.3.19f1, NetworkPlayer, macOS.** [Before and after, 16.3 s](Art/SaltBay/Reach.mp4) · [Still](Art/SaltBay/Reach.png) · [PlayMode cases](../../Assets/_Project/Tests/PlayMode/ReachAndPushCameraTests.cs) · [Camera settings](Camera.md#толчок-валуна)

- **Reproduce the miss.** Lay a cone across the sand at (3, 0.23, 2), rotated 90° around X. From (1, 1.08, 2) walk east at 60% input, stop on its side and press E. Repeat along its axis with −90° around Z. The host sampled ten approaches per orientation with stop distances from 0.10 to 0.86 m. Three near transverse misses put the scan floor 5, 14 and 18 cm above the hull. The pickup hint and actual grip agreed in both runs. Success went from 15 to 18 of 20. Both farther transverse stops at 0.73 and 0.85 m still missed. The lengthwise cone stops the controller before it climbs on top.
- **Regression cases.** Filter PlayMode by `ReachAndPush`. Six passed. Check the prompt, pickup, descent and throw, an obstruction, a prop behind the player, an early catch and a real incoming pass. On the diagonal roll check the crown at 1.68 m, framing and release. Pan away while pushing next to a wall and catch a downhill roll without entering the push view.
- **Windowed comparison.** Baseline macOS build `build_dba673a16e1b` and final build `build_98aa4157a574`, separate local clients, isolated profiles, 80 ms added guest RTT. The recording uses scripted inputs and resets between trials. For the step, start two players at X 1 and Z 3.55 and 2, lay a transverse cone at X 3 in each lane and walk toward X 2.84. E at 3.35 s previously missed for both. In the new run each held the intended cone and threw it at 4.70 s. The last prop position difference was 5 mm after settling.
- **Sightlines.** Start side by side facing 45° at (−3.115, 1.437) and (−2.563, 0.885) in XZ. Use 14° pitch, push at 0.8 s and release at 2.7 s. Sample from contact until the first cone moves 10 cm. A point counted if it projected inside the frame with a 3.5% margin and its sightline cleared the 0.90 m sphere. At least one cone crown and the other player's upper body cleared the stone in 20/20 host and 21/21 guest samples. All three crowns cleared in 18/20 and 19/21. Yaw stayed at 45°. In a separate take the host turned to 124° while the guest kept 45°. Inspect the video for actual meshes, other obstructions and HUD overlap.
- **Four players.** Repeat at 21° pitch with two more players by the triangle at (−0.44, 6.14) and (2.20, 3.54). Both pushers saw all four upper-body points clear of the stone on 20/20 shared approach samples per view. Stationary cameras held 21°. The fourth player's link used 140 ms RTT, 10 ms jitter and 2% configured loss. The others used 80 ms with no loss. The film compares two runs at the same input timings and holds one frame for 1.6 s. The final shot uses simultaneous views. No human or Steam session.

After building a local macOS Development player with Runtime Pipeline enabled for that build, repeat the clearing and network checks from the repository root.

```sh
python3 -B Tools/Tests/pickup_contention.py Builds/Reach/Field.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --sandbox pair
python3 -B Tools/Tests/pickup_contention.py Builds/Reach/Field.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --boulder
```

Both walked from spawn, picked up one cone each and placed the posts in both outings. The second return stopped 0.057 m from the original stone position. The three angle trials and spring plus gust also ran. The boulder test passed at 0/80/140 ms with 5/5/6 mm final position differences. It covered interception, release, back impact and disconnect during opposition.

**Editor checks.** Initial Console had zero errors and one older profile warning. The macOS build succeeded with zero errors and 345 shader warnings, the same messages as the intermediate build. Reloading the scene after filtering Unity's unrelated serialization changes temporarily blocked the main Editor. One CLI recompile timed out and Pipeline logged two request errors. After reconnecting, verified the active scene path, clean state and serialized values. Runtime Pipeline was restored to off for both build types. [Unity CLI and Pipeline references](#cooperative-boulder-push) also apply here. Used `worktrees.md` for the extra isolated check.

**Batch timing.** The main Editor passed 243/243 PlayMode and 38/38 EditMode. A separate batch Editor with a fresh Library repeatedly failed the crab hop assertion in a full run, yet passed it alone. The spring expired with zero time left and both movement and support still valid. The fixture forced 1/60 s per frame while the crab used NGO server time. Disabled the forced step for that test only, preserving its assertions and teardown. No gameplay timing changed.

**Final verification.** Recompiled both copies after the fixture change, with no compile errors or warnings. The isolated batch Editor passed 243/243 PlayMode in 39.49 s and closed cleanly. The main Editor passed 243/243 PlayMode in 91.96 s and 38/38 EditMode in 1.79 s. Play stopped with automatic ticking off. The scene diff contains only `pushOffset` and `pushTime`. No project setting changes remained.

## Sandbox playtest

**2026-12-23 · Unity 6000.3.19f1 on macOS.** [Split-screen recording](Art/SaltBay/CoopTrial.mp4) · [Player views](Art/SaltBay/CoopTrial.png) · [Findings](PhysicalSandbox.md#плейтест-у-орешника) · [Scenarios](../../Tools/Tests/network_sandbox.py). Used existing NetworkPlayer Development build `build_dba673a16e1b` with isolated profiles on loopback. Unity CLI and Unity Pipeline references are listed in the [original push checks](#cooperative-boulder-push).

Run from the root with a local Development build that includes the Runtime Pipeline. The pair uses two windows. The crew starts with three headless players and adds a fourth. Each process sends its own movement, grab, throw and mutation commands. Test grants supply Spring Tail and Sneeze without random spore draws. An outing starts from spawn. Between separate trials the host resets the props and stages the actors. No position edits during the timed trials. Completion means recordings are available. Gameplay misses are observations.

```sh
python3 -B Tools/Tests/pickup_contention.py Builds/Cones/Seeds.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --sandbox pair
python3 -B Tools/Tests/pickup_contention.py Builds/Cones/Seeds.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --sandbox crew
python3 -B Tools/Tests/pickup_contention.py Builds/Cones/Seeds.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --boulder
```

- **Pair, 6 trials, 80 ms added RTT.** In `outing` the guest ended on top of the right-hand cone at root Y 1.418 and missed the pickup. In `second` both slowed their final approach, dropped the side cones upright and split roles. Host first pushed at 3.62 s, first cone moved at 4.93 s, both gate posts were released by 12.71 s. Guest blew the third cone clear and host crossed the gate at 21.45 s. Times include scripted waits. The return also changed the approach angle and division of labour. No single-factor attribution. Compared yaw/pitch 45°/14°, 45°/34° and 68°/22° while driving 45°. In the filmed comparison the guest used 20°/30°, revealing more of the target on the open side. The last paired run launched a cone off the edge with a tail and gust.
- **Three players, 7 trials, 80 ms.** Ground gust alone gave a peak centre Y of 0.59 m. The tail and gust reached 1.85 m and sent the lead cone over the edge, followed by water recovery. Pressing E at 0.66 s missed. At 1.14 s the catcher received it in flight. At 1.57 s a player could still grab it against their body. The stationary return receiver missed. Moving toward the thrower gave a second grip on the same cone at 3.40 s. Tail and gust left a stationary boulder in place.
- **Four players, 8 trials, 140 ms RTT, ±10 ms jitter and 2% simulated packet loss.** Compared unchanged targets, lateral gust and tail plus gust. The same stone finished in all three trials near X/Z 2.6/6.7 while the targets differed. Compared holding the side cone with and without a moving receiver. In `relay` player 2 caught the front cone at 1.45 s and player 1 caught the return at 3.30 s. Player 3 kept the side cone safe. Four simultaneous pushers covered 6.69 m along X including coast. In opposition, stopping two defenders activated the brace. The stone moved 0.55 m forward and 1.43 m sideways in magnitude. Stepping apart yielded 4.26 m forward and 0.02 m sideways. Each figure describes one recorded trajectory.
- **Slope regression passed.** Paired pushing observed on 63/63 sampled frames on each peer at each added RTT of 0, 80 and 140 ms. Differences after coast were 4, 5 and 6 mm. Both sides reported brace at the ramp, sidestep release and stumble from behind. Opposing pressure cleared on guest exit.
- **Editor reproduction.** In a temporary Play Mode host, lay one cone on flat sand at X/Z 3/2. Walk from X 1 at 60% input, stop at ten distances from each of two directions relative to its axis and try Interact after settling. Across the body at 0.41 m the hint and grip worked. Closer, at 0.33, 0.23 and 0.09 m the controller climbed onto the cone. The bottom of the detection volume was respectively 5, 14 and 18 cm above the collider. Hint and grip both failed. Approaching along the axis toward the broad foot stopped the player around 0.65 m. This checks a local failure mode independently of latency.
- **Evidence and limits.** Per-peer CSV files in `Builds/Sandbox` contain elapsed seconds, boulder XYZ, three sets of XYZ/up Y/holder and player XYZ/contact/tail. A free cone uses −1. Contact values are 0 for none, 1 for pushing and 2 for bracing. Last-frame deltas can include moving props. Checked finite values, row widths, duration and increasing timestamps across all 21 cases after cleaning up the reporting code. Filmed five additional windowed takes from gameplay cameras, 44.5 s at 24 fps with silent captions. Decoded 12 samples. The four-window return pass missed in the recording despite a successful headless relay, so repeatability needs more work. Initial Editor Console had no errors and a previous profile recovery warning. Stopped the temporary host with automatic ticking off, no new Console errors and a clean scene. No runtime edits, rebuild, full suite, Steam or human group test in this pass.

## Movable cones

**2026-12-23 · Unity 6000.3.19f1 on macOS.** [Recording](Art/SaltBay/Cones.mp4) · [Still](Art/SaltBay/Cones.jpg) · [Trial](PhysicalSandbox.md#три-шишки) · [ADR-053](../../Decisions.md#adr-053--movable-cones) · [Fixture](../../Assets/_Project/Tests/PlayMode/SaltConeTests.cs)

1. In NetworkPlayer start a fresh host and walk diagonally from the far side of the striped boulder at X/Z −1.9/2.1 toward the leading cone at 0.8/4.8. With a plain convex prop the stone stopped near 0.6/4.6 and left both rear cones upright. With a short deflection on incoming contact, the same 134 physics steps of pushing moved all three cones. The stone coasted past the front marker. A cone can tumble back upright.
2. Run PlayMode filter `Cone`. All four cases passed after moving the pickup fixture from 0.72 to 0.63 m from the centre. The former fell just outside the authored detection volume. Pickup reach is unchanged. Verified pickup prompts, carry, drop onto the flat foot, another pickup, throw, a gust, water recovery blocked by a player and restart with a held cone. The same three network IDs survive a reset.
3. Build a local macOS Development player with the Runtime Pipeline enabled using the [push test procedure](#cooperative-boulder-push). Run `python3 -B Tools/Tests/pickup_contention.py Builds/Cones/Seeds.app --unity-cli Builds/NetworkPlayer/TrioQA/cli/unity --cones`. In [two headless processes](../../Tools/Tests/network_cones.py) with isolated profiles, 140 ms added round trip, ±10 ms jitter and 2% simulated loss, both sides agreed on all three IDs, two fallen and one upright. Largest position difference after settling was 4.7 mm in the extended run. Guest picked up the fallen side cone, both peers saw 1.38 m carry height within 5 mm after interpolation and a return to upright near 0.4 m. Guest picked it up again, disconnected and host could take it. Lost 28 packets. These are localhost results. Steam and human play remain open.
4. Captured 357 frames in Unity. Staged the two actors and camera between takes. The movement, collision, lift, release and sneeze run in Play Mode. Mixed project sounds separately using impact timestamps. Decoded seven samples of the 11.6 s, 1280 × 720 video with one audio track.
5. [Gate trial](Art/SaltBay/ConeGate.jpg). Staged the player's approach to each cone, then used Interact, actual walking and Interact again. Posts ended at X/Z 0.80/0.54 and 0.76/3.60, both upright. After 130 physics ticks pushing along +X the boulder coasted to 4.11/2.10. Neither post moved. Repeated the roll with a staged camera for the still.

**Verification.** Initial Console had zero errors and one earlier profile recovery warning. Explicit recompile succeeded with no errors or warnings. Full PlayMode passed 237/237 in 92.45 s. macOS Development build `build_dba673a16e1b` succeeded with zero errors and 345 existing Sentis shader warnings. The editor validated hash 2520875420, one network registration, the convex hull, crown, SeedRattle clip, 1.35 kg mass and three markers. Updated the [authoring script](../../Tools/BakeSaltBay.cs) to persist that validated hash on disk and reran `BakeSaltBay.BuildCones` after the build. After saving, the four cone tests passed again in 2.09 s, EditMode passed 38/38 in 1.88 s and the prefab references and hash matched. The scene stayed clean. Play stopped with automatic ticking and both Runtime Pipeline switches off. The only Console warning was the expected damaged-profile recovery fixture. The [Unity CLI and Pipeline references](#cooperative-boulder-push) are the same as for the original push.

## Downhill boulder

**2026-12-23 · Unity 6000.3.19f1 on macOS.** [Recording](Art/SaltBay/Downhill.mp4) · [Still](Art/SaltBay/Downhill.jpg) · [Trial](PhysicalSandbox.md#перехват-на-склоне) · [ADR-052](../../Decisions.md#adr-052--downhill-interception) · [Fixture](../../Assets/_Project/Tests/PlayMode/BoulderImpactTests.cs)

1. In NetworkPlayer roll the boulder uphill on the first ramp from X 6 to 12, near Z 2.1. Send it back down to a stationary player facing uphill with both hands empty. Watch the knees, rear foot and palms. Step sideways toward the open sand to let it through. Turn away for the next arrival, then try holding the nut. Expect one reaction during continuous pressure and no forced release. Repeat a catch, then walk uphill with a second player joining beside the first.
2. Before tuning, an initial 4.7 m/s flat launch 1.97 m away produced zero displacement or impact events on the stationary player from either side. A free roll from X 11.45 on the main ramp peaked at 1.71 m/s. Easing resistance on descent raised that peak to 4.03 m/s. Uphill and flat drag retain the authored defaults. The gesture needs grounded feet, empty hands, a clear path, no movement input and horizontal speed under 0.55 m/s. An unprepared hit starts a reaction at 0.72 m/s along the horizontal contact normal. The hard stumble threshold is 2.45 m/s. Adjust it and downhill damping in [SaltBoulder](../../Assets/_Project/Prefabs/SaltBoulder.prefab).
3. Initial footage showed an elevated rear foot and a late uphill helper deflecting the stone toward the drop. Projected the offset stance onto the ground, allowed extra head clearance and limited palm steering relative to the contact normal. With the new parallel push the two players reached the top, ending at X 13.29, Z 2.10. The focused `Boulder` filter passed 15/15 cases. Seven new cases exercise downhill speed and sand runout, two planted hands and release, one sustained back hit, uphill reversal and jump, a late uphill helper, an occupied grip and reset.
4. Used the [two and four process commands](#cooperative-boulder-push) on the same macOS Development build for all peers. The [harness](../../Tools/Tests/network_boulder.py) now checks the remote brace, release and back hit after the coasting trials. With 140 ms added round trip, ±10 ms jitter and 2% simulated packet loss, both sides reported Brace and held at X 8.789 and 8.794. Both cleared the guard after a sidestep and reported Stumble on the next back hit. Flat roll differences were 4, 5 and 6 mm after coast for added 0, 80 and 140 ms. The host kept pushing after the guest disconnected. Four local processes at 80 ms all kept the same push target throughout the sampled interval and settled within 5 mm. These are headless localhost checks. Mixed builds, Steam, real players and continuous four-player pressure on a guard remain untested.
5. Captured 445 Unity frames in three staged views. The actors and boulder were placed between takes, including one stout partner. The first two shots begin with the partner pushing from the crest, the third with a gravity release. Motion during takes uses the real movement and physics loop. Mixed the project's impact, vocal and step clips over the recording using the recorded impact times. Decoded eight frames of the 14.39 s, 1280 × 720 result with one audio track.

**Final verification.** The initial Console was free of errors with one warning from the prior profile recovery test. Explicit recompile succeeded with zero errors and warnings. Full PlayMode passed 233/233 in 82.12 s and EditMode passed 38/38 in 2.08 s. The only final warning came from the deliberate profile corruption case. The final incremental macOS Development build `build_dc9646ad88f3` succeeded with zero errors and warnings. Verified serialized settings, a single registry entry, the existing hash 3604833874 and clean scene. Restored automatic ticking and both Runtime Pipeline switches to off. Unity CLI and Unity Pipeline references are listed in [the push test notes](#cooperative-boulder-push).

## Cooperative boulder push

**2026-12-23 · Unity 6000.3.19f1 on macOS.** [Recording](Art/SaltBay/Boulder.mp4) · [Still](Art/SaltBay/Boulder.jpg) · [Trial](PhysicalSandbox.md#валун-в-networkplayer) · [ADR-051](../../Decisions.md#adr-051--cooperative-boulder-push) · [PlayMode](../../Assets/_Project/Tests/PlayMode/BoulderTests.cs) · [Network harness](../../Tools/Tests/network_boulder.py)

1. Start a fresh NetworkPlayer host. Find the striped stone at X/Z −1.9/2.1 just before the first nut bush. Approach with W and empty hands, release and watch the coast. Compare joining from the same side, perpendicular and opposite. Back away, jump, pick something up or leave. Check the hands and feet while the partner continues. The stone uses a radius of 0.90 m, mass of 42 kg, force of 185 N per full straight input and drive taper ending at 3.65 m/s. These values belong to the [boulder prefab](../../Assets/_Project/Prefabs/SaltBoulder.prefab). Gravity and collisions can change the speed independently.
2. Run PlayMode filter `Boulder`. The first three cases caught loss of contact between physics ticks and a reset into an occupied spot. Preserve approach velocity across render frames and wait for a vacant return point. Moved the start from Z 5.8 after the ground cover obscured the feet. All eight final cases passed, including W/S, two palms, jump, release, simultaneous steering, wall occlusion, held item, occupied recovery, restart, four pushers and simulated 30/120 Hz frames. The 55-tick distance comparison allows 0.14 m difference. Full PlayMode passed 226/226 in 74.28 s and EditMode passed 38/38 in 1.89 s. Explicit recompile and initial Console had zero errors and warnings. The final Console had zero errors and one warning from the intentionally damaged test profile.
3. Use a macOS NetworkPlayer Development build with Runtime Pipeline enabled for development only. Run `python3 -Bu Tools/Tests/pickup_contention.py "$APP" --unity-cli "$CLI" --boulder`, then repeat with `--boulder-four`. Each process uses a private temporary profile. The harness stages positions, then sends movement through each owner. It samples whether all replicated push targets point to the single boulder from 0.55 s to 1.6 s, stops input, waits four seconds and compares positions. The headless checks measure contacts and transforms. They do not measure perceived latency or the rendered poses.

| Processes | Added round trip | Joint samples on each peer | Largest position difference from host after coast |
|---|---|---|---|
| 2 | 0 ms | 61/61, 61/61 | 4 mm |
| 2 | 80 ms | 62/62, 61/61 | 5 mm |
| 2 | 140 ms, ±10 ms jitter and 2% packet loss | 61/61, 61/61 | 6 mm |
| 4 | 80 ms per guest | 60/60, 61/61, 61/61, 62/62 | 7 mm |

With opposite inputs at 80 ms the stone held at X −1.90. After client shutdown the remaining host advanced it to −1.27. The final Development build `build_8a029989547a` succeeded with zero errors and 345 existing shader warnings (320 ConvGeneric, 25 other Sentis). Recompiled after restoring both Runtime Pipeline switches to off. Checked the single registered prefab, hash 3604833874, field references and clean scene. Stopped the Editor playtest and restored automatic ticking to off.

The 13.02 s silent video uses 402 rendered frames and three staged cameras in a live Editor host. Repositioned the actors and stone between takes, bound the partner to the stout form and drove ordinary walking within each take. Recorded peak horizontal speeds around 2.09 m/s solo and 2.72 m/s together for these different takes. The controlled test compares speed after the same 21 physics ticks. Decoded six 1280 × 720 frames from the finished file. Real friends, Steam transport, angled slopes, a cornered stone and every mutated body combination remain untested.

Tool references used were Unity CLI and Unity Pipeline (`SKILL.md`), `diagnostics-maintenance.md`, `integration-advanced.md`, `commands/scripts.md`, `commands/editor-lifecycle-and-observability.md`, `commands/runtime.md`, `build-run-test.md` and `playmode-verification-loop.md`.

## Free-roaming collector

**2026-12-23 · Unity 6000.3.19f1 on macOS.** [Recording](Art/SaltBay/Beach.mp4) · [Behaviour](SaltBayNature.md#краб-собиратель) · [ADR-050](../../Decisions.md#adr-050--a-free-roaming-collector) · [Fixture](../../Assets/_Project/Tests/PlayMode/SaltBayFoodTests.cs)

- Start NetworkPlayer with a fresh host. Wait at a distance for the crab to leave the entrance. Walk up on the same shelf, show a shell, lower it, then get close. Repeat behind the den. In F2 grant the active traits nearby. Use V under the crab, wait two seconds, then aim C from a clear angle. Try again with the den blocking the gust. On the next trip aim after the lift to check cargo protection.
- A former sand check expected the crab at home even while a player was offering a shell. Updated the assertion to check that no collection was initiated. The nine focused PlayMode checks passed. The final full runs passed 218/218 PlayMode in 70.30 s and 38/38 EditMode in 1.67 s. One expected warning from the damaged-profile fixture. Explicit recompilation succeeded with zero errors and warnings.
- The live host sampled 691 reachable cells. For each cell, queried CrabShore.Next to the entrance and to a point on the red rock, testing each stretch against the den collider and sampling ground height every 14 cm or less. All 1,382 paths arrived in at most three stretches with zero misses, den crossings or departures from the lower beach. These are geometry queries on one map. They do not measure encounters with moving people.
- macOS Development build `build_5869b585ddeb` succeeded with zero errors and 345 existing shader warnings (320 ConvGeneric, 25 Sentis). Recompiled after restoring Runtime Pipeline to off. Used [the orchard harness](../../Tools/Tests/network_orchard.py) with the command below and 80 ms added round trip. In the first attempt a gust aimed at the crab also blew the loose shell off the pile. The test originally tried to recover it at the empty pile. It now locates the same ID and waits for the pickup prompt. Two completed repetitions recovered shell 3 at X/Z 16.58/5.05. In the last run both processes reported the same ordered transitions from roaming to collection, watching, hopping and sliding. No live Steam or four-person test.
- Captured 362 Unity camera frames in three staged views. The actor and crab were repositioned between takes. Movement within shots uses actual play logic. Mixed the project's claw clicks at the recorded reactions. Decoded six frames of the 12.24 s, 1280 × 720 video with one audio track. The guide still passes 24 action checks at four widths and all five map tabs work. Left Play Mode stopped with NetworkPlayer clean and no current Console errors or warnings.

## Salt Bay food and collector

**2026-12-23 · Unity 6000.3.19f1, macOS.** [Trial](SaltBayNature.md#как-выманить-краба-в-networkplayer) · [Unity recording](Art/SaltBay/Collector.mp4) · [Four PlayMode cases](../../Assets/_Project/Tests/PlayMode/SaltBayFoodTests.cs) · [Two-process check](../../Tools/Tests/network_orchard.py)

1. Start a fresh run in NetworkPlayer. Take the orange nut by the arch with E. Lower satiety to 25 via F2 to see the gain, or eat at full satiety. Press Q twice. Expect 60 if starting at 25, one shell, one unchanged network ID and the original juice still available. Wait for a replacement at the bush. F1 lists controls.
2. With the base throw, stand still around X/Z 20.95/−1.60 facing west and throw with LMB or Enter. On the lower shelf, compare the red stone with the sand beside it. Try a whole nut. Only a shell striking the marked stone calls the crab. Pick it up before the pinch and observe the empty search. On a second trip recover the shell at the entrance.
3. Use a macOS NetworkPlayer Development build made with Runtime Pipeline enabled for development only. Run `python3 -Bu Tools/Tests/pickup_contention.py "$APP" --unity-cli "$CLI" --orchard` from the checkout. The harness launches isolated headless copies, uses loopback with an additional 80 ms round trip and sets the actors' starting positions. It checks the guest prompts, pickup, consumption, flight outcome, carry, return and host pickup. All interactions use the players' own requests. Separate Steam accounts and a human playtest remain open.

**Results.** Started with a clean scene and zero Console errors or warnings. The first focused run exposed an early velocity assertion and a signed contact-speed check that missed a real landing. Read velocity after a physics tick and use the magnitude along the contact normal. The first three cases then passed, including a real unmodified throw from the bank. Retested with free rotation, a lift and a lowering motion. Added a fourth case for a non-holder, disabled hands, an intact fruit and the second bush. The full assembly runs passed 213/213 PlayMode (64.41 s) and 38/38 EditMode (1.69 s). The damaged-profile fixture triggered its expected warning. Recompile reported zero warnings or errors. The last focused run passed 4/4 in 14.11 s. The Editor ended in Edit Mode on clean NetworkPlayer with zero current Console warnings or errors.

**Network and motion.** The first macOS build lacked Runtime Pipeline. The diagnostic rebuild `build_3ce3702e40a2` succeeded with zero errors and the existing 345 ConvGeneric/Sentis shader warnings. Restored Runtime Pipeline to off and recompiled. The initial fixed pickup point was too far from the settled nut. The test now uses the actual resting position and waits for the guest prompt. Two completed runs agreed on the same item (ID 3) on both peers. Its collider was off in hands and claws, on at the pile. In a separate live host test, a scripted V then C on the same shell changed velocity from (0, 3.26, 0) to (0, 3.26, 6.40) m/s. The shell went from Z −0.72 to 5.31 m. The crab searched the empty spot and went home.

**Juice and lineage regression.** Ran the same harness with `--lineage` and isolated saves. It passed the owner-only juice check, rebirth, abrupt host loss, joining a new host, protection against a second lifetime extension, death, archive and a 51-generation transfer. This test opts into persistence for its own profiles. Normal runs still use temporary profiles.

**Reproduction tools.** Used Unity CLI 1.4.0 with Unity Pipeline, `status`, `recompile`, `test run`, `test status`, `build run`, `build status`, `script eval` and `script run` with `--project-path "$PWD"` for Editor commands. Checked the NetworkPlayer scene was clean, the nut registered once and both shoots linked. [BakeSaltBay.cs](../../Tools/BakeSaltBay.cs) authors the meshes and prefabs. Rebuilding replaces the Salt Bay subtree. [orchard.py](../../Tools/Audio/orchard.py) generates the cues. The capture uses scripted camera cuts and a move between the bush and bank. Added the three project audio cues during export. Verified one audio track and six decoded frames of the 12.35 s 1280 × 720 MP4. Rechecked five map views, four markers and 24 guide actions at four viewport widths. CLI references used include `build-run-test.md`, `playmode-verification-loop.md`, `diagnostics-maintenance.md`, `integration-advanced.md`, `scripts.md`, `editor-lifecycle-and-observability.md` and `runtime.md`.

## Salt Bay field guide

**2026-12-23 · Design files only.** Open the [guide](Art/SaltBay/FieldGuide.html) locally in Chrome. Switch between the shore, the reeds and the map. Select a numbered marker, try an action and follow the link to the next species. Checked 8 species, 24 distinct action responses, 8 follow-up links, both images, marker visibility and all 3 views at widths of 1480, 1024, 390 and 320 px. No horizontal overflow. Rechecked the [route map](Art/SaltBay/index.html) with its 5 modes, 4 story markers and far throw comparison. This checks navigation and layout. For the subsequent implementation see [the collector trial](#salt-bay-food-and-collector). No Unity tests ran for the original guide.

## Salt Bay layout

**2026-12-23 · Design check only, Unity 6000.3.19f1 on macOS.** [Interactive plan](Art/SaltBay/index.html) · [Layout notes](SaltBay.md). Unity CLI 1.4.0 confirmed the checkout with `unity status --project-path "$PWD" --json`. Used project-targeted `console status`, `editor status` and read-only `script eval` queries. NetworkPlayer stayed clean and stopped. The Console had zero errors and warnings before and after. No PlayMode run or gameplay changes.

- **Terrain.** Ground spans 48 × 21 m, from X −7 to 41 and Z −6.5 to 14.5. For each projected segment cast down against the terrain every 0.1 m or less, including both endpoints. Check eight extra offsets on a 0.30 m radius around each point, outside the 0.25 m player radius. This tests ground support only.
- **Walk.** X/Z (−2, −3.8) → (3.5, 1) → (3.5, 12) → (37.4, 12) → (37.4, 0.55) measured 63.65 m. Across 641 samples the greatest height change between neighbours was 0.026 m. All perimeter rays hit ground.
- **Shortcut.** Same start through (3.5, 1) → (6, 0) → (37.4, 0) measured 41.39 m over 417 samples. Ground drops 1.5 m at X 16, rises at 18.6 and steps up 1.55 m at 34. Both the shelf at X 17.3 and the eastern branch at X 31.5 join the northern path at Z 12 without breaks. The proposed 36 m stream follows mostly level ground and would need authored flow.
- **Throw estimate.** At Z −1.6, throw west from rest towards X 15.65 on the upper surface. Use the NetworkPlayer hold offset of 0.5 m forward and 1.3 m high, normalized aim with 0.2 upward bias, gravity 9.81 m/s², 5 m/s or 7.5 m/s with Power Arms. Sweep a provisional 0.18 m sphere along the parabola at 1 ms intervals. From X 19, first contacts were X 15.62 and 13.71 respectively. From X 20.95 they were X 16.34 on the shelf and 15.66 on the upper surface. The shell, cup, bounce and actual animated release still need a playable test.
- **Map.** Checked the five views, four numbered situations and both throw positions in Chrome. Inspected desktop (1600 × 1080) and narrow (390 × 844) layouts. Exported the overview at 2400 × 1620.

Tool references used for the survey were Unity CLI and Unity Pipeline (`SKILL.md`), `diagnostics-maintenance.md`, `integration-advanced.md`, `commands/scripts.md`, `commands/editor-lifecycle-and-observability.md` and `commands/runtime.md`.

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

1. In Blender check the shallow basalt and cobbles at the nest. Export [BrineRun](../../Art/Environments/BrineRun.blend) with triangulation and without AmberSeed and Offshore. Compared the nine exported vertex arrays to the Blender scene. Ground vertices and triangle indices match the previous export exactly. Unity should retain nine BrineRun renderers with the [current material bindings](#nest-and-terraces), a single Ground MeshCollider and the five camera scenery references. Keep the existing FBX meta.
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
| T09 | R08–R10 | [Group ending](SPEC.md#общий-финал-у-гнезда). With two players, one delivered egg cannot trigger a hatch. Add a reciprocal egg, cancel readiness, then confirm both. Verify the selected descendants in the next run. Repeat with three of four ready and a duplicate confirmation. | NOT RUN · [earlier individual hatch only](#world-eggs-and-rebirth--2026-12-21) |
| T10 | R09, R13 | Compare inherited lifespans, extend one, change host and reach the [final limit](SPEC.md#старость-и-долголетие). Verify a new founder with and without eggs, one charge even at simultaneous zero HP, lineage history, simultaneous deaths and no return after defeat. | [Partial · zero HP](#world-eggs-and-rebirth--2026-12-21) |
| T11 | R08 | Competing partners, refusal, cancellation, timeout, leaving and stale replies produce no offspring. Any two distinct players can consent. | [PASS · three processes](#nest-and-inheritance--2026-12-21) |
| T12 | R08–R10 | Disconnect the invited partner before consent, then after conception and before the final group decision. No reassignment or automatic hatch. Check that removing an unready peer cannot trigger the transition. Death outcomes for carryable eggs remain open. | NOT RUN · [earlier partner exit checks](#world-eggs-and-rebirth--2026-12-21) |
| T13 | R09, R13 | Exhaust population as deaths or births are pending. One loss outcome reaches all players, with no later birth or respawn. | NOT RUN |
| T14 | R01, R04, R06–R08 | Inspect actual peer data, logs, lobby metadata and UI. Hidden alleles stay private while expressed adult appearance agrees. Offspring traits remain hidden. | [Partial · public expression and owner copies](#opposing-proportions--2026-12-22) and [nest privacy](#nest-and-inheritance--2026-12-21) |
| T15 | R01, R02 | Real Steam accounts in the target build. Private lobby, invitation/join, roster, readiness, host starts one map, four independently controlled characters, shared state. Try a late join and disconnect a client. Exercise host loss and verify that each player's saved progress carries over when another participant hosts a fresh world. [Procedure](#host-exit-and-local-player-progress) | [Partial · LAN profiles and host loss](#character-profiles--2026-12-21) |
| T16 | R01, R12 | Introduce and record measured RTT and packet loss. Example diagnostic conditions are 100–150 ms RTT and 1–2% loss. Move, interact concurrently, drop and deposit. Verify convergence with one item and one credit. | [PASS locally](#guest-movement-and-loss--2026-12-21) · Steam pending |
| T17 | R01–R14 | Play for 30–60 minutes on four separate Steam accounts. Traverse both biomes, use the nest, mutate, reproduce and end the run together. Start the next run with the selected descendants. Trace a harmful allele to its visible effect. Record players' interpretation and choices separately. | NOT RUN |
| T18 | R03–R05, R07, R14 | Designer adds a gene and an evolugen using supported effects and edits biome spawn rules. Artist attaches a cosmetic using the shared rig contract. Verify the resulting behavior in play without editing gameplay code. | NOT RUN |

### Host exit and local player progress

For T15, record two distinct characters and a change to the shared nest. Include a playable descendant with a known parent and a visible inherited trait. Complete a group ending before transferring a descendant to another expedition. Exercise normal host exit and abrupt host loss separately. The remaining players return to the menu with a reason. Restart the game and let a former guest host a fresh run without one of the parents. Check identity, appearance, trait behavior and lineage against the last confirmed saves. Check T14 privacy. Verify initial stores and population viability, fresh spore availability and empty hands. Repeat with the same host and roster to confirm the reset is independent of host changes. [ADR-030](../../Decisions.md#adr-030--characters-and-lineage-across-sessions)

**T15 · [Free travel before rebirth](../../Decisions.md#adr-088--free-travel-and-aging-across-islands) · NOT RUN.** With persistent test profiles, start as a guest with known ancestry. Acquire a harmful mutation, use the lifetime extension and deliver an egg. Leave before joint rebirth. Cancel an invitation and interrupt a load, then start with a different host and different friends while the former host is offline. Repeat after abrupt host loss. Verify the same creature ID, generation, lineage, permanent traits, accumulated active age and extension usage. No new founder or archive entry. Check that the egg, nest and readiness did not carry over. A late message from the old host cannot change the active character or confirm a hatch. Confirm age continues during play and the extension cannot be claimed again. Compare with the [two-host scenario](CharacterPersistence.md#путешествие-с-другими-друзьями).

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
