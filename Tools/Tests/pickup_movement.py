"""Loopback transport gate and moving-player checks for pickup_contention.py."""
from collections import deque
from contextlib import AbstractContextManager
from math import dist
import socket
from threading import Event, Thread


class UpstreamGate(AbstractContextManager):
    """Forward a single client; hold only its outgoing datagrams while the server keeps ticking."""

    def __init__(self, server_port):
        self.server = ("127.0.0.1", server_port)
        self.socket = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        self.socket.bind(("127.0.0.1", 0))
        self.port = self.socket.getsockname()[1]
        self.socket.settimeout(0.01)
        self.closed = Event()
        self.stopping = Event()
        self.pending = deque()
        self.thread = Thread(target=self.forward)

    def forward(self):
        client = None
        while not self.stopping.is_set():
            if not self.closed.is_set():
                while self.pending:
                    self.socket.sendto(self.pending.popleft(), self.server)
            try:
                packet, source = self.socket.recvfrom(65535)
            except socket.timeout:
                continue
            if source == self.server:
                if client:
                    self.socket.sendto(packet, client)
            else:
                client = source
                self.pending.append(packet)

    def __enter__(self):
        self.thread.start()
        return self

    def __exit__(self, *exc):
        self.stopping.set()
        self.thread.join()
        self.socket.close()


def join_through_gate(work, evaluate, port):
    # Connect this client to the test relay before starting NGO. The other peer connects directly.
    (work / "join.cs").write_text("""
var type = System.Type.GetType("Unity.Netcode.Transports.UTP.UnityTransport, Unity.Netcode.Runtime", true);
type.GetMethod("SetConnectionData", new[] {typeof(string), typeof(ushort), typeof(string)})
    .Invoke(UnityEngine.Object.FindFirstObjectByType(type), new object[] {"127.0.0.1", (ushort)PORT, null});
var manager = System.Type.GetType("Unity.Netcode.NetworkManager, Unity.Netcode.Runtime", true);
return manager.GetMethod("StartClient").Invoke(manager.GetProperty("Singleton").GetValue(null), null);
""".replace("PORT", str(port)))
    if not evaluate("a", "join"):
        raise RuntimeError("Client failed to start")


def xyz(value):
    return tuple(map(float, value.strip("()").split(",")))


def check_moving_pickup(work, gate, command, evaluate, observe, until, initial, converged, free):
    actor = initial["a"]["id"]
    observer = initial["b"]["id"]
    pad = xyz(initial["server"]["position"])
    (work / "pad.cs").write_text('return UnityEngine.GameObject.Find("Item start").transform.position.ToString("F2");')
    assert pad == xyz(evaluate("server", "pad")), ("item missed its authored spawn", pad)
    start = xyz(initial["server"]["positions"][actor])
    positive_x = start[0] < 0
    across = "D" if positive_x else "A"
    back = "A" if positive_x else "D"

    def key(name, action, peer="a"):
        command(peer, "runtime", "simulate_key", "--key", name, "--action", action)

    def player(state):
        return xyz(state["positions"][actor])

    def distance(state):
        return dist(player(state), pad)

    # Slow the physics clock on the authority so three external process reads fit within the radius.
    (work / "pace.cs").write_text("UnityEngine.Time.timeScale = 0.25f; return true;")
    evaluate("server", "pace")
    key(across, "down")
    moving = until(observe, lambda ss: all(dist(player(s), start) > 0.12 for s in ss.values()), "WASD movement")
    assert all(distance(s) < 2 for s in moving.values()), moving
    gate.closed.set()
    key("E", "down")
    pressed = observe()
    assert converged(pressed, free) and all(distance(s) < 2 for s in pressed.values()), pressed
    key("E", "up")
    outside = until(observe, lambda ss: all(distance(s) > 2.35 for s in ss.values()), "exit while E is in flight")
    assert converged(outside, free) and outside["a"]["reply"] == "None" and gate.pending, outside
    gate.closed.clear()
    denied = until(observe, lambda ss: ss["a"]["reply"] == "OutOfReach", "delayed pickup refusal")
    assert converged(denied, free) and all(xyz(s["position"]) == pad and distance(s) > 2 for s in denied.values()), denied
    print("Delayed E: distance after key-down, before delivery, after refusal (m)",
          {peer: [round(distance(ss[peer]), 3) for ss in (pressed, outside, denied)] for peer in denied}, flush=True)

    key(across, "up")
    key(back, "down")
    entered = until(observe, lambda ss: all(distance(s) < 1.65 for s in ss.values()), "return within reach")
    key("E", "down")
    held = until(observe, lambda ss: converged(ss, actor) and ss["a"]["reply"] == "PickedUp", "pickup while walking")
    key("E", "up")
    carried = until(observe, lambda ss: all(dist(player(s), player(held[p])) > 0.5 for p, s in ss.items()),
                    "carry while moving")
    assert converged(carried, actor)
    for p, s in carried.items():
        assert dist(xyz(s["position"]), xyz(held[p]["position"])) > 0.45, s
        assert abs(dist(player(s), xyz(s["position"])) - dist((0, 0, 0), (0, 1, 0.55))) < 0.03, s
        assert s["positions"][observer] == initial[p]["positions"][observer], s
    print("Moving pickup: item", held["server"]["item"], "holder", actor, "entry distance",
          round(distance(entered["server"]), 3), "carried metres",
          {p: round(dist(xyz(s["position"]), xyz(held[p]["position"])), 3) for p, s in carried.items()}, flush=True)
    key(back, "up")
    key("E", "down")
    until(observe, lambda ss: converged(ss, free) and all(xyz(s["position"]) == pad for s in ss.values()),
          "release after carry")
    key("E", "up")

    # The second client uses the unmodified connection and the normal gameplay clock.
    (work / "pace.cs").write_text("UnityEngine.Time.timeScale = 1f; return true;")
    evaluate("server", "pace")
    other_start = xyz(initial["b"]["positions"][observer])
    if abs(other_start[0]) > abs(other_start[2]):
        toward_pad = "A" if other_start[0] > 0 else "D"
    else:
        toward_pad = "S" if other_start[2] > 0 else "W"
    key(toward_pad, "down", "b")
    key("E", "down", "b")
    normal = until(observe, lambda ss: converged(ss, observer) and ss["b"]["reply"] == "PickedUp"
                   and all(dist(xyz(s["positions"][observer]), other_start) > 0.6 for s in ss.values()),
                   "second client picks up at normal speed")
    key("E", "up", "b")
    key(toward_pad, "up", "b")
    print("Normal speed: item", normal["b"]["item"], "holder", observer, "displacement (m)",
          {p: round(dist(xyz(s["positions"][observer]), other_start), 3) for p, s in normal.items()}, flush=True)
