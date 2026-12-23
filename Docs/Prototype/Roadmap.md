# Prototype roadmap

The target is PC/Steam co-op for [up to four players](../../Decisions.md#adr-029--up-to-four-players). P0.1–P0.3 are complete and local preparation for P0.4 has started. The Steam run is pending. P1.2 is playable in NetworkPlayer, the main gameplay scene. R IDs refer to the [SPEC](SPEC.md), T IDs to the [test matrix](Testing.md). The [handoff](Progress.md) records the current implementation.

## First playable outing · iteration order

The [design goal](SPEC.md#как-должна-ощущаться-игра) is a surprise mutation that changes the group's plan. Use NetworkPlayer for each step. Play the same route before and after the change so the group can discover the difference.

**Current priority · R04–R14.** [Evolutionary sandbox and local goals](../../Decisions.md#adr-047--evolutionary-sandbox-and-local-goals). Test one interaction that a group can use both to reach a resource and to try a trick of its own. Use [Brine Run](CoreLoop.md#зачем-выходить-из-гнезда) to see how a mutation changes the plan. Food and gathering remain in scope. Once food is playable, check whether hunger encourages exploration and leaves time for experiments. The examples below are playtest options.

**Next session · R14.** Sketch [one map with two biomes](WorldPlay.md#два-берега-и-одно-гнездо) around the existing nest. Mark the route out and back, food, resources and places to play after eating. See the [handoff](Progress.md#start-here-next-session).

**[P] World interactions.** [Compare the same two abilities](WorldPlay.md#порядок-проверки) on one player and split across a pair. Then try a food shell that draws an answering tap from behind a rock. Blind replacement and a playable offspring with a wild parent are separate proposals. NPC breeding remains outside this slice.

**R02 · Ledge grab and rescue are off.** [ADR-021](../../Decisions.md#adr-021--one-press-teammate-rescue-after-a-ledge-impact) · [Review criteria](CoreLoop.md#судьба-спасения) · [Verification](Testing.md#ledge-rescue-disabled)

- [ ] **Decide whether to develop ledge rescue after choosing the repeatable group activity. If the answer is no, delete the dormant implementation.** Review before building a route that depends on a pull. Remove `LedgeRescue`, `LedgePose`, the prefab component, rescue-only network fields and RPC, F2 weight control, prompts, camera overrides and opt-in tests together. Keep the shared edge probes, jump grace, ordinary falls, pass, mutation hints and ragdoll carry.

1. **Pass the find (R02, R12).** Extend P1.2 with an early catch. Two players facing each other pass the same prop back and forth. A missed throw lands and remains available. Check both players in separate processes.
2. **Prove the shared character foundation (R02, R04).** [Ochre and Grebnik](BodyForms.md) share a rig, nine modular traits, a controller and contact points. The founder chooses a base and each conception fixes one parental base. Check whether two players can recognize their partner and identify the new trait while moving, catching and turning.
3. **Give the pass a purpose (R10, R12, R14).** [Brine Run](FirstOuting.md) has two approaches, a recovery shelf and a nest. Let the group choose what to do with the find. Check whether a pair splits up voluntarily and compare a trip with a fruit against reaching the far crown together.
4. **Change one creature (P2.2–P3, R03–R07).** The [mutation experiment](Mutations.md) now offers five gameplay outcomes and four independently inherited [proportions](BodyForms.md#степени-выраженности) with two directions and two strengths each. Repeat the same activity and watch for unprompted changes of route, pace, roles and who takes the next spore.
5. **Carry the consequence forward (P4–P5).** A consenting pair can already pass a trait to a playable descendant. Test whether the group recognizes it and changes its next expedition. Expand to the two biomes and the full set of loci after that loop works.

Resume Steam connectivity and P1.3 session checks once the team has settled on the online format. The milestone table below tracks the full acceptance scope.

**P2.1 · local vitals implemented (R11).** Sprinting spends stamina. NetworkPlayer suspends passive hunger until food exists. Forced starvation still drains HP down to zero. PlayerHUD shows all three reserves and includes satiety controls for playtesting. Zero HP triggers the P4.3 founder transition.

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
| P3 · Visible traits and evolugens. Five shared spores in NetworkPlayer. R04, R05, R07 | P3.1 three selectable forms and two archived forms, sockets and morph targets active. Keep the [current soft forms](Art/Minimal/NetworkPlayer.png) for the pass test. Independent color and pattern loci pending. P3.2 test the random pool with a human pair. P3.3 owner feedback and [two active mutations](ActiveMutations.md) live. Test the duo and the inherited pair. | A player mutates during play. Peers agree on public appearance while private alleles reach only the permitted recipients. T03, T04, T07 and T14 as applicable. |
| P4 · Generations. Playable rebirth. R08, R09, R10, R11, R13 | P4.1–2 mutual consent, individual eggs and hidden inheritance are playable. P4.3 covers [rebirth at the nest](SPEC.md#личное-перерождение) and a new founder at zero HP. [Finite lifespan, inherited longevity and a shared extension](SPEC.md#старость-и-долголетие) now run in NetworkPlayer. Gene balance needs separate research. P4.4 validate the transition with people after the LAN host-change test. | The sender chooses one immediate world egg. All other eggs of that creature expire. Other players keep their bodies and options. Check T06–T15 including death before confirmation, partner exit and session reset. |
| P5 · Complete the loop. After P4 and content decisions. R03–R05, R10–R14 | P5.1 food, resources, shared storage and population recovery. P5.2 two authored biomes with configurable spawns and survival risk. P5.3 expand to 10–15 loci and 3–5 abilities. P5.4 UI for required states, end the run and restart. | A group can complete the loop using only in-world actions and game UI. A gene influences a route choice. Verify concurrent deposits and the authoring workflow in T07, T08, T13 and T18. |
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
