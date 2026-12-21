"""Cross-process test of the authored Player and each window's independent camera."""
from concurrent.futures import ThreadPoolExecutor
from math import dist
import json
import subprocess
import time

from pickup_movement import xyz


SNAPSHOT = """
var netType = System.Type.GetType("Unity.Netcode.NetworkManager, Unity.Netcode.Runtime", true);
var net = netType.GetProperty("Singleton").GetValue(null);
var cmType = System.Type.GetType("Unity.Cinemachine.CinemachineCamera, Unity.Cinemachine", true);
var rig = UnityEngine.Object.FindFirstObjectByType(cmType);
var follow = (UnityEngine.Transform)cmType.GetProperty("Follow").GetValue(rig);
var nt = System.Type.GetType("SporeSlop.NetworkPlay.NetworkPlayerController, Assembly-CSharp", true);
var players = new System.Collections.Generic.List<string>();
foreach (var obj in UnityEngine.Object.FindObjectsByType(nt, UnityEngine.FindObjectsSortMode.None))
{
    var t = ((UnityEngine.Component)obj).transform;
    var animator = t.GetComponentInChildren<UnityEngine.Animator>();
    var clips = animator.GetCurrentAnimatorClipInfo(0);
    var authored = animator.runtimeAnimatorController.animationClips;
    float Weight(int index) => clips.Where(c => c.clip == authored[index]).Sum(c => c.weight);
    var eye = UnityEngine.Camera.main;
    var screen = eye.WorldToViewportPoint(t.position);
    players.Add(string.Join(";", nt.GetProperty("OwnerClientId").GetValue(obj), t.position.ToString("F3"),
        t.Find("Visual").eulerAngles.y, animator.GetFloat("Speed"), Weight(1), Weight(2),
        ((UnityEngine.Behaviour)t.GetComponent("LocalPlayerInput")).enabled,
        t.GetComponent<UnityEngine.CharacterController>().enabled, follow == t.Find("CameraTarget"),
        screen.x > 0 && screen.x < 1 && screen.y > 0 && screen.y < 1 && screen.z > 0));
}
return string.Join("|", UnityEngine.Application.isFocused, netType.GetProperty("LocalClientId").GetValue(net),
    UnityEngine.Camera.main.transform.eulerAngles.y, string.Join("~",players));
"""

LOOK = """
var input = System.Type.GetType("UnityEngine.InputSystem.InputSystem, Unity.InputSystem", true);
var mouseType = System.Type.GetType("UnityEngine.InputSystem.Mouse, Unity.InputSystem", true);
var mouse = mouseType.GetProperty("current").GetValue(null);
var delta = mouseType.GetProperty("delta").GetValue(mouse);
var queue = input.GetMethods().Single(m => m.Name == "QueueDeltaStateEvent").MakeGenericMethod(typeof(UnityEngine.Vector2));
queue.Invoke(null, new object[]{delta,new UnityEngine.Vector2(220,0),-1.0});
return true;
"""


def angle(a, b):
    return abs((a - b + 180) % 360 - 180)


def check_characters(work, launch, command, evaluate, until, player_prop=False):
    peers = ("host", "guest")
    (work / "characters.cs").write_text(SNAPSHOT)
    (work / "look.cs").write_text(LOOK)
    (work / "focus.cs").write_text("return UnityEngine.Application.isFocused;")

    def snapshot(peer):
        focus, local, yaw, rows = evaluate(peer, "characters").split("|")
        players = {}
        for row in filter(None, rows.split("~")):
            actor, pos, facing, speed, walk, run, inp, motor, camera, visible = row.split(";")
            players[actor] = dict(pos=xyz(pos), facing=float(facing), speed=float(speed), walk=float(walk), run=float(run),
                                  input=inp == "True", motor=motor == "True", follow=camera == "True", visible=visible == "True")
        return dict(focus=focus, local=local, yaw=float(yaw), players=players)

    def focus(peer):
        pid = processes[peer].pid
        activate = f'ObjC.import("AppKit"); $.NSRunningApplication.runningApplicationWithProcessIdentifier({pid}).activateWithOptions(3)'
        def activate_window():
            subprocess.run(["osascript", "-l", "JavaScript", "-e", activate], check=True, stdout=subprocess.DEVNULL)
            return evaluate(peer, "focus")

        until(activate_window, bool, f"focus {peer}")
        time.sleep(0.35)

    def key(peer, name, action="press"):
        command(peer, "runtime", "simulate_key", "--key", name, "--action", action)

    def click(peer, name):
        (work / "button.cs").write_text(f'var r=UnityEngine.GameObject.Find("{name}").transform;'
                                         'var p=UnityEngine.RectTransformUtility.WorldToScreenPoint(null,r.position);return p.x+"|"+p.y;')
        x, y = evaluate(peer, "button").split("|")
        command(peer, "runtime", "simulate_pointer", "--x", x, "--y", y, "--action", "click")

    processes = {}
    processes["host"] = launch("host")
    focus("host")
    click("host", "Create run")
    until(lambda: snapshot("host"), lambda s: len(s["players"]) == 1, "playing host")
    if player_prop:
        from network_player_prop import press, check_prop
        # Isolate hand placement and late join from the trip to the far bank.
        (work / "prop_setup.cs").write_text("""
var body=UnityEngine.GameObject.Find("NetworkTestProp(Clone)").GetComponent<UnityEngine.Rigidbody>();
body.position=new UnityEngine.Vector3(-.84f,.55f,0f);
body.WakeUp();
return true;
""")
        evaluate("host", "prop_setup")
        press(work, evaluate, "host", "E")
    processes["guest"] = launch("guest")
    focus("guest")
    click("guest", "Join by IP")
    if player_prop:
        check_prop(work, processes, evaluate, until, focus, click)
        return
    with ThreadPoolExecutor(max_workers=2) as pool:
        def observe():
            return dict(zip(peers, pool.map(snapshot, peers)))

        initial = until(observe, lambda pair: all(len(s["players"]) == 2 and all(p["visible"] for p in s["players"].values())
                                                  for s in pair.values()), "both characters in initial view")
        for peer, state in initial.items():
            for actor, player in state["players"].items():
                assert player["input"] == player["follow"] == (actor == state["local"]), state
                assert player["motor"] == (peer == "host"), state
        print("Initial", initial, flush=True)

        # Sample inside each Player so a short jump cannot fall between CLI snapshots.
        jumper = initial["guest"]["local"]
        for peer in peers:
            path = work / (peer + ".jump")
            (work / "jump.cs").write_text("""
var type = System.Type.GetType("SporeSlop.NetworkPlay.NetworkPlayerController, Assembly-CSharp", true);
var actor = (UnityEngine.MonoBehaviour)UnityEngine.Object.FindObjectsByType(type, UnityEngine.FindObjectsSortMode.None)
    .Single(o => type.GetProperty("OwnerClientId").GetValue(o).ToString() == OWNER);
System.Collections.IEnumerator Record() {
    float start = actor.transform.position.y, peak = 0, end = UnityEngine.Time.realtimeSinceStartup + 10;
    while (UnityEngine.Time.realtimeSinceStartup < end) {
        float rise = actor.transform.position.y - start;
        peak = UnityEngine.Mathf.Max(peak, rise);
        if (peak > .5f && rise < .08f) break;
        yield return null;
    }
    System.IO.File.WriteAllText(OUTPUT, peak.ToString(System.Globalization.CultureInfo.InvariantCulture));
}
actor.StartCoroutine(Record());
return true;
""".replace("OWNER", json.dumps(jumper)).replace("OUTPUT", json.dumps(str(path))))
            evaluate(peer, "jump")
        # Queue a hardware-style key down for the next game update. InputAction edge detection
        # is frame-based, whereas simulate_key("press") flushes both edges inside the CLI call.
        (work / "space.cs").write_text("""
var input = System.Type.GetType("UnityEngine.InputSystem.InputSystem, Unity.InputSystem", true);
var keyboard = System.Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem", true).GetProperty("current").GetValue(null);
var stateType = System.Type.GetType("UnityEngine.InputSystem.LowLevel.KeyboardState, Unity.InputSystem", true);
var keyType = System.Type.GetType("UnityEngine.InputSystem.Key, Unity.InputSystem", true);
var keys = System.Array.CreateInstance(keyType, 1);
keys.SetValue(System.Enum.Parse(keyType, "Space"), 0);
var state = System.Activator.CreateInstance(stateType, new object[]{keys});
input.GetMethods().Single(m => m.Name == "QueueStateEvent" && m.IsGenericMethod).MakeGenericMethod(stateType)
    .Invoke(null, new object[]{keyboard,state,-1.0});
return true;
""")
        evaluate("guest", "space")
        key("guest", "Space", "up")
        peaks = []
        for peer in peers:
            path = work / (peer + ".jump")
            until(path.is_file, bool, f"{peer} observes jump")
            peaks.append(float(path.read_text()))
        assert min(peaks) > 0.5 and abs(peaks[0] - peaks[1]) < 0.25, peaks
        print("Guest jump height on both peers", peaks, flush=True)

        # Full directional input blends Walking (1) and Run (2) at 4 m/s.
        for peer, other in (("guest", "host"), ("host", "guest")):
            focus(peer)
            before = observe()
            evaluate(peer, "look")
            looked = until(observe, lambda views: angle(views[peer]["yaw"], before[peer]["yaw"]) > 8, "owner mouse look")
            assert angle(looked[other]["yaw"], before[other]["yaw"]) < 1, looked
            owner, bystander = before[peer]["local"], before[other]["local"]
            key(peer, "A", "down")
            try:
                moving = until(observe, lambda views: all(
                    dist(s["players"][owner]["pos"], before[n]["players"][owner]["pos"]) > 0.55 and
                    angle(s["players"][owner]["facing"], before[n]["players"][owner]["facing"]) > 18 and
                    s["players"][owner]["speed"] > 3.6 and s["players"][owner]["walk"] > 0.3 and
                    s["players"][owner]["run"] > 0.45
                    for n,s in views.items()), "turn and jog blend on both peers", timeout=5)
            finally:
                key(peer, "A", "up")
            stopped = until(observe, lambda views: all(s["players"][owner]["speed"] < 0.05 for s in views.values())
                            and dist(views[peer]["players"][owner]["pos"], views[other]["players"][owner]["pos"]) < 0.05
                            and angle(views[peer]["players"][owner]["facing"], views[other]["players"][owner]["facing"]) < 2,
                            "replicas at rest")
            for n in peers:
                assert dist(stopped[n]["players"][bystander]["pos"], before[n]["players"][bystander]["pos"]) < 0.05
            print(peer, "camera", before[peer]["yaw"], looked[peer]["yaw"], "walk",
                  [(s["players"][owner]["walk"], s["players"][owner]["run"]) for s in moving.values()], "stopped",
                  [s["players"][owner]["pos"] for s in stopped.values()], flush=True)

        # Release the pointer to switch windows, then recapture and sprint with the owner's controls.
        (work / "cursor.cs").write_text("return UnityEngine.Cursor.lockState.ToString();")
        key("host", "Escape")
        until(lambda: evaluate("host", "cursor"), lambda mode: mode == "None", "released pointer")
        before = observe()
        actor = before["host"]["local"]
        key("host", "D", "down")
        try:
            time.sleep(0.35)
            assert all(dist(s["players"][actor]["pos"], before[n]["players"][actor]["pos"]) < 0.05
                       for n,s in observe().items())
        finally:
            key("host", "D", "up")
        command("host", "runtime", "simulate_pointer", "--x", "400", "--y", "260", "--action", "click")
        until(lambda: evaluate("host", "cursor"), lambda mode: mode == "Locked", "recaptured pointer")
        key("host", "LeftShift", "down")
        key("host", "S", "down")
        try:
            until(observe, lambda pair: all(s["players"][actor]["speed"] > 5 and s["players"][actor]["run"] > 0.95
                                            for s in pair.values()), "both peers see the run clip")
            (work / "stamina_bar.cs").write_text('return ((UnityEngine.RectTransform)UnityEngine.GameObject.Find("PlayerHUD")'
                                                 '.transform.Find("Stamina/Track/Fill")).anchorMax.x;')
            assert float(evaluate("host", "stamina_bar")) < .99
            assert float(evaluate("guest", "stamina_bar")) > .99
            focus("guest")
            until(observe, lambda pair: all(s["players"][actor]["speed"] < 0.05 for s in pair.values()),
                  "focus loss stops the old window's movement")
        finally:
            key("host", "S", "up")
            key("host", "LeftShift", "up")

        (work / "end.cs").write_text('var t=System.Type.GetType("Unity.Netcode.NetworkManager, Unity.Netcode.Runtime",true);'
                                      't.GetMethod("Shutdown").Invoke(t.GetProperty("Singleton").GetValue(null),new object[]{false});return true;')
        evaluate("host", "end")
        until(lambda: snapshot("guest"), lambda s: not s["players"], "despawn on host exit")
        (work / "hud_owner.cs").write_text("""
var hud=UnityEngine.GameObject.Find("PlayerHUD");
if (hud==null) return "hidden";
var view=hud.GetComponent("PlayerVitalsHUD");
var vitals=(UnityEngine.Component)view.GetType().GetProperty("Vitals").GetValue(view);
var actor=vitals.GetComponent("NetworkPlayerController");
return actor.GetType().GetProperty("IsLocalPlayer").GetValue(actor).ToString();
""")
        assert evaluate("guest", "hud_owner") == "hidden"
        focus("guest")
        click("guest", "Create run")
        until(lambda: snapshot("guest"), lambda s: len(s["players"]) == 1 and s["players"][s["local"]]["follow"],
              "camera binds again in fresh run")
        assert evaluate("guest", "hud_owner") == "True"
