"""Drive NetworkPlayer actions in a playing host and a late-joining guest."""
from concurrent.futures import ThreadPoolExecutor
from math import dist
import json
import signal
import time

from pickup_contention import FREE, stop
from pickup_movement import xyz

KEYBOARD = """
var input = System.Type.GetType("UnityEngine.InputSystem.InputSystem, Unity.InputSystem", true);
var keyboard = System.Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem", true).GetProperty("current").GetValue(null);
var state = System.Type.GetType("UnityEngine.InputSystem.LowLevel.KeyboardState, Unity.InputSystem", true);
var keyType = System.Type.GetType("UnityEngine.InputSystem.Key, Unity.InputSystem", true);
var send = input.GetMethods().Single(m => m.Name=="QueueStateEvent" && m.IsGenericMethod).MakeGenericMethod(state);
void Keys(params string[] names) {
    var keys=System.Array.CreateInstance(keyType,names.Length);
    for (int i=0;i<names.Length;i++) keys.SetValue(System.Enum.Parse(keyType,names[i]),i);
    send.Invoke(null,new object[]{keyboard,System.Activator.CreateInstance(state,new object[]{keys}),-1.0});
}
"""

PROP = """
var type=System.Type.GetType("SporeSlop.NetworkPlay.NetworkGrabbable, Assembly-CSharp",true);
var forageType=System.Type.GetType("SporeSlop.NetworkPlay.NetworkForage, Assembly-CSharp",true);
var forage=UnityEngine.Object.FindFirstObjectByType(forageType);
var item=forage==null ? null : (UnityEngine.Component)forageType.GetProperty("Target").GetValue(forage);
if (item==null) return "no fruit";
var hud=UnityEngine.GameObject.Find("PlayerHUD");
if (hud==null) return "no HUD";
var vitals=(UnityEngine.Component)hud.GetComponent("PlayerVitalsHUD").GetType().GetProperty("Vitals").GetValue(hud.GetComponent("PlayerVitalsHUD"));
var actor=vitals.GetComponent("NetworkPlayerController");
var motor=vitals.GetComponent("PlayerMovement");
var bars=new[]{"Stamina","Satiety","Health"}.Select(n=>((UnityEngine.RectTransform)hud.transform.Find(n+"/Track/Fill")).anchorMax.x);
var holdingPlayers=UnityEngine.Object.FindObjectsByType(actor.GetType(),UnityEngine.FindObjectsSortMode.None).Cast<UnityEngine.Component>()
    .Where(p=>p.GetComponentInChildren<UnityEngine.Animator>().GetBool("IsHolding"))
    .ToArray();
var holdings=holdingPlayers.Select(p=>actor.GetType().GetProperty("OwnerClientId").GetValue(p).ToString());
float handError=holdingPlayers.Length==1 ? UnityEngine.Vector3.Distance(item.transform.position,
    holdingPlayers[0].GetComponentsInChildren<UnityEngine.Transform>().Single(t=>t.name=="HoldPoint").position) : -1;
float wristError=-1;
if (holdingPlayers.Length==1) {
    var rig=holdingPlayers[0].GetComponentInChildren<UnityEngine.Animator>();
    var mesh=item.GetComponentInChildren<UnityEngine.MeshRenderer>().transform;
    float Gap(UnityEngine.HumanBodyBones bone, float side) {
        var wrist=rig.GetBoneTransform(bone).position;
        var offset=UnityEngine.Quaternion.Inverse(mesh.rotation)*(wrist-mesh.position);
        return UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(offset.x-side*.30f),
            UnityEngine.Mathf.Abs(offset.y)-.30f,UnityEngine.Mathf.Abs(offset.z)-.30f);
    }
    wristError=UnityEngine.Mathf.Max(Gap(UnityEngine.HumanBodyBones.LeftHand,-1),Gap(UnityEngine.HumanBodyBones.RightHand,1));
}

var eyes=UnityEngine.Camera.main.WorldToViewportPoint(item.transform.position);
return string.Join("|",type.GetProperty("NetworkObjectId").GetValue(item),type.GetProperty("HolderClientId").GetValue(item),
    item.transform.position.ToString("F3"),item.GetComponent<UnityEngine.Rigidbody>().isKinematic,
    item.GetComponent<UnityEngine.Collider>().enabled,item.GetComponent<UnityEngine.Rigidbody>().IsSleeping(),
    actor.GetType().GetProperty("OwnerClientId").GetValue(actor),actor.GetType().GetProperty("IsLocalPlayer").GetValue(actor),
    string.Join(",",bars),string.Join(",",holdings),vitals.transform.position.ToString("F3"),
    eyes.z>0 && eyes.x>0 && eyes.x<1 && eyes.y>0 && eyes.y<1,
    item.transform.parent==null ? "root" : item.transform.parent.name, hud.transform.Find("CheatPanel").gameObject.activeSelf,handError,wristError);
"""

# Walk with WASD. Back away first to give the character space to turn toward the box.
WALK = """
var prop=UnityEngine.GameObject.Find("NetworkTestProp(Clone)").transform;
var hud=UnityEngine.GameObject.Find("PlayerHUD").GetComponent("PlayerVitalsHUD");
var actor=((UnityEngine.Component)hud.GetType().GetProperty("Vitals").GetValue(hud)).transform;
var time=UnityEngine.Time.realtimeSinceStartup;
System.Collections.IEnumerator Walk() {
    bool approach=false;
    while (UnityEngine.Time.realtimeSinceStartup-time<6) {
        var offset=prop.position-actor.position;
        offset.y=0;
        if (offset.magnitude>1.45f) approach=true;
        if (approach && offset.magnitude<.71f) break;
        var local=UnityEngine.Quaternion.Euler(0,-UnityEngine.Camera.main.transform.eulerAngles.y,0)*offset.normalized;
        if (!approach) local=-local;
        var keys=new System.Collections.Generic.List<string>();
        if (UnityEngine.Mathf.Abs(local.x) > .38f) keys.Add(local.x>0?"D":"A");
        if (UnityEngine.Mathf.Abs(local.z) > .38f) keys.Add(local.z>0?"W":"S");
        Keys(keys.ToArray());
        yield return null;
    }
    Keys();
    System.IO.File.WriteAllText(OUTPUT,"done");
}
((UnityEngine.MonoBehaviour)hud).StartCoroutine(Walk());return true;
"""


def press(work, evaluate, peer, key):
    script = work / "prop_key.cs"
    for keys in (json.dumps(key), ""):
        script.write_text(KEYBOARD + f"Keys({keys});return true;")
        evaluate(peer, "prop_key")


def check_prop(work, processes, evaluate, until, focus, click):
    peers = ("host", "guest")
    (work / "prop.cs").write_text(PROP)

    def read(peer):
        values = evaluate(peer, "prop").split("|")
        if len(values) == 1:
            return dict(status=values[0])
        item, holder, pos, kinematic, collider, sleeping, owner, local, bars, held, player, visible, parent, panel, hand_error, wrist_error = values
        return dict(item=item, holder=holder, pos=xyz(pos), kinematic=kinematic == "True", collider=collider == "True",
                    sleeping=sleeping == "True", owner=owner, local=local == "True", bars=list(map(float, bars.split(","))),
                    held=held, player=xyz(player), visible=visible == "True", parent=parent, panel=panel == "True",
                    hand_error=float(hand_error), wrist_error=float(wrist_error))

    def walk(peer):
        focus(peer)
        done = work / (peer + ".arrived")
        done.unlink(missing_ok=True)
        (work / "walk_prop.cs").write_text(KEYBOARD + WALK.replace("OUTPUT", json.dumps(str(done))))
        evaluate(peer, "walk_prop")
        until(done.exists, bool, f"{peer} walks to the prop")
        time.sleep(.25)

    with ThreadPoolExecutor(max_workers=2) as pool:
        def both():
            return dict(zip(peers, pool.map(read, peers)))

        def converge(holder):
            expected_anim = "" if holder == FREE else holder
            states = until(both, lambda states: all(s.get("holder") == holder and s["held"] == expected_anim and
                           s["collider"] == (holder == FREE) and (holder == FREE or 0 <= s["wrist_error"] < .08)
                           for s in states.values()), f"replicas agree on holder {holder} and wrist placement")
            assert states["host"]["item"] == states["guest"]["item"]
            return states

        held = converge("0")
        assert all(s["local"] for s in held.values()) and held["guest"]["owner"] != held["host"]["owner"], held
        assert held["host"]["parent"] == "root" and held["guest"]["kinematic"] and held["guest"]["visible"], held
        assert all(s["hand_error"] < .05 for s in held.values()), held
        print("Late join while held", held, flush=True)
        item_id = held["host"]["item"]
        guest_id = held["guest"]["owner"]

        # The sender reacts to the other player's raised hands in its own window.
        # A CLI round trip between the two button presses can outlast the catch window.
        (work / "pass.cs").write_text("""
var type = System.Type.GetType("SporeSlop.NetworkPlay.NetworkPlayerController, Assembly-CSharp", true);
var actors = UnityEngine.Object.FindObjectsByType(type, UnityEngine.FindObjectsSortMode.None)
    .Cast<UnityEngine.MonoBehaviour>().ToArray();
var sender = actors.Single(a => (bool)type.GetProperty("IsLocalPlayer").GetValue(a));
var receiver = actors.Single(a => a != sender).GetComponentInChildren<UnityEngine.Animator>();
var toss = type.GetMethod("GrabRpc", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
System.Collections.IEnumerator Pass() {
    float deadline = UnityEngine.Time.realtimeSinceStartup + 8;
    while (!receiver.GetBool("IsHolding")) {
        if (UnityEngine.Time.realtimeSinceStartup >= deadline) yield break;
        yield return null;
    }
    toss.Invoke(sender, new object[] { true });
}
sender.StartCoroutine(Pass());
return true;
""")
        for sender, receiver, expected in [("host", "guest", guest_id), ("guest", "host", "0")]:
            focus(receiver)
            evaluate(sender, "pass")
            press(work, evaluate, receiver, "E")
            caught = converge(expected)
            assert all(s["item"] == item_id and s["kinematic"] for s in caught.values()), caught
            print("Caught pass", sender, receiver, item_id, flush=True)

        focus("guest")
        press(work, evaluate, "guest", "Enter")
        converge("0")
        press(work, evaluate, "guest", "F2")
        until(lambda: read("guest"), lambda s: s["panel"], "guest opens F2")
        before = both()
        click("guest", "SubtractSatiety")
        after = until(both, lambda s: s["guest"]["bars"][1] < before["guest"]["bars"][1] - .20, "guest satiety falls")
        assert abs(after["host"]["bars"][1]-before["host"]["bars"][1]) < .10, (before, after)
        click("guest", "AddSatiety")
        until(both, lambda s: s["guest"]["bars"][1] > after["guest"]["bars"][1] + .17, "guest satiety recovers")
        press(work, evaluate, "guest", "F2")
        print("Independent HUD satiety", [before[p]["bars"] for p in peers], [after[p]["bars"] for p in peers], flush=True)

        focus("host")
        press(work, evaluate, "host", "E")
        converge(FREE)
        until(lambda: read("host"), lambda s: s["sleeping"], "normal drop settles")
        walk("host")
        press(work, evaluate, "host", "E")
        held = converge("0")

        for peer in peers:
            (work / "trace_prop.cs").write_text("""
var prop=UnityEngine.GameObject.Find("NetworkTestProp(Clone)").transform;
var data=new System.Collections.Generic.List<string>();
System.Collections.IEnumerator Sample(){
 float end=UnityEngine.Time.realtimeSinceStartup+4;
 while (UnityEngine.Time.realtimeSinceStartup<end) {
    data.Add(prop.position.ToString("F3"));
    yield return null;
 }
 System.IO.File.WriteAllLines(OUTPUT,data);
}
((UnityEngine.MonoBehaviour)prop.GetComponent("NetworkGrabbable")).StartCoroutine(Sample());return true;
""".replace("OUTPUT", json.dumps(str(work / (peer + ".flight")))))
            evaluate(peer, "trace_prop")
        press(work, evaluate, "host", "Enter")
        converge(FREE)
        landing = until(both, lambda s: s["host"]["sleeping"] and dist(s["host"]["pos"], s["guest"]["pos"]) < .05,
                        "shared landing")
        for peer in peers:
            path = work / (peer + ".flight")
            until(path.exists, bool, "flight samples")
            samples = [xyz(s) for s in path.read_text().splitlines()]
            assert dist(held[peer]["pos"], landing[peer]["pos"]) > 1 and len(set(samples)) > 5, (held,landing)
            assert any(dist(p, landing[peer]["pos"]) > .3 and dist(p, held[peer]["pos"]) > .3 for p in samples)
        print("Throw and landing", {p: landing[p]["pos"] for p in peers}, flush=True)

        walk("guest")
        press(work, evaluate, "guest", "E")
        guest_holds = converge(guest_id)
        assert guest_holds["host"]["item"] == item_id
        press(work, evaluate, "guest", "E")
        converge(FREE)
        until(lambda: read("host"), lambda s: s["sleeping"], "guest drop settles")
        walk("host")
        (work / "contenders.cs").write_text("""
var prop=UnityEngine.GameObject.Find("NetworkTestProp(Clone)").transform;
var t=System.Type.GetType("SporeSlop.Player.PlayerInteraction, Assembly-CSharp",true);
return UnityEngine.Object.FindObjectsByType(t,UnityEngine.FindObjectsSortMode.None)
    .Count(obj=>(UnityEngine.Transform)t.GetProperty("CurrentTarget").GetValue(obj)==prop);
""")
        until(lambda: evaluate("host", "contenders"), lambda n: n == 2, "both players face the same reachable prop")
        # Give the remote RPC a head start on the wire and arm the host RPC for the
        # first resumed frame. Both requests originate while the item is still free.
        invoke = """
var c=UnityEngine.GameObject.Find("PlayerHUD").GetComponent("PlayerVitalsHUD");
var owner=((UnityEngine.Component)c.GetType().GetProperty("Vitals").GetValue(c)).GetComponent("NetworkPlayerController");
void Request(){owner.GetType().GetMethod("GrabRpc", System.Reflection.BindingFlags.NonPublic |
    System.Reflection.BindingFlags.Instance).Invoke(owner,new object[]{false});}
"""
        gate = work / "race.go"
        (work / "race_host.cs").write_text(invoke + """
System.Collections.IEnumerator Wait(){while (!System.IO.File.Exists(FLAG)) yield return null; Request();}
((UnityEngine.MonoBehaviour)owner).StartCoroutine(Wait());return true;
""".replace("FLAG", json.dumps(str(gate))))
        (work / "race_guest.cs").write_text(invoke + "Request();return true;")
        evaluate("host", "race_host")
        processes["host"].send_signal(signal.SIGSTOP)
        try:
            evaluate("guest", "race_guest")
            assert read("guest")["holder"] == FREE
            gate.touch()
        finally:
            processes["host"].send_signal(signal.SIGCONT)
        winner = until(lambda: read("host"), lambda s: s["holder"] != FREE, "exclusive grab")["holder"]
        race = converge(winner)
        assert all(s["item"] == item_id and s["hand_error"] < .05 for s in race.values()), race
        print("Contested pickup", item_id, winner, flush=True)
        if winner == "0":
            press(work, evaluate, "host", "E")
            converge(FREE)
            walk("guest")
            press(work, evaluate, "guest", "E")
            converge(guest_id)
        stop(processes["guest"])
        focus("host")
        dropped = until(lambda: read("host"), lambda s: s["holder"] == FREE and s["sleeping"], "disconnect releases the same prop", timeout=48)
        walk("host")
        press(work, evaluate, "host", "E")
        survivor = until(lambda: read("host"), lambda s: s["holder"] == "0", "host can recover after disconnect")
        assert dropped["item"] == survivor["item"] == item_id
        print("Guest pickup, disconnect and host recovery", item_id, guest_holds["guest"]["pos"], dropped["pos"], flush=True)
