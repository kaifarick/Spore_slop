"""Observe the live item in each Player throughout one normal-speed throw."""
import json
from concurrent.futures import ThreadPoolExecutor
from math import dist

from pickup_movement import xyz


WATCH = """
var type = System.Type.GetType("SporeSlop.NetworkPickup.NetworkPickupItem, Assembly-CSharp", true);
var item = (UnityEngine.MonoBehaviour)UnityEngine.Object.FindFirstObjectByType(type);
var flight = type.GetProperty("InFlight");
var body = item.GetComponent<UnityEngine.Rigidbody>();
System.Collections.IEnumerator Record()
{
    var origin = item.transform.position;
    int samples = 0;
    float peak = origin.y;
    float travel = 0;
    bool dynamicBody = false;
    float deadline = UnityEngine.Time.realtimeSinceStartup + 20;
    while (UnityEngine.Time.realtimeSinceStartup < deadline)
    {
        if ((bool)flight.GetValue(item))
        {
            samples++;
            ON_FIRST_SAMPLE
            var pos = item.transform.position;
            peak = UnityEngine.Mathf.Max(peak, pos.y);
            travel = UnityEngine.Mathf.Max(travel, UnityEngine.Mathf.Abs(pos.x - origin.x));
            dynamicBody |= !body.isKinematic;
        }
        else if (samples > 0) break;
        yield return null;
    }
    var fmt = System.Globalization.CultureInfo.InvariantCulture;
    System.IO.File.WriteAllText(OUTPUT_PATH, string.Join("|", samples, peak.ToString("F4", fmt),
                                travel.ToString("F4", fmt), dynamicBody));
}
item.StartCoroutine(Record());
return true;
"""


def check_throw(work, command, evaluate, observe, until, initial, converged, free):
    a, b = initial["a"]["id"], initial["b"]["id"]
    pad = xyz(initial["server"]["position"])
    direction = 1 if xyz(initial["server"]["positions"][a])[0] < pad[0] else -1
    toward = "D" if direction == 1 else "A"
    away = "A" if direction == 1 else "D"

    def key(peer, name, action="press"):
        command(peer, "runtime", "simulate_key", "--key", name, "--action", action)

    def walk_to_edge(name, sign):
        key("b", name, "down")
        until(observe, lambda ss: all(xyz(s["positions"][b])[0] * sign >= 3.55 for s in ss.values()),
              "B walks to the platform edge")
        key("b", name, "up")

    def held_in_hand(states, peer):
        holder = states[peer]["id"]
        hand = xyz(states["server"]["position"])
        return (converged(states, holder) and states[peer]["reply"] == "PickedUp"
                and abs(hand[1] - xyz(states["server"]["positions"][holder])[1] - 1) < 0.02
                and all(dist(hand, xyz(s["position"])) < 0.02 for s in states.values()))

    key("a", "E")
    held = until(observe, lambda ss: held_in_hand(ss, "a"), "A holds item in hand on every peer")
    key("b", "Enter")
    until(observe, lambda ss: converged(ss, a) and ss["b"]["reply"] == "NotHolder", "non-holder throw denied")
    walk_to_edge(away, -direction)

    def arm(peer):
        script = "watch-" + peer
        path = work / (peer + ".flight")
        # A request from B during flight must leave ownership with nobody.
        intercept = """
            if (samples == 1) {
                var controls = System.Type.GetType("SporeSlop.NetworkPickup.PickupControls, Assembly-CSharp", true);
                controls.GetMethod("Interact").Invoke(UnityEngine.Object.FindFirstObjectByType(controls), null);
            }""" if peer == "b" else ""
        (work / (script + ".cs")).write_text(WATCH.replace("OUTPUT_PATH", json.dumps(str(path)))
                                             .replace("ON_FIRST_SAMPLE", intercept))
        return evaluate(peer, script)

    with ThreadPoolExecutor(max_workers=3) as pool:
        armed = list(pool.map(arm, initial))
        assert all(armed), armed
    key("a", "Enter")
    until(lambda: [work / (p + ".flight") for p in initial], lambda paths: all(p.is_file() for p in paths),
          "all peers saw the flight")
    for p in initial:
        count, peak, travel, dynamic = (work / (p + ".flight")).read_text().split("|")
        assert int(count) >= 2 and float(peak) > xyz(held[p]["position"])[1] + 0.05, (p, count, peak)
        assert float(travel) > 0.5 and (dynamic == "True") == (p == "server"), (p, travel, dynamic)
        print(f"{p}: peak {peak} m, horizontal travel {travel} m, dynamic body {dynamic}", flush=True)

    def landed(ss):
        pos = xyz(ss["server"]["position"])
        return (converged(ss, free) and ss["a"]["reply"] == "Thrown" and abs(pos[1] - pad[1]) < 0.03
                and (pos[0] - pad[0]) * direction > 1
                and all(not s["inFlight"] and dist(pos, xyz(s["position"])) < 0.02 for s in ss.values()))

    landing = until(observe, lambda ss: landed(ss) and ss["b"]["reply"] == "StillMoving",
                    "landing replicas after mid-flight pickup denied")
    at_rest = xyz(landing["server"]["position"])
    print("Landing of item", landing["server"]["item"], {p: s["position"] for p, s in landing.items()}, flush=True)
    key("b", "E")
    until(observe, lambda ss: landed(ss) and ss["b"]["reply"] == "OutOfReach", "distant pickup denied")
    walk_to_edge(toward, direction)
    ready = observe()
    assert landed(ready) and all(dist(xyz(s["position"]), at_rest) < 0.02 for s in ready.values())
    assert all(dist(xyz(s["positions"][b]), pad) > 2 and dist(xyz(s["positions"][b]), at_rest) < 2
               for s in ready.values()), ready
    key("b", "E")
    pickup = until(observe, lambda ss: held_in_hand(ss, "b"), "B holds the landed item in hand on every peer")
    print("After pickup", {p: (s["item"], s["holder"]) for p, s in pickup.items()}, flush=True)

    # B is facing out of the arena. An off-platform throw must leave the same object available.
    key("b", "Enter")
    until(observe, lambda ss: converged(ss, free) and ss["b"]["reply"] == "Thrown"
          and all(not s["inFlight"] and dist(xyz(s["position"]), pad) < 0.02 for s in ss.values()),
          "off-platform recovery")
