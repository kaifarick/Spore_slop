"""Drive the LAN menu and a host-to-client throw using two separate Players."""
import json
from ipaddress import IPv4Address
from math import dist

from pickup_movement import xyz


def check_lan(address, work, launch, command, evaluate, snapshot, until):
    address = str(IPv4Address(address))
    assert not IPv4Address(address).is_loopback, "Use this machine's LAN address"
    host, client = "server", "a"
    launch(host)
    launch(client)

    def script(peer, code):
        (work / "menu.cs").write_text(code)
        return evaluate(peer, "menu")

    def click(peer, name):
        coords = script(peer, f"""
var obj = UnityEngine.GameObject.Find({json.dumps(name)});
var point = UnityEngine.RectTransformUtility.WorldToScreenPoint(null, obj.transform.position);
return point.x + "|" + point.y;
""").split("|")
        command(peer, "runtime", "simulate_pointer", "--x", coords[0], "--y", coords[1], "--action", "click")

    def hud(peer):
        return script(peer, 'var t = UnityEngine.GameObject.Find("Session and item").GetComponent("Text");'
                            'return t.GetType().GetProperty("text").GetValue(t);')

    def type_address(value):
        click(client, "Host IP")
        focused = script(client, 'var f = UnityEngine.GameObject.Find("Host IP").GetComponent("InputField");'
                                 'return f.GetType().GetProperty("isFocused").GetValue(f);')
        assert focused, "IP field did not receive the click"
        entered = script(client, f"""
var f = UnityEngine.GameObject.Find("Host IP").GetComponent("InputField");
var text = f.GetType().GetProperty("text");
text.SetValue(f, "");
foreach (char c in {json.dumps(value)})
    f.GetType().GetMethod("ProcessEvent").Invoke(f, new object[] {{ new UnityEngine.Event {{ type = UnityEngine.EventType.KeyDown, character = c }} }});
return text.GetValue(f);
""")
        assert entered == value, entered

    type_address("999.1.2.3")
    click(client, "Join by IP")
    until(lambda: hud(client), lambda msg: "Введите IPv4" in msg, "invalid address feedback")
    type_address(address)
    click(client, "Join by IP")
    until(lambda: hud(client), lambda msg: "Не удалось подключиться" in msg, "unreachable host feedback")
    click(host, "Create run")
    host_hud = until(lambda: hud(host), lambda msg: address in msg and "Player 0" in msg, "advertised LAN IP")
    print("Host HUD", host_hud, flush=True)
    click(client, "Join by IP")

    def both():
        return [snapshot(peer) for peer in (host, client)]

    ready = until(both, lambda states: all(s["players"] == "2" and s["count"] == "1" for s in states), "LAN join")
    item, first, second = ready[0]["item"], ready[0]["id"], ready[1]["id"]
    assert ready[0]["server"] == "True" and ready[1]["server"] == "False" and first != second

    def press(peer, key):
        command(peer, "runtime", "simulate_key", "--key", key, "--action", "press")

    def held(states, holder):
        return all(s["count"] == "1" and s["item"] == item and s["holder"] == holder for s in states)

    press(host, "E")
    until(both, lambda ss: held(ss, first), "host holds item")
    press(host, "Enter")
    pad = xyz(ready[0]["position"])
    landing = until(both, lambda ss: held(ss, str(2**64 - 1)) and all(not s["inFlight"] for s in ss)
                    and abs(xyz(ss[0]["position"])[1] - pad[1]) < 0.03 and dist(xyz(ss[0]["position"]), pad) > 1
                    and dist(xyz(ss[0]["position"]), xyz(ss[1]["position"])) < 0.02, "shared landing")
    press(client, "E")
    until(both, lambda ss: held(ss, second), "client picks up landed item")
    print("Landing", [s["position"] for s in landing], "item", item, "holder", second, flush=True)
    script(host, 'UnityEngine.Application.Quit(); return true;')
    until(lambda: hud(client), lambda msg: "Забег завершён" in msg, "host exit", timeout=60)
    click(client, "Create run")
    until(lambda: snapshot(client), lambda s: s["server"] == "True" and s["players"] == "1" and
          s["position"] == ready[0]["position"], "fresh host after disconnect")
