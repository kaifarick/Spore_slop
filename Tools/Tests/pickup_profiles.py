"""Cross-process First pickup persistence test for the NetworkPickup scene."""


def check_profiles(work, launch, command, evaluate, snapshot, observe, until):
    free = str(2**64 - 1)
    names = ("server", "a", "b")
    (work / "hud.cs").write_text("""
var label = UnityEngine.GameObject.Find("Session and item").GetComponent("Text");
return label.GetType().GetProperty("text").GetValue(label);
""")

    def press(name, key):
        command(name, "runtime", "simulate_key", "--key", key, "--action", "press")

    def check_profiles_on_disk_and_screen(unlocked):
        for name in names:
            expected = name in unlocked
            marker = work / "profiles" / name / "first-pickup.unlock"
            assert marker.is_file() == expected, (name, marker)
            label = "First pickup: " + ("unlocked" if expected else "locked")
            until(lambda: evaluate(name, "hud"), lambda hud: label in hud, f"{name} profile")

    def start_host(name):
        press(name, "H")
        return until(lambda: snapshot(name),
                     lambda s: s["server"] == "True" and s["client"] == "True" and s["count"] == "1",
                     f"{name} playing host")

    def join(name, count):
        press(name, "J")
        until(lambda: snapshot(name), lambda s: s["players"] == str(count) and s["localPlayers"] == "1",
              f"{name} joins")

    def world(holder):
        return until(observe, lambda ss: all(s["players"] == "3" and s["count"] == "1" and s["holder"] == holder
                                             for s in ss.values())
                     and len({s["item"] for s in ss.values()}) == 1, f"shared holder {holder}")

    def check_run_ended(name):
        until(lambda: evaluate(name, "hud"), lambda hud: "Связь с хостом потеряна" in hud,
              f"{name} returns to menu", timeout=60)
        assert snapshot(name)["count"] == "0"

    players = {name: launch(name) for name in names}
    check_profiles_on_disk_and_screen(set())
    pad = start_host("server")["position"]
    join("a", 2)
    join("b", 3)
    initial = world(free)
    press("server", "E")
    world(initial["server"]["id"])
    press("server", "E")
    world(free)
    press("a", "E")
    held = world(initial["a"]["id"])
    assert all(s["position"] != pad for s in held.values())
    press("b", "E")
    until(lambda: snapshot("b"), lambda s: s["reply"] == "AlreadyHeld", "denied pickup")
    check_profiles_on_disk_and_screen({"server", "a"})
    print("Before host loss: original host and A unlocked, B locked; A holds item", held["a"]["item"], flush=True)

    players["server"].kill()
    players["server"].wait(timeout=10)
    for name in ("a", "b"):
        check_run_ended(name)
        players[name].kill()
        players[name].wait(timeout=10)
    # Relaunch each identity with the same local directory and inspect it before networking starts.
    for name in names:
        players[name] = launch(name)
    check_profiles_on_disk_and_screen({"server", "a"})
    only_host = start_host("b")
    assert only_host["players"] == "1" and only_host["holder"] == free and only_host["position"] == pad, only_host
    join("server", 2)
    join("a", 3)
    fresh = world(free)
    assert all(s["position"] == pad and s["reply"] == "None" for s in fresh.values()), fresh
    assert all(fresh[name]["id"] != initial[name]["id"] for name in names)
    check_profiles_on_disk_and_screen({"server", "a"})
    print("After relaunch: original host and A unlocked, new host B locked; one free item at", pad, flush=True)
    press("a", "E")
    world(fresh["a"]["id"])
    check_profiles_on_disk_and_screen({"server", "a"})

    # Also end this run through the host's normal shutdown path.
    (work / "quit.cs").write_text("UnityEngine.Application.Quit(); return true;")
    evaluate("b", "quit")
    assert players["b"].wait(timeout=15) == 0
    check_run_ended("a")
    check_run_ended("server")
