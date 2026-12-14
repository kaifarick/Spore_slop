# Prototype progress · 2026-12-04

The active deliverable is the four-player Steam prototype. P0.1–P0.3 are complete. The team selected the Windows x64 stack and trusted playing host for P0.4. NetworkPlayer is the only enabled scene in the shared build settings. [Roadmap](Roadmap.md) · [Stack decision](../../Decisions.md#adr-015--windows-x64-steam-connectivity-spike)

## Available in the working tree

- NetworkPlayer provides third-person walk, sprint, jump, fall, camera-relative movement, a look-driven camera, a Y-threshold return and animated locomotion.
- The player finds an ordinary prop in reach, holds it at a hand point, releases it, picks it up again and throws along body facing. Heavy prop dragging was tested and removed.
- The shared Player prefab retains local ragdoll, carry and recovery. The physics fixtures and the wall playtest exercise them in temporary scenes.
- The separate Prototype0 scene has been retired. Check the NetworkPlayer prefab variant when changing shared component settings. [Test results and reproduction](Testing.md) · [Component ownership](../../Architecture.md)

## Slice baseline against the SPEC

| Requirements | Status | Evidence or missing behavior |
|---|---|---|
| R01 | Partial | The separate P0.4 scene has an NGO counter and local host/client controls. NetworkPickup has a local profile with one test unlock, First pickup. Steam session setup and shared map loading are pending. After host loss and a restart of all three local Players, a former client hosted a fresh world and each player retained their own unlock state. [P0.4 plan](Testing.md#p04--windows-x64-steam-test-plan) · [Profile test](Testing.md#host-exit-and-local-player-progress) |
| R02 | Partial | Two NetworkPlayer windows independently drove the animated Player and its local camera. Both peers saw the other player move, turn and play the walking animation. Four-player acceptance and gene-driven parameters remain open. [Player prefab](../../Assets/_Project/Prefabs/Player.prefab) |
| R03, R06 | Partial | Unity locus assets define valid allele IDs. Each runtime genotype owns its allele copies. Inheritance and the first gameplay loci depend on the rules still open in the SPEC. [Genotype and inheritance requirements](SPEC.md#r03-и-r06--генотип-наследование-и-носительство) |
| R04, R05, R07 | Absent | No derived phenotype, gene-driven stats, abilities or evolugens in gameplay. |
| R08, R09, R10 | Absent | No consent, reproduction, succession or shared nest. PlayerRespawn teleports the same local character. [PlayerRespawn](../../Assets/_Project/Scripts/Player/PlayerRespawn.cs) |
| R11 | Partial | Each creature owns stamina, HP and satiety. Starvation drains HP while satiety is zero. PlayerHUD shows the local creature's three reserves in NetworkPlayer. The F2 panel adjusts its satiety. The death transition belongs to P4.3, and food consumption belongs to P5.1. |
| R12 | Partial | NetworkPlayer now runs the same PlayerGrab against a TestProp variant on the host. Players can drop, throw and recover the same prop on the authored map. NetworkPickup verifies one prop with a stable ID for the session, exclusive pickup, release, throwing and recovery after holder disconnect. Resource spawning rules, consumption and shared storage are pending. [Prop smoke test](../../Assets/_Project/Tests/PlayMode/PlayerGrabSmokeTests.cs) |
| R13, R14 | Absent | No shared population outcome or two-biome resource loop. NetworkPlayer supplies the map for local gameplay checks. |

## Verification and dependencies

All 14 PlayMode cases passed after retiring Prototype0. The suite covers sprint, hunger and HUD on a NetworkPlayer host, plus contested pickup and local ragdoll physics in temporary fixtures. T08 has local cross-process evidence. [Current scene tests](Testing.md#networkplayer-scene-tests) · [Network results](Testing.md#p12--testprop-and-playerhud-in-networkplayer)

**Current · P2.2.** Locus authoring and per-creature genotype data are in place. The next step is seeded inheritance once the team settles how allele copies are passed on. The death transition is scheduled with P4.3. Steam connectivity and P1.3 session checks are deferred until the online format is settled. [Roadmap](Roadmap.md)

**P0.4 · local probe passed.** [SteamConnectivitySpike](../../Assets/_Project/Scenes/SteamConnectivitySpike.unity) contains the host-owned shared counter. The macOS loopback runs passed with two and four players using NGO 2.13.1 and Unity Transport 2.7.3. The Steam run still needs the ADR-015 Steam packages, an AppID, distinct entitled accounts and Windows playtest devices. The LAN fixture has a separate Windows x64 build. [Local results](Testing.md#p04--local-ngo-probe) · [Steam test plan](Testing.md#p04--windows-x64-steam-test-plan)

**P1.2 · NetworkPlayer two-window check passed (R12).** The playing host and a guest saw the same TestProp in hand, in flight and at rest. The guest picked it up at the landing spot. Concurrent grabs produced one holder, and a guest leaving while holding freed the same item for the host. PlayerHUD shows the local creature’s three reserves and its F2 satiety controls. [Results and controls](Testing.md#p12--testprop-and-playerhud-in-networkplayer)

**P1.2 · NetworkPickup fixture passed.** Two remote clients contended for one prop on an NGO server. Both reported the same holder and item ID. A normal release and a holder disconnect each allowed the remaining player to pick up that same prop again. Players now walk with WASD. A moving player can carry the item, and a delayed pickup is refused if the player has left reach when the server handles E. After a throw, both clients see the landing and a second player can pick up the same item there. The playing host can now create a run from the menu and another player can join by IPv4. Two Players passed that check on one Mac, and the playtester confirmed the manual run. [LAN playtest](Testing.md#lan-menu-and-two-window-playtest) · [Throw check](Testing.md#throw-and-pickup-at-the-landing-position) · [NetworkPickup](../../Assets/_Project/Scenes/NetworkPickup.unity) · [Results and reproduction](Testing.md#p12--network-pickup-on-loopback)

**P1.1 · two-player LAN check passed (R02).** The host and client each controlled their own Player on the Prototype0 map and saw the other character walk and turn. The Mac build opens two windows from Finder. [NetworkPlayer playtest](Testing.md#p11--two-animated-players-on-the-prototype0-map) · [Player prefab](../../Assets/_Project/Prefabs/NetworkPlayer.prefab)
