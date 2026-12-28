"""Run the NetworkPickup macOS Development Player with two remote contenders."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import ExitStack
import json
import os
from pathlib import Path
import plistlib
import signal
import subprocess
import tempfile
import time

FREE = str(2**64 - 1)
SNAPSHOT = """
var netType = System.Type.GetType("Unity.Netcode.NetworkManager, Unity.Netcode.Runtime", true);
var net = netType.GetProperty("Singleton").GetValue(null);
var itemType = System.Type.GetType("SporeSlop.NetworkPickup.NetworkPickupItem, Assembly-CSharp", true);
var items = UnityEngine.Object.FindObjectsByType(itemType, UnityEngine.FindObjectsSortMode.None);
var players = 0;
var localPlayers = 0;
var positions = new System.Collections.Generic.List<string>();
var local = netType.GetProperty("LocalClientId").GetValue(net).ToString();
var objType = System.Type.GetType("Unity.Netcode.NetworkObject, Unity.Netcode.Runtime", true);
foreach (var obj in UnityEngine.Object.FindObjectsByType(objType, UnityEngine.FindObjectsSortMode.None))
{
    if (!(bool)objType.GetProperty("IsPlayerObject").GetValue(obj)) continue;
    players++;
    var owner = objType.GetProperty("OwnerClientId").GetValue(obj).ToString();
    positions.Add(owner + "=" + ((UnityEngine.Component)obj).transform.position.ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
    if (owner == local) localPlayers++;
}
var item = items.Length == 1 ? items[0] : null;
return string.Join("|", netType.GetProperty("IsServer").GetValue(net), netType.GetProperty("IsClient").GetValue(net),
    local, players, localPlayers, items.Length, item == null ? null : itemType.GetProperty("NetworkObjectId").GetValue(item),
    item == null ? null : itemType.GetProperty("Holder").GetValue(item), item == null ? null : itemType.GetProperty("LastResult").GetValue(item),
    item == null ? null : ((UnityEngine.Component)item).transform.position.ToString("F2"), string.Join(";", positions),
    item == null ? null : itemType.GetProperty("InFlight").GetValue(item));
"""
INTERACT = """
var type = System.Type.GetType("SporeSlop.NetworkPickup.PickupControls, Assembly-CSharp", true);
type.GetMethod("Interact").Invoke(UnityEngine.Object.FindFirstObjectByType(type), null);
return "sent";
"""


def until(read, matches, description, timeout=30):
    end = time.monotonic() + timeout
    while True:
        value = read()
        if matches(value):
            return value
        if time.monotonic() >= end:
            raise RuntimeError(f"{description}: {value}")
        time.sleep(0.1)


def stop(process):
    if process.poll() is None:
        process.terminate()
        try:
            process.wait(timeout=5)
        except subprocess.TimeoutExpired:
            process.kill()
            process.wait()


def run(args, work, cleanup):
    cli = str(args.unity_cli.expanduser().resolve())
    with (args.app / "Contents/Info.plist").open("rb") as info:
        binary = plistlib.load(info)["CFBundleExecutable"]
    for name, script in [("snapshot", SNAPSHOT), ("interact", INTERACT)]:
        (work / f"{name}.cs").write_text(script)
    pool = cleanup.enter_context(ThreadPoolExecutor(max_workers=3))

    def launch(name, *flags):
        bundle = work / f"{name}.app"
        if not bundle.exists():
            subprocess.run(["cp", "-cR", args.app, bundle], check=True)
        descriptor = bundle / ".unity-pipeline-runtime-port"
        descriptor.unlink(missing_ok=True)
        display = (["-screen-fullscreen", "0", "-screen-width", "800", "-screen-height", "520"]
                   if args.characters or args.player_prop or args.sandbox in ("pair", "plants", "sand") else ["-batchmode", "-nographics"])
        # These fixtures exercise loading an existing family or immediate replacement after death.
        profile_flags = ["-plyukhSave"] if args.lineage or args.generations else []
        # These older trials explicitly grant C/V. Other sessions use the base sandbox.
        if args.orchard or args.sandbox in ("plants", "pair", "crew"):
            profile_flags.append("-plyukhActions")
        profile_root = str(work / "profiles" / name)
        process = subprocess.Popen([bundle / "Contents/MacOS" / binary, *display,
                                    "-logFile", work / f"{name}.log", *profile_flags, *flags],
                                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
                                   env={**os.environ, "SPORESLOP_PICKUP_PROFILE_DIR": profile_root,
                                        "SPORESLOP_CREATURE_PROFILE_DIR": profile_root})
        cleanup.callback(stop, process)
        def ready():
            if process.poll() is not None:
                raise RuntimeError(f"{name} exited with {process.returncode}")
            return descriptor.exists()
        until(ready, bool, f"{name} runtime pipeline unavailable")
        return process

    def command(name, *arguments):
        out = subprocess.run([cli, "command", *arguments,
                              "--runtime-path", work / f"{name}.app", "--json"],
                             capture_output=True, text=True, timeout=20)
        if out.returncode:
            raise RuntimeError(out.stdout + out.stderr)
        return json.loads(out.stdout)

    def evaluate(name, script):
        return command(name, "script", "eval", "--file", work / f"{script}.cs")["data"]["result"]

    def snapshot(name):
        values = evaluate(name, "snapshot").split("|")
        state = dict(zip(("server", "client", "id", "players", "localPlayers", "count", "item",
                          "holder", "reply", "position"), values))
        state["positions"] = dict(pair.split("=") for pair in values[10].split(";") if pair)
        state["inFlight"] = values[11] == "True"
        return state

    peers = ["server", "a", "b"]
    def observe():
        return dict(zip(peers, pool.map(snapshot, peers)))

    if args.lineage:
        from network_lineage import check_lineage
        check_lineage(work, launch, evaluate, until)
        return

    if args.generations:
        from network_generations import check_generations
        check_generations(work, launch, evaluate, until)
        return

    if args.latency:
        from network_latency import check_latency
        check_latency(work, launch, evaluate, until, args.latency)
        return

    if args.sandbox:
        from network_sandbox import play_sandbox
        play_sandbox(work, launch, evaluate, until, args.sandbox)
        return

    if args.cones:
        from network_cones import check_cones
        check_cones(work, launch, evaluate, until, stop)
        return

    if args.boulder or args.boulder_four or args.clay:
        from network_boulder import check_boulder
        check_boulder(work, launch, evaluate, until, args.boulder_four, args.clay)
        return

    if args.bodun:
        from network_bodun import check_bodun
        check_bodun(work, launch, evaluate, until, args.bodun)
        return

    if args.orchard:
        from network_orchard import check_orchard
        check_orchard(work, launch, evaluate, until)
        return

    if args.mutations:
        from network_mutations import check_mutations
        check_mutations(work, launch, evaluate, until)
        return

    if args.characters or args.player_prop:
        from network_player import check_characters
        check_characters(work, launch, command, evaluate, until, args.player_prop)
        return

    if args.lan_ip:
        from pickup_lan import check_lan
        check_lan(args.lan_ip, work, launch, command, evaluate, snapshot, until)
        return

    if args.profiles:
        from pickup_profiles import check_profiles
        check_profiles(work, launch, command, evaluate, snapshot, observe, until)
        return

    processes = {"server": launch("server", *([] if args.host else ["-pickupServer"]))}
    if args.host:
        (work / "host.cs").write_text("""
var type = System.Type.GetType("Unity.Netcode.NetworkManager, Unity.Netcode.Runtime", true);
return type.GetMethod("StartHost").Invoke(type.GetProperty("Singleton").GetValue(null), null);
""")
        if not evaluate("server", "host"):
            raise RuntimeError("StartHost failed")
    until(lambda: snapshot("server"), lambda s: s["server"] == "True" and s["count"] == "1", "server spawn")
    for name in peers[1:]:
        if args.movement and name == "a":
            from pickup_movement import UpstreamGate, join_through_gate
            gate = cleanup.enter_context(UpstreamGate(7781))
            processes[name] = launch(name)
            join_through_gate(work, evaluate, gate.port)
        else:
            processes[name] = launch(name, "-pickupClient")

    initial = until(observe, lambda ss: all(s["players"] == str(2 + args.host) and s["count"] == "1"
                                            and s["holder"] == FREE for s in ss.values()), "initial replicas")
    print("Initial", initial, flush=True)
    assert initial["server"]["client"] == str(args.host) and initial["server"]["localPlayers"] == str(int(args.host))
    item = initial["server"]["item"]
    floor = initial["server"]["position"]
    clients = peers[1:]
    ids = {p: initial[p]["id"] for p in clients}
    assert ids["a"] != ids["b"]
    assert all(initial[p]["localPlayers"] == "1" and initial[p]["server"] == "False" for p in clients)

    def converged(states, holder):
        return all(s["count"] == "1" and s["item"] == item and s["holder"] == holder for s in states.values())

    def has_pose(states, held):
        poses = {s["position"] for s in states.values()}
        return len(poses) == 1 and (floor not in poses) == held

    assert converged(initial, FREE) and has_pose(initial, False)
    if args.throw:
        from pickup_throw import check_throw
        check_throw(work, command, evaluate, observe, until, initial, converged, free=FREE)
        return
    if args.movement:
        from pickup_movement import check_moving_pickup
        check_moving_pickup(work, gate, command, evaluate, observe, until, initial, converged, FREE)
        return
    server = processes["server"]
    server.send_signal(signal.SIGSTOP)
    try:
        # Keep the authority from resolving the first request before the second has even been sent.
        list(pool.map(lambda p: evaluate(p, "interact"), clients))
        waiting = dict(zip(clients, pool.map(snapshot, clients)))
        assert converged(waiting, FREE) and all(s["reply"] == "None" for s in waiting.values())
    finally:
        server.send_signal(signal.SIGCONT)

    def won_race(ss):
        holder = ss["server"]["holder"]
        return (holder in ids.values() and converged(ss, holder) and has_pose(ss, True)
                and all(ss[p]["reply"] == ("PickedUp" if holder == ids[p] else "AlreadyHeld") for p in clients))

    race = until(observe, won_race, "contested pickup")
    winner, other = sorted(clients, key=lambda p: ids[p] != race["server"]["holder"])
    print("Race", race, flush=True)

    def transition(label, holder):
        ss = until(observe, lambda states: converged(states, holder) and has_pose(states, holder != FREE), label)
        print(label, ss, flush=True)

    evaluate(winner, "interact")
    transition("Release", FREE)
    evaluate(other, "interact")
    transition("Other player picks up", ids[other])
    stop(processes[other])
    peers.remove(other)
    transition("Holder disconnects", FREE)
    evaluate(winner, "interact")
    transition("Survivor picks up", ids[winner])
    if args.host:
        evaluate(winner, "interact")
        transition("Survivor releases", FREE)
        evaluate("server", "interact")
        transition("Host picks up", initial["server"]["id"])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("app", type=Path, help="macOS NetworkPickup.app with Development Runtime Pipeline enabled")
    parser.add_argument("--unity-cli", type=Path, default=Path.home() / ".unity/bin/unity")
    parser.add_argument("--host", action="store_true", help="repeat with a playing host observing two remote clients")
    scenarios = parser.add_mutually_exclusive_group()
    scenarios.add_argument("--movement", action="store_true", help="exercise moving pickup and leaving reach with E in flight")
    scenarios.add_argument("--profiles", action="store_true", help="restart all players and host a fresh world with saved profiles")
    scenarios.add_argument("--throw", action="store_true", help="trace a throw, compare the landing and recover the same item")
    scenarios.add_argument("--lan-ip", help="click the LAN menu and test host-to-client throw at this machine's LAN IPv4")
    scenarios.add_argument("--characters", action="store_true", help="exercise two windowed NetworkPlayer characters and cameras on macOS")
    scenarios.add_argument("--player-prop", action="store_true", help="exercise the authored TestProp, PlayerGrab and PlayerHUD in two windows")
    scenarios.add_argument("--lineage", action="store_true", help="carry a descendant through host loss and new NetworkPlayer runs")
    scenarios.add_argument("--generations", action="store_true", help="check consent and inherited traits at the nest with three local players")
    scenarios.add_argument("--mutations", action="store_true", help="check a shared evolugen and private alleles in headless NetworkPlayer processes")
    scenarios.add_argument("--sandbox", choices=("pair", "plants", "sand", "crew"), help="record cooperative Salt Bay trials or check vegetation and sand with two windows, or run up to four headless peers")
    scenarios.add_argument("--cones", action="store_true", help="knock over shared cones, pick one up remotely and disconnect")
    scenarios.add_argument("--clay", action="store_true", help="push a boulder together across wet clay and coast onto sand")
    scenarios.add_argument("--boulder", action="store_true", help="roll one boulder with a remote partner over delayed localhost links")
    scenarios.add_argument("--boulder-four", action="store_true", help="push in parallel with a host and three delayed clients")
    scenarios.add_argument("--bodun", nargs="?", const="pair", choices=("pair", "rough", "plates", "jump"),
                           help="ring the plate remotely and intercept the rush with the host")
    scenarios.add_argument("--orchard", action="store_true", help="check the nut, shell and crab over a delayed localhost link")
    scenarios.add_argument("--latency", choices=("motion", "interactions", "stop", "group", "gap", "all"),
                           help="run NetworkPlayer clients over a loopback-only delayed link")
    args = parser.parse_args()
    with tempfile.TemporaryDirectory(prefix="pickup-race-") as directory, ExitStack() as cleanup:
        try:
            run(args, Path(directory), cleanup)
        except Exception:
            for log in Path(directory).glob("*.log"):
                print(log.name, log.read_text(errors="replace")[-1500:])
            raise
    print("Playtest recordings complete" if args.sandbox else "PASS")
