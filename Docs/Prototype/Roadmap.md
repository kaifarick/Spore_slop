# Prototype roadmap

The target is PC/Steam co-op for [up to four players](../../Decisions.md#adr-029--up-to-four-players). P0.1–P0.3 are complete and local preparation for P0.4 has started. The Steam run is pending. P1.2 is playable in NetworkPlayer, the main gameplay scene. R IDs refer to the [SPEC](SPEC.md), T IDs to the [test matrix](Testing.md). The [handoff](Progress.md) records the current implementation.

## First playable outing · iteration order

**R08–R10, R12 · [Build one shared nest and deliver an egg](../../Decisions.md#adr-083--one-shared-nest-and-carryable-eggs).** NetworkPlayer supports consent near a partner anywhere, a physical egg, [free placement](../../Decisions.md#adr-089--free-placement-of-the-shared-nest) and hand delivery to [personal clutches](../../Decisions.md#adr-090--personal-clutches-in-one-shared-nest) in the shared nest. The [group finale](../../Decisions.md#adr-091--gather-at-the-nest-before-changing-generation) includes [hatching and the inherited traits](Testing.md#hatching-and-inherited-traits). [P] Repeat the return trip on foot with different player-chosen locations. Compare the [current two-part build](NestBuilding.md) with selecting a site alone. See [placement checks](Testing.md#free-nest-placement). Only the owner can select a delivered egg. [Test with friends](Testing.md#group-rebirth) whether people understand why the countdown stopped. [Acceptance scenario](SPEC.md#одно-гнездо-на-стаю). Resolve outcomes after death separately.

**R07–R10, R14 · [Expeditions and succession](SPEC.md#экспедиция-за-редкой-мутацией).** Full-game direction. [P] Test a rare find on the authored island. Check that the group can stay and experiment and that players who have eggs help those still preparing for the group transition. With persistent profiles enabled, compare [active time left](Aging.md#одна-жизнь-на-несколько-встреч) on a third visit with the time needed to build and deliver an egg.

**R07–R10, R14 · [Outing length without world storage](ExpeditionLength.md) [P].** After the shared nest works, time the pair's direct ending, then add a single discovery. Test a trio and four friends who all want the same partner. Record time from the first request to leave to the joint ending.

**R01, R08–R10 · [Travel between islands](../../Decisions.md#adr-088--free-travel-and-aging-across-islands).** Test the same survivor on a fresh island with a different host and friends before joint rebirth. Confirm accumulated age, used extension, permanent mutations and ancestry, with zero eggs and no new founder. After joint rebirth verify a fresh start as the selected descendant. [T15 procedure](Testing.md#host-exit-and-local-player-progress).

**R14 · [Location presets](../../Decisions.md#adr-085--location-presets).** Begin generation with one recognisable setting. [P] Compare two routes to a discovery in Salt Bay before adding a second setting or choosing presets at random. Keep the [authored island](../../Decisions.md#adr-078--world-scale-and-the-test-island) for the current slice. [Local layouts](IslandConcepts.html)

**R12–R14 · [Session goals](SessionGoals.md) [P].** Compare three ways to start at the shared leaf. Watch what friends invent after their first success. Try a portable plant only if players want to carry the trick elsewhere. [Scenario cards for discussion](SessionStories.html). Keep the existing run reset rules during this comparison.

**R02, R12, R14 · [Island crossings](IslandRoutes.html).** Carry a cone home from the far crown, send a stone into the reeds or feed the leaf from the upper bank. [Checks](Testing.md#island-crossings) · [Clip](Art/SaltBay/IslandRoutes.mp4). [P] Test whether players coming from opposite directions can see where a prop will arrive before it gets there.

**R02, R12, R14 · [Clearing to brook](SaltBayNature.md#от-поляны-до-ручья).** Use one push past the hazel or throw from beside the plate. Race the same prop to the water. [Checks](Testing.md#clearing-to-brook) · [Clip](Art/SaltBay/ClayRun.mp4)

**R02, R12, R14 · [Changing the island](WorldChanges.md).** The right fork has a playable pocket in NetworkPlayer. [Checks](Testing.md#reed-pocket) · [Four possible states](ReedPocket.html). [P] Watch two friends use it without instructions. Do they arrange the second release differently? Compare with the plain brook and a passive catch before adding more breakable obstacles.

**R02, R12, R14 · [Shoulder ride](PartnerCarry.md).** Carry a willing partner, share a run, slide or leaf and split in midair. [Checks](Testing.md#shoulder-ride) · [Island landings](Testing.md#island-jump-routes). [P] Swap roles at the den and the wide crossing. Does the lower player anticipate where they will land? Watch whether passengers find their own exit and try different timing. Defer a separate assisted throw.

**R02, R12, R14 · [Island brook](SaltBayNature.md#ручей-у-поляны).** [See the island](Art/SaltBay/Island.jpg) · [One cone, both arms](Art/SaltBay/BrookReturn.mp4) · [Follow camera](Testing.md#brook-view). The sand hollow, return push and view of the fork are playable. [P] Check sightlines to the upper hazel and clay on foot. When friends play, see if an unprompted pair predicts the outlet from the foam and tries another diversion. Defer the log playtest.

**[P] R02, R12, R14 · [Shared log](SharedLog.md).** Carry driftwood past the first spore. Try a turn with a blocked centre and exchange carriers. [Checks](Testing.md#shared-log). Watch for an unprompted second use before adding other heavy props.

**[P] R02, R12, R14 · [Improvised structures](FieldBuilding.md).** [Try the angle](Driftwood.html). Compare a staged log at the spring with carrying the same log from the nest, using the existing grips. Can partners turn a crossing into a gate, then use the same object on a dry slope? Compare with the reed pocket before considering a loose step or any attachment. Research only.

**R02, R12, R14 · [Shared crown leaf](SaltBayNature.md#общий-упругий-лист).** Jump beside a nut and a friend. One landing can start a series. Steer clear to leave the group, or let a falling boulder keep the blade bouncing. [Checks](Testing.md#repeated-leaf-bounces) · [Pickup under latency](Testing.md#leaf-grip-under-latency) · [P] Watch whether players can predict the recoil, leave before it and aim for different landings.

**R02, R12, R14 · [Den cover](SaltBayNature.md#засада-у-норы).** Cross the passage with a held prop, wait behind the separate fin or circle back along the water. [P] In a chase, see whether a friend finds the second entrance and tries the other side on the next pass. Check what happens if two people choose the narrow edge at once. [Footage](Art/SaltBay/Ambush.mp4) · [Checks](Testing.md#den-cover)

**R02, R12, R14 · [North thicket](SaltBayNature.md#камышовые-фонарики).** One reactive strip and a quiet bypass are playable in NetworkPlayer. [P] Try a chase with the watcher at the den exit. Check whether a thrown cone can misdirect the watcher, whether the spore remains distinct and whether players switch between the two paths. [Footage](Art/SaltBay/ReedLanterns.mp4) · [Checks](Testing.md#reed-lanterns)

**R02, R12, R14 · [Salt Bay layout 02](SandboxWorld.md).** The [west slope](Testing.md#west-shelf-return) connects the takeoff to the lower shelf in NetworkPlayer. [P] Check whether returning players spot the fork and voluntarily swap roles. Watch for queues at the foot and continued use of the gap and northern path. [Current map](Art/SaltBay/index.html#current)

**R02, R12, R14 · [Base sandbox first](../../Decisions.md#adr-064--base-sandbox-first).** Ordinary NetworkPlayer outings have no active mutations. Keep the nine passive traits. Defer any new ability interactions. [P] Check the shore as one play space. Can two players change what they do with a boulder, loose cones, clay and Bodun after a successful attempt? Look for time spent retrieving and resetting items. Improve the layout where it interrupts a second attempt. [Observation plan](SandboxActions.md#как-проверить-с-друзьями) · [Verification](Testing.md#base-sandbox)

**R02, R12, R14 · [Wet clay](SaltBayNature.md#скользкая-глина).** One strip by the arch hazel changes grip for players, loose props, Bodun and the boulder. [Replay the checks](Testing.md#wet-clay). Next observe whether a pair starts a slide from dry ground and invents a target for it. Keep the route around the strip open.

**R02, R12, R14 · [Bodun](SaltBayNature.md#бодун-на-поляне).** Crowding the grazer or hitting it with a loose prop leads to one interceptable rush. Touching the animal during the rush costs health once, including a graze. [Automated checks](Testing.md#habitats-and-charge-damage). Next observe a pair without coaching. Can the second player read the line, dodge after the startle or deliberately take a [glancing hit or toss](SaltBayNature.md#столкновение-с-плюхом) with different traits?

**[P] R02, R12, R14 · [Sand impressions](SaltBayNature.md#следы-на-песке).** Walk down the first incline and push the striped boulder through a second player's footprints. Check whether a partner looking away can reconstruct who went where. Compare the short trail with the recovering plants before adding more ground effects.

**[P] R02, R12, R14 · [Shore plants](SaltBayNature.md#живые-заросли).** Brush the flowers and roll a stone across the same plants. See if a partner can tell who just passed and which way they went. [Checks](Testing.md#shore-plants)

**[P] R02, R12, R14 · [Two-level harvest](SaltBayNature.md#как-собирать-орехи).** Both nut bushes are playable. Let a pair discover the high fruit after the first snack. Observe whether a friend moves to catch it and whether either player changes tools after a miss. [Checks](Testing.md#interactive-hazel)

**[P] R02, R12 · After the [scripted playtest](PhysicalSandbox.md#плейтест-у-орешника).** [Pickup underfoot and the push camera](Testing.md#pickup-and-push-camera) are playable. Let friends try the clearing without instructions. Watch for a second attempt, new rules and camera corrections on entering and leaving a push. Repeat the gate and airborne pass before extending the route.

**R02, R12 · Cooperative pushing.** [One rolling boulder](PhysicalSandbox.md#валун-в-networkplayer) is playable beside the first nut bush. Walk into it with free hands. Try steering with a second player and letting go on opposite sides. [Checks](Testing.md#cooperative-boulder-push)

**[P] R02, R12, R14 · Intercept a downhill roll.** [Try a catch](PhysicalSandbox.md#перехват-на-склоне) and a back hit on the first climb. A second player can join the catch and push uphill in parallel. Observe whether a pair discovers how to stop and release it before adding a new input or a penalty. [Checks](Testing.md#downhill-boulder)

**[P] R02, R12 · Knock down and rearrange.** [Three portable cones](PhysicalSandbox.md#три-шишки) now stand across the sand from the striped boulder. Watch whether a pair sets up a second attempt or invents a different target after the first hit. Leave the fork, wedge and precise placement open. [Checks](Testing.md#movable-cones)

**[P] R02, R11, R12, R14 · Physical sandbox.** [Research and proposed trial](PhysicalSandbox.md). Compare the snack alone, a pushable boulder by the same snack, and the same slope with movable targets. Watch what friends choose to do after they get the nut. Start with ordinary bodies and preserve one holder per carryable object. New wildlife mutations and shared lifting can wait for the results.

The [design goal](SPEC.md#как-должна-ощущаться-игра) is a surprise mutation that changes the group's plan. Use NetworkPlayer for each step. Play the same route before and after the change so the group can discover the difference.

**Current priority · R04–R14.** [Evolutionary sandbox and local goals](../../Decisions.md#adr-047--evolutionary-sandbox-and-local-goals). Test one interaction that a group can use both to reach a resource and to try a trick of its own. Use [Brine Run](CoreLoop.md#зачем-выходить-из-гнезда) to see how a mutation changes the plan. Food and gathering remain in scope. Once food is playable, check whether hunger encourages exploration and leaves time for experiments. The examples below are playtest options.

**R14 · Layout drafted.** [Salt Bay](SaltBay.md) places two biomes on the existing terrain. [Compare the paths](Art/SaltBay/index.html) or read the [survey](Testing.md#salt-bay-layout). The current layer marks the bushes, the sounding rock and the den. The first reed strip and den cover are playable. The cup and stream remain proposals.

**R11, R12, R14 · [Animal interactions](../../Decisions.md#adr-080--handling-animals-and-provoking-a-rush).** [Rules](SaltBayNature.md#краб-собиратель) · [Checks](Testing.md#animal-interactions). Show a shell, pick up the collector, take it home and feed it. Watch whether two players work this out without coaching. A shared egg remains a future experiment.

**R02, R12, R14 · [Multiple habitats](SaltBayNature.md#зоны-обитания).** [Host checks](Testing.md#multiple-animal-habitats). Try two players carrying different crabs, disconnect one and check that the other keeps the correct crab. Profile a populated island before choosing sleep distances or a streaming strategy. Procedural layout remains future work.

**[P] World interactions · deferred.** [Compare the same two abilities](WorldPlay.md#порядок-проверки) on one player and split across a pair. Try the comparison with a free shell while the crab is approaching. Blind replacement and a playable offspring with a wild parent are separate proposals. NPC breeding remains outside this slice.

**R02 · Ledge grab and rescue are off.** [ADR-021](../../Decisions.md#adr-021--one-press-teammate-rescue-after-a-ledge-impact) · [Review criteria](CoreLoop.md#судьба-спасения) · [Verification](Testing.md#ledge-rescue-disabled)

- [ ] **Decide whether to develop ledge rescue after choosing the repeatable group activity. If the answer is no, delete the dormant implementation.** Review before building a route that depends on a pull. Remove `LedgeRescue`, `LedgePose`, the prefab component, rescue-only network fields and RPC, F2 weight control, prompts, camera overrides and opt-in tests together. Keep the shared edge probes, jump grace, ordinary falls, pass, mutation hints and ragdoll carry.

1. **Pass the find (R02, R12).** Extend P1.2 with an early catch. Two players facing each other pass the same prop back and forth. A missed throw lands and remains available. Check both players in separate processes.
2. **Prove the shared character foundation (R02, R04).** [Ochre and Grebnik](BodyForms.md) share a rig, nine modular traits, a controller and contact points. The founder chooses a base and each conception fixes one parental base. Check whether two players can recognize their partner and identify the new trait while moving, catching and turning.
3. **Give the pass a purpose (R10, R12, R14).** [Brine Run](FirstOuting.md) has two approaches, a recovery shelf and a nest. Let the group choose what to do with the find. Check whether a pair splits up voluntarily and compare a trip with a fruit against reaching the far crown together.
4. **Change one creature (P2.2–P3, R03–R07).** The [mutation experiment](Mutations.md) now offers five gameplay outcomes and four independently inherited [proportions](BodyForms.md#степени-выраженности) with two directions and two strengths each. Repeat the same activity and watch for unprompted changes of route, pace, roles and who takes the next spore.
5. **Carry the consequence forward (P4–P5).** A consenting pair can already pass a trait to a playable descendant. Test whether the group recognizes it and changes its next expedition. Expand to the two biomes and the full set of loci after that loop works.

Resume Steam connectivity and P1.3 session checks once the team has settled on the online format. The milestone table below tracks the full acceptance scope.

**P2.1 · local vitals implemented (R11).** Sprinting spends stamina. NetworkPlayer keeps passive hunger paused during the first food trial. Forced starvation still drains HP down to zero. PlayerHUD shows all three reserves and includes satiety controls for playtesting. Zero HP triggers the P4.3 founder transition.

## P0 — Establish the baseline and test Steam connectivity

| Task | Status | Deliverable and exit criterion |
|---|---|---|
| P0.1 · Inventory | Done, 2026-12-03 | Audited the working tree, Unity version and packages, scenes, gameplay code, test sources, build settings and existing verification instructions. |
| P0.2 · Scope comparison | Done, 2026-12-03 | Mapped R01–R14 to current behavior and open decisions. Preserved the sandbox baseline and its previous checks. The team confirmed the four-player Steam target and the scope of Prototype0. |
| P0.3 · Choose a candidate | Done, 2026-12-03 | Selected the Windows x64 stack and trusted playing host for the spike. [Accepted configuration and rationale](../../Decisions.md#adr-015--windows-x64-steam-connectivity-spike) |
| P0.4 · Run the Steam spike | Local NGO probe passed · Steam check deferred | Confirm AppID access, test accounts and a build machine. Verify invite, map load and a host-confirmed object change on two real accounts, then four. Exercise host loss and a clean second session. Record evidence against the [P0.4 plan](Testing.md#p04--windows-x64-steam-test-plan). |

## P1–P6 — Playable milestones

| Stage and dependency | Tasks | Observable exit |
|---|---|---|
| P1 · Network foundation. Local P1.2 pickup precedes the Steam run. Steam integration follows P0.4. R01, R02, R12 | P1.1 spawn and bind one controller, camera and animated character per participant. P1.2 validate grab, release and throw for one ordinary prop. P1.3 handle a client leaving, host loss and a clean second session. LAN profile restoration passed. Steam admission and host-loss checks remain pending. | Four players move independently. Two reach for one prop, one gets it, both see the result. When a holding client leaves and the host stays, another player can pick up the single remaining item with the same ID. T08, T15 and an initial T16 run. |
| P2 · Organism and inheritance. Two action genes under [ADR-048](../../Decisions.md#adr-048--sneeze-and-spring-tail-trial) plus nine spore loci under [ADR-043](../../Decisions.md#adr-043--opposing-proportions) and [ADR-027](../../Decisions.md#adr-027--random-spores), seeded inheritance under [ADR-026](../../Decisions.md#adr-026--first-heritable-mutation). R03, R05, R06, R11 | P2.1 vitals implemented. P2.2 inheritance verified separately from conception. P2.3 throw, movement, stamina drain and recoil active. Reserve limits pending. | A gene changes an actual movement or resource parameter. A hidden allele can be inherited. Recalculation has a stable result. T01–T05 and the genetics part of T14. |
| P3 · Visible traits and evolugens. Five shared spores in NetworkPlayer. R04, R05, R07 | P3.1 three selectable forms and two archived forms, sockets and morph targets active. Keep the [current soft forms](Art/Minimal/NetworkPlayer.png) for the pass test. Independent color and pattern loci pending. P3.2 test the random pool with a human pair. P3.3 owner feedback live. [Two active mutations](ActiveMutations.md) paused in ordinary outings. | A player mutates during play. Peers agree on public appearance while private alleles reach only the permitted recipients. T03, T04, T07 and T14 as applicable. |
| P4 · Generations. Shared rebirth playable. R08, R09, R10, R11, R13 | P4.1–2 mutual consent, individual eggs and hidden inheritance are playable. P4.3 includes [rebirth at the nest](SPEC.md#личное-перерождение) and a new founder at zero HP. [Finite lifespan, inherited longevity and a shared extension](SPEC.md#старость-и-долголетие) now run in NetworkPlayer. Gene balance needs separate research. P4.4 validate the transition with people after the LAN host-change test. | Every owner selects one delivered egg. The group ends the expedition together. Each player starts the next run as their selected descendant. Check T06–T15 including partner exit and session reset. Death before confirmation is under review. |
| P5 · Complete the loop. After P4 and content decisions. R03–R05, R10–R14 | P5.1 shared nest construction, egg delivery, food, resources, shared storage and population recovery. P5.2 two authored biomes with configurable spawns and survival risk. P5.3 expand to 10–15 loci and 3–5 abilities. P5.4 UI for required states, end the run and restart. | A group can complete the loop using only in-world actions and game UI. A gene influences a route choice. Verify concurrent deposits and the authoring workflow in T07, T08, T13 and T18. |
| P6 · Acceptance and playtest. After P5. R01–R14 | P6.1 run the applicable automated and network checks. P6.2 run four real Steam clients including the host for 30–60 minutes. P6.3 resolve blockers and record limitations. P6.4 capture player observations and the team's conclusion. | All applicable T01–T18 have evidence. A harmful inherited trait manifests in a later generation. The designer records what players inferred, whether it affected a partner or route choice, and whether they wanted to continue. |

Decisions are due before the first task that consumes them. For P1, check pairs, trios and four players with changing rosters between runs. Decide on solo start, continuation alone and the remaining client-exit rules. P2 covers allele rules, baselines and modifiers. P3 covers visibility, initial traits and cosmetic slots. P4 covers growth, disconnection, age settings, founder traits and death cost. P5 covers the resource economy, map, final content and balance. Each [P] remains a proposal until the team records its choice.

For P1.3, a host exit ends the run and any participant can start a fresh world. Host migration is deferred. NetworkPickup exercises a local profile with one test unlock. NetworkPlayer restores a single active creature and both parent branches in a fresh world. [LAN checks](Testing.md#character-profiles--2026-12-21) include a new host and changed roster. [ADR-030](../../Decisions.md#adr-030--characters-and-lineage-across-sessions) · [ADR-018](../../Decisions.md#adr-018--local-player-progress-and-fresh-runs)

P1.2 pickup, release and holder disconnect passed on loopback with two remote contenders. The separate server process resolved both requests without a local player. WASD movement, pickup while walking and an out-of-reach refusal on delayed input now have a separate-server check. Throwing the prop and picking it up at its replicated landing position passed on loopback. P1.1 with the animated Prototype0 player, local camera and replicated facing now passes in two windows on one Mac. NetworkPlayer now uses the authored TestProp, PlayerGrab and owner-bound PlayerHUD for P1.2. [NetworkPlayer prop playtest](Testing.md#p12--testprop-and-playerhud-in-networkplayer) · [P1.1 playtest](Testing.md#p11--two-animated-players-on-the-prototype0-map) · [Results and reproduction](Testing.md#p12--network-pickup-on-loopback) · [ADR-017](../../Decisions.md#adr-017--playing-host-and-independent-server-simulation)

## Prototype0 — sandbox history

These phase numbers identify earlier experiments in the local scene.

| Original phase | Outcome |
|---|---|
| 1 · Player foundation | Implemented and playtested. Third-person walk, run, jump, fall, Y-threshold return and look-driven Cinemachine yaw. Optional forward recentering was deferred. |
| 2 · Physical interaction | Implemented and playtested. Find a reachable prop, grab, hold, release, pick it up again and throw. Throw recorded 2026-09-30. |
| 3 · Heavy prop dragging | Tested 2026-09-28 and removed 2026-09-29 after collisions with the CharacterController. HeavyProp remains scenery. ADR-007 preserves the experiment. |
| 4 · Ragdoll | Implemented for the sandbox. Bone physics, recovery, GettingUp handoff and locomotion/holding animation reached the playtest milestone on 2026-09-30. |
| 5 · Living entities | Implemented and checked locally: grab a downed copy, carry it, turn under load, release and recover on supported ground. Limb dragging and the proposed hazard-to-safety rescue scenario were never completed. |
| 6 · Simple actions | Food, basic attack, call/shout and broader object actions remained proposals. Food now has its own slice requirements. Attack input while holding a prop performs the existing throw. |
| 7 · NPC interaction | NPC interaction and NPC mating remained proposals. R08 specifies two consenting players. |
| 8 · Multiplayer experiment | The original two-player connection and ragdoll/carry synchronization work never shipped. The four-player slice follows P0–P6. |

Other historical ideas included 4–6 players, large shared objects, procedural maps, progression, trigger-based kill zones, movement tuning and world collision authoring. Their presence in the sandbox history adds no work to the active slice.
