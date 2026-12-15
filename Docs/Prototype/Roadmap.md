# Prototype roadmap

The target is a four-player PC/Steam run. P0.1–P0.3 are complete and local preparation for P0.4 has started. The Steam run is pending. P1.2 is playable in NetworkPlayer, the main gameplay scene. R IDs refer to the [SPEC](SPEC.md), T IDs to the [test matrix](Testing.md). The [handoff](Progress.md) records the current implementation.

## First playable outing · iteration order

The [design goal](SPEC.md#как-должна-ощущаться-игра) is a surprise mutation that changes the group's plan. Use NetworkPlayer for each step. Play the same route before and after the change so the group can discover the difference.

1. **Pass the find (R02, R12).** Extend P1.2 with an early catch. Two players facing each other pass the same prop back and forth. A missed throw lands and remains available. Check both players in separate processes.
2. **Prove the shared character foundation (R02, R04).** In NetworkPlayer, playtest starts, stops, turns, jumping, landing and exchanging a prop on the current controller. Use two distinct rough visual prefabs on one rig to expose foot sliding, hand offsets and unreadable poses. Compare reach and traversal at identical stats. Try one visible mutation on both bases before expanding the roster.
3. **Give the pass a purpose (R10, R12, R14).** Block out a short return to the nest with a ledge, a safe lower path to recover misses and a visible delivery spot. Test whether a pair chooses to split up. A solo host must be able to walk the long route.
4. **Change one creature (P2.2–P3, R03–R07).** Agree the first effect and allele rules with the owner. Derive a visible trait and a physical parameter from the same locus. Repeat the delivery after a mutation. Watch for an unprompted change of route or roles. Tune this interaction before adding further traits.
5. **Carry the consequence forward (P4–P5).** After lifecycle decisions, let a consenting pair pass the trait to a playable descendant. Test whether the group recognizes it and changes its next expedition. Expand to the two biomes and the full set of loci after that loop works.

Resume Steam connectivity and P1.3 session checks once the team has settled on the online format. The milestone table below tracks the full acceptance scope.

**P2.1 · local vitals implemented (R11).** Each creature spends stamina when sprinting. Satiety falls over time, then starvation drains HP down to zero. PlayerHUD shows all three reserves and includes satiety controls for playtesting. The transition from zero HP to death is scheduled with P4.3.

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
| P1 · Network foundation. Local P1.2 pickup precedes the Steam run. Steam integration follows P0.4. R01, R02, R12 | P1.1 spawn and bind one controller, camera and animated character per participant. P1.2 validate grab, release and throw for one ordinary prop. P1.3 handle a client leaving, host loss and a clean second session. P1.3 is deferred until the online format is settled. | Four players move independently. Two reach for one prop, one gets it, both see the result. When a holding client leaves and the host stays, another player can pick up the single remaining item with the same ID. T08, T15 and an initial T16 run. |
| P2 · Organism and inheritance. Locus authoring and genotype data are implemented. The team still needs to approve the inheritance and phenotype rules. Shared mechanic checks can use NetworkPlayer while session work is deferred. R03, R05, R06, R11 | P2.1 add organism parameters, HP, stamina and hunger. P2.2 implement configurable loci and seedable inheritance. P2.3 derive phenotype for 3–4 loci, feed movement and restrict private data. | A gene changes an actual movement or resource parameter. A hidden allele can be inherited. Recalculation has a stable result. T01–T05 and the genetics part of T14. |
| P3 · Visible traits and evolugens. After P2. R04, R05, R07 | P3.1 bind colors, pattern and cosmetic slots. P3.2 put a configured mutation source in the world. P3.3 present the first abilities and owner feedback. | A player mutates during play. Peers agree on public appearance while private alleles reach only the permitted recipients. T03, T04, T07 and T14 as applicable. |
| P4 · Generations. After P3 and approval of the lifecycle rules. R08, R09, R10, R11, R13 | P4.1 add the nest, birth location and approved sex assignment. P4.2 implement consent and the approved process for producing offspring. P4.3 process death at zero HP, apply the population cost once and bind the participant to a new creature. P4.4 exercise simultaneous deaths, parent exit, a missing offspring, a single-sex group and population exhaustion. | A mutation passes through reproduction to a new playable individual in the same run. Living participants keep their state. Check T06–T14 using the approved lifecycle and visibility rules. |
| P5 · Complete the loop. After P4 and content decisions. R03–R05, R10–R14 | P5.1 food, resources, shared storage and population recovery. P5.2 two authored biomes with configurable spawns and survival risk. P5.3 expand to 10–15 loci and 3–5 abilities. P5.4 UI for required states, end the run and restart. | A group can complete the loop using only in-world actions and game UI. A gene influences a route choice. Verify concurrent deposits and the authoring workflow in T07, T08, T13 and T18. |
| P6 · Acceptance and playtest. After P5. R01–R14 | P6.1 run the applicable automated and network checks. P6.2 run four real Steam clients including the host for 30–60 minutes. P6.3 resolve blockers and record limitations. P6.4 capture player observations and the team's conclusion. | All applicable T01–T18 have evidence. A harmful inherited trait manifests in a later generation. The designer records what players inferred, whether it affected a partner or route choice, and whether they wanted to continue. |

Decisions are due before the first task that consumes them. For P1, agree the minimum party size for gameplay and the remaining client-exit rules for the run, creature and population. P2 covers allele rules, baselines and modifiers. P3 covers visibility, initial traits and cosmetic slots. P4 covers sex, pregnancy, disconnection, offspring allocation, fallback and death cost. P5 covers the resource economy, map, final content and balance. Each [P] remains a proposal until the team records its choice.

For P1.3, a host exit ends the run and any participant can start a fresh world. Host migration is deferred. NetworkPickup exercises a local profile with one test unlock. The team still needs to choose the personal progress players will earn in the gameplay slice and verify it on the target build. [ADR-018](../../Decisions.md#adr-018--local-player-progress-and-fresh-runs)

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
