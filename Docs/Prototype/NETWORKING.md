# NetworkPlayer · shoulder test

The existing host runs movement, a registered player prefab and the shared world. Keep this listen server for 1–4 players. Each owner sends their own input. Joining and leaving a ride never transfer ownership. No rollback or new transport. The local opening-step preview is presentation only. Disable it for both participants during shared movement.

- [Editor](../../ProjectSettings/ProjectVersion.txt) `m_EditorVersion: 6000.3.19f1`.
- [Manifest](../../Packages/manifest.json) `"com.unity.netcode.gameobjects": "https://github.com/Unity-Technologies/com.unity.netcode.gameobjects.git?path=/com.unity.netcode.gameobjects#d0ab9f1a485af14feff90b9a442eafc6d6350701"`. Installed package.json reports `"version": "2.13.1"`.
- [Lock](../../Packages/packages-lock.json) `"com.unity.transport"` → `"version": "2.7.3"`.
- Existing [player](../../Assets/_Project/Prefabs/NetworkPlayer.prefab) uses `Unity.Netcode.NetworkObject`. [NetworkGenes](../../Assets/_Project/Scripts/NetworkPlayer/NetworkGenes.cs) reads `public string ModelId => _look.Value.Form.ToString();`.
- 2026-12-27. No multiplayer clone package or NGO audit commands exposed in this Editor. Before editing, invoked Create run and read the registered player on the host via script eval. `{"IsHost":true,"frame":2029,"prefab":"NetworkPlayer","NetworkObjectId":15,"IsSpawned":true,"form":"soft-plyukh"}`. Use separate local development players to check both roles over loopback.

## Island crossings

**2026-12-27 · [Routes](IslandRoutes.html) · [Local checks](Testing.md#island-crossings).** Use matching terrain on the host and guests. The slopes are static scene geometry. The guest sends ordinary movement, stops pushing, then later jumps on the leaf. The host resolves the rolling stone, reed contacts, pickup and throw, leaf pressure and launch. There is no route state to claim, replicate or release on disconnect. The packet format is unchanged.

**Repeat locally.** Temporarily stage [CrossingRun.cs](../../Tools/Tests/CrossingRun.cs) under Assets/_Project/Tests, compile and build just NetworkPlayer as a macOS development player. Remove the staged copy and its generated meta and recompile. Run [network_crossings.py](../../Tools/Tests/network_crossings.py) with the app and a fresh trace folder, then repeat with another folder. Use `--players 2 --profile 0` and `--players 4 --profile 3`. The [launcher](../../Tools/Tests/network_leaf_grip.py) uses loopback. The host sets each initial pose once. Two players act, any additional seats observe. The last trial sets an initial stone speed of 2.27 m/s at the former east slot.

| Build run | Guest median RTT reported by transport | Reed flashes per seat | Cone peak Y across seats | Final east Z |
|---|---|---:|---|---|
| Two, clean | 16 ms | 7 | 4.217–4.258 m | 9.087–9.131 m |
| Four, first | 150, 566, 566 ms | 7 | 4.214–4.258 m | 9.036–9.138 m |
| Four, repeat | 167, 283, 283 ms | 7 | 4.215–4.258 m | 9.038–9.135 m |

The four-seat profile configures 140 ms round trip, 10 ms jitter and 2% packet loss. Observer RTT readings stayed fixed through the first run. For a separate measure of what peers received, the cone first rose past Y 3 on guests 169–274 ms after the host in the four-seat runs. These are sampled transforms, not input latency measurements.

**One incorrect timing assertion.** At 23 s the first guest showed Z 7.495 and crossed 7.5 at 23.028. The host crossed at 22.805. The verifier now starts the five-second roll check as each peer receives the new stone pose and also requires a finish past Z 8.5. Replayed all four initial traces, then repeated the live run. All seats agreed on the three outcomes. No Steam connection or human participants.

## Clearing to brook

**2026-12-27 · [Geometry](SaltBayNature.md#от-поляны-до-ручья) · [Play Mode](Testing.md#clearing-to-brook).** Keep identical island meshes on all peers. The host samples contact, the current and the existing interaction rules. The two owners only send their own movement. Observers see the replicated stone, players, props and local wakes. No added message, inventory state or protocol field.

**Repeat.** Stage [BrookRun.cs](../../Tools/Tests/BrookRun.cs) only in a local development copy under Assets/_Project/Tests. Build NetworkPlayer for macOS. Run [network_brook.py](../../Tools/Tests/network_brook.py) against the app with a fresh output directory and either `--players 2 --profile 0` or `--players 4 --profile 3`. Remove the staged fixture after the build. In phase 2 the stone starts at its clearing location. Two players start behind it, push together and release from their own view. In phase 3 the test sets up an independent fork crossing. It records both players returning the stone to dry land, then one moving a cone upstream for the other to catch.

| Local windows | Guest median RTT | Host last push Z | Time from last push to Z 11.3 | Farthest Z across peers in phase 2 | Guest catch on host in phase 3 |
|---|---|---|---|---|---|
| 2 | 33 ms | 7.45 | 3.00 s | 11.86–11.90 | 20.31 s |
| 4 | 167, 300, 284 ms | 7.85 | 2.98 s | 11.78–11.84 | 19.92 s |

**Checks.** All windows saw joint contact, free rolling over the seam, immersion, both arms, pickup and release, and the final handoff. The four-window profile adds 140 ms round trip with 10 ms one-way jitter and 2% independent loss. The three links dropped 160/7708, 150/7383 and 143/6984 datagrams. The initial driver read the previous stone position and consumed its own stop before moving. It now waits until movement starts before evaluating release. Both final runs passed. Scripted loopback on one Mac leaves human perception and Steam transport untested.

## Reed pocket

**2026-12-27 · [Rules](WorldChanges.md#камышовый-карман) · [Editor tests](Testing.md#reed-pocket).** Protocols 30–33 separate the new NetworkForage layout from earlier builds. Each owner sends normal movement, pickup or throw input. The host resolves impacts and publishes the start of the fold and any pending rise. Collision faces follow that state on every peer. New guests sample it silently. Brush sounds and small bends can be lost independently of the opening. The boulder, fork split and props use their existing replication.

**Reproduction.** Temporarily stage [BrookRun.cs](../../Tools/Tests/BrookRun.cs) under Assets/_Project/Tests, recompile and build NetworkPlayer for macOS Development. Remove the staged source and its meta, then recompile. Run [network_reeds.py](../../Tools/Tests/network_reeds.py) with the app path, an unused trace folder, `--players 2` or `--players 4`, and `--profile 0` or `--profile 3`. These use isolated profiles and local UDP. The fixture positions the players and props. It fires a cone to open the empty catch before the first guest connects. The host stands in the opening, then steps away. After the first recovery it loads two loose cones. Guest 1 sprints through on normal movement input, disconnects, and the others watch both cones drift to the shoal.

**Observations from build `build_7d5bee1bc7b9`.** The table shows wall clock differences between the host and guest samples of the second opening and the host interval until the next recovery. These include rendering and transport. Profile 3 adds 140 ms round trip with ±10 ms jitter and 2% independent packet loss. It does not fix measured RTT at 140 ms.

| Local windows | Profile | Guest opening after host | Host open duration | Dropped datagrams |
|---|---|---|---|---|
| 2 | 0 | 21 ms | 8.049 s | 0 / 1361 |
| 2 | 3 | 125 ms | 8.034 s | 32 / 1306 |
| 4 | 0 | 24–28 ms | 8.029 s | 0 / 5299 |
| 4 | 3 | 113–122 ms | 8.032 s | 109 / 5444 |

Every recorded frame showed either three enabled boxes or an open gap with zero. Late guests saw the initial gap. The departure did not cancel the opening, return the cargo or reset the remaining players.

[Existing route](../../Tools/Tests/network_brook.py) also passed with four windows under profile 3. Across the four views the ordinary right-hand cone reached X −2.25 to −2.24, the diverted one reached X −7.67. Both catches and releases succeeded. The two pushers returned the stone to X −0.31, then the host retrieved the left cone and released it again upstream. All peers saw the guest catch that same object on the right at 20.03–20.13 s into the return sequence.

## Island jump retest

**2026-12-27 · [Routes](Testing.md#island-jump-routes).** The new cap check in [network_partner.py](../../Tools/Tests/network_partner.py) measures the ascent above the seated root. The upper bound on this ordinary paired jump is 2.55 m including measurement tolerance. The route table includes another 0.57 m down to the lower player's starting height. There is no protocol or owner change.

Development build `build_1af05d322109` passed the same three scripted takes on localhost with four simultaneous windows, all three forms, 140 ms added round trip, ±10 ms jitter and 2% configured packet loss. Observed losses by guest were 57/2966, 55/2777 and 47/2415. The host and first guest saw the first pair rise 2.40 m. Guests 2 and 3 measured 2.38 m for the second pair. The moving exit without a lower jump peaked at 1.18–1.20 m above the seat, a set-down at −0.01 to 0.00 m. All four windows reported CPCP, PCPC, CPCP followed each time by four free players. This checks the transitions on sand. The route-specific legs ran in the Editor.

## Earlier cross-process observations

After the camera and forward-exit changes, build `build_ca1c0499b189` (StandaloneOSX, NetworkPlayer, zero warnings and errors) replaced `build_820f6c34343d` (345 warnings, zero errors). The temporary [PartnerRun](../../Tools/Tests/PartnerRun.cs) fixture sampled each spawned player's replicated Carrying and Riding properties after rendering in every process. [Verifier](../../Tools/Tests/network_partner.py) · [Two simultaneous pairs](Art/SaltBay/ShoulderPairs.jpg). The fixture was removed from Assets after building. No additional RPC, network ownership change or contact authority is required for measurement.

Exact role strings in seat order. C means carrier, P passenger and a dash means free. Sampling windows 2.25–2.95 s for the coupled rows and 4.65–5.85 s for the free rows, measured from the staged start of each take. The first and third takes use the same pairs. The second swaps the players in each pair.

| Process | Spawned players | Running exit | Rising exit | Lower player releases | After each exit |
|---|---:|---|---|---|---|
| Clean host | 2 | CP | PC | CP | -- |
| Clean guest | 2 | CP | PC | CP | -- |
| Delayed host | 4 | CPCP | PCPC | CPCP | ---- |
| Delayed guest 1 | 4 | CPCP | PCPC | CPCP | ---- |
| Delayed guest 2 | 4 | CPCP | PCPC | CPCP | ---- |
| Delayed guest 3 | 4 | CPCP | PCPC | CPCP | ---- |

Observed launcher output on the clean guest included `(1, 0) CP -> -- height +1.20m, travel 3.49m, max hand-ankle 0.12m, RTT 34ms`. The delayed host reported `(0, 1) PCPC -> ---- height +3.39m, travel 3.12m, max hand-ankle 0.12m, RTT 0ms`. Guest 1 reported `(1, 1) PCPC -> ---- height +3.39m, travel 3.12m, max hand-ankle 0.12m, RTT 150ms`. Guests 2 and 3 measured +3.63 m and 3.47 m for their pair on the same take. The host sees its own input without a network trip. The measurements compare stable states and trajectories, not identical rendered frames. Roles were observed by the scripted fixture in each build. No MPPM or independent remote inspection was available.

Loopback only. Added 140 ms RTT, ±10 ms jitter and 2% independent packet loss. Observed losses 57/2951, 55/2718 and 47/2418. All three current founder forms took part. Tight spaces, spring, clay, strong hits, character reset, despawn and consent checks were covered in the Editor only. True mid-ride cable loss, a mixed-version join, rebirth or starvation mid-ride, extreme proportions, Windows, Steam and human play remain unverified. No host migration.
