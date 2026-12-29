"""Exercise a roaming collector and a remote player's grip over a delayed link."""
import json
import socket
import time

from network_latency import COMMON, INTERACT, LOCAL, PLACE, SETUP, Link
from pickup_contention import FREE, stop


OBSERVE = COMMON + """
var ct=System.Type.GetType("SporeSlop.NetworkPlay.CollectorCrab, Assembly-CSharp",true);
var crab=(UnityEngine.MonoBehaviour)UnityEngine.Object.FindFirstObjectByType(ct);
var phase=ct.GetProperty("Phase");
var pos=ct.GetProperty("Position");
System.Collections.IEnumerator Record(){
    string last="";
    var deadline=UnityEngine.Time.realtimeSinceStartup+80;
    while(crab && UnityEngine.Time.realtimeSinceStartup<deadline){
        string state=phase.GetValue(crab).ToString();
        if(state!=last){
            var point=(UnityEngine.Vector3)pos.GetValue(crab);
            System.IO.File.AppendAllText(OUTPUT,state+" "+point.ToString("F2")+"\\n");
            last=state;
        }
        yield return null;
    }
}
crab.StartCoroutine(Record());
return true;
"""


PROBE = COMMON + """
var nt=System.Type.GetType("SporeSlop.NetworkPlay.SaltNut, Assembly-CSharp",true);
var ct=System.Type.GetType("SporeSlop.NetworkPlay.CollectorCrab, Assembly-CSharp",true);
var crab=UnityEngine.Object.FindFirstObjectByType(ct);
var nuts=UnityEngine.Object.FindObjectsByType(nt,UnityEngine.FindObjectsSortMode.None)
    .Cast<UnityEngine.Component>().ToArray();
if (actors.Length<2 || nuts.Length<2 || crab==null) return "loading";
var nut=nuts.SingleOrDefault(x=>TARGET);
if (nut==null) return "missing";
var prop=nut.GetComponent("NetworkGrabbable");
var v=nut.transform.position;
bool pile=UnityEngine.Vector3.Distance(v,new UnityEngine.Vector3(18.47f,.65f,4.93f))<.7f;
return string.Join("|",nt.GetProperty("NetworkObjectId").GetValue(nut),
    prop.GetType().GetProperty("HolderClientId").GetValue(prop),
    nt.GetProperty("Ripe").GetValue(nut),nt.GetProperty("IsShell").GetValue(nut),
    nt.GetProperty("InClaws").GetValue(nut),nut.GetComponent<UnityEngine.Collider>().enabled,
    ct.GetProperty("Phase").GetValue(crab),pile);
"""


def check_orchard(work, launch, evaluate, until):
    def call(peer, source):
        (work / "orchard.cs").write_text(source)
        return evaluate(peer, "orchard")

    def connect(peer, port, method):
        process = launch(peer)
        assert call(peer, SETUP.replace("PORT", str(port)).replace("METHOD", method))
        return process

    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
        sock.bind((LOCAL, 0))
        port = sock.getsockname()[1]
    connect("host", port, "StartHost")
    with Link(port) as link:
        link.configure((80, 0, 0))
        guest = connect("guest", link.port, "StartClient")
        query = PROBE.replace("TARGET", "x.transform.position.x<0")
        initial = until(lambda: call("guest", query), lambda s: "|True|False|False|True|" in s, "ripe nut")
        identity = initial.split("|")[0]
        query = PROBE.replace("TARGET", f'(ulong)nt.GetProperty("NetworkObjectId").GetValue(x)=={identity}UL')
        traces = {peer: work / (peer + ".crab") for peer in ("host", "guest")}
        for peer, trace in traces.items():
            call(peer, OBSERVE.replace("OUTPUT", json.dumps(str(trace))))

        def observed(phase):
            until(lambda: [p.read_text() for p in traces.values()],
                  lambda logs: all(phase + " " in log for log in logs), phase, timeout=16)
            print("Both processes saw", phase, flush=True)

        observed("Roam")

        def converge(label, expected):
            def matches(row):
                actual = row.split("|")
                wanted = [identity] + expected.split("|")
                return len(actual) == len(wanted) and all(a == b or b == "*" for a, b in zip(actual, wanted))

            rows = until(lambda: [call(p, query) for p in ("host", "guest")],
                         lambda pair: all(matches(row) for row in pair), label, timeout=16)
            print(label, rows, flush=True)

        def place(code):
            call("host", PLACE + code + "UnityEngine.Physics.SyncTransforms();return true;")
            time.sleep(.35)

        time.sleep(.8)
        place("""
var nt=System.Type.GetType("SporeSlop.NetworkPlay.SaltNut, Assembly-CSharp",true);
var pos=UnityEngine.Object.FindObjectsByType(nt,UnityEngine.FindObjectsSortMode.None)
    .Cast<UnityEngine.Component>().Single(x=>x.transform.position.x<0).transform.position;
Place(1,pos.x,1.05f,pos.z+.7f,-forward);
""")
        prompt = COMMON + """
var g=me.GetComponent("NetworkGenes");
return g.GetType().GetMethod("Hint").Invoke(g,null) ?? "";
"""
        until(lambda: call("guest", prompt), lambda s: "Взять солёный орех" in s, "guest detects nut")
        call("guest", INTERACT)
        converge("remote pickup", "1|True|False|False|False|*|False")
        until(lambda: call("guest", prompt), lambda s: "Съесть орех" in s, "guest can eat")
        call("guest", COMMON + """
var genes=me.GetComponent("NetworkGenes");
genes.GetType().GetMethod("ConsumeRpc",flags).Invoke(genes,null);
return true;
""")
        converge("remote snack", "1|False|True|False|False|*|False")
        place("Place(1,20.95f,3.04f,-1.6f,-right);")
        call("guest", COMMON + "grab.Invoke(me,new object[]{true});return true;")
        converge("collector", FREE + "|False|True|True|False|Retreat|False")
        converge("cache", FREE + "|False|True|False|True|Home|True")
        place("Place(1,19.24f,1.54f,4.1f,forward);")
        observed("Watch")
        until(lambda: call("guest", prompt), lambda s: "Поймать краба" in s, "guest in reach")
        call("guest", INTERACT)
        observed("Held")
        place("Place(1,-2f,1.08f,-3.8f,right);")
        carried = COMMON + """
var root=((UnityEngine.Component)UnityEngine.Object.FindFirstObjectByType(
    System.Type.GetType("SporeSlop.NetworkPlay.CollectorCrab, Assembly-CSharp",true))).transform;
var hand=root.Find("Crab grip").GetComponent("NetworkGrabbable");
var holder=(ulong)hand.GetType().GetProperty("HolderClientId").GetValue(hand);
var gap=UnityEngine.Vector3.Distance(root.Find("Collector").position,actors[1].transform.position);
return holder==1 && gap<1.7f;
"""
        for peer in traces:
            until(lambda: call(peer, carried), bool, peer + " sees the guest holding the crab")
        call("guest", INTERACT)
        observed("Flight")
        # The shell on the pile must remain independent of the relocated crab.
        position = call("host", PLACE + """
var nt=System.Type.GetType("SporeSlop.NetworkPlay.SaltNut, Assembly-CSharp",true);
var pos=UnityEngine.Object.FindObjectsByType(nt,UnityEngine.FindObjectsSortMode.None)
    .Cast<UnityEngine.Component>().Single(n=>(ulong)nt.GetProperty("NetworkObjectId").GetValue(n)==IDUL)
    .transform.position;
Place(0,pos.x,1.54f,pos.z-.67f,forward);
UnityEngine.Physics.SyncTransforms();
return pos.ToString("F2");
""".replace("IDUL", identity + "UL"))
        print("Shell after pickup", position, flush=True)
        until(lambda: call("host", prompt), lambda s: "Поднять скорлупку" in s, "host locates shell")
        call("host", INTERACT)
        converge("host recovers shell", "0|False|True|False|False|*|False")
        # Sequential queries can straddle the end of a reaction. Check ordered events.
        for peer, trace in traces.items():
            phases = [line.split()[0] for line in trace.read_text().splitlines() if line.strip()]
            history = iter(phases)
            for expected in ("Roam", "Listen", "Pinch", "Lift", "Retreat", "Lower", "Home", "Watch", "Held", "Flight"):
                assert expected in history, (peer, expected, phases)
            print(peer, "->".join(phases), flush=True)
        # The guest shakes the high branch. The eaten lower crop can grow
        # during this check, so compare the newly detached IDs on both peers.
        place("Place(1,-3.1f,1.08f,3.55f,-right);")
        until(lambda: call("guest", prompt), lambda s: "Тряхнуть орешник" in s, "guest finds high nut")
        branch = COMMON + """
var bt=System.Type.GetType("SporeSlop.NetworkPlay.HazelBranch, Assembly-CSharp",true);
var nt=System.Type.GetType("SporeSlop.NetworkPlay.SaltNut, Assembly-CSharp",true);
var arch=UnityEngine.Object.FindObjectsByType(bt,UnityEngine.FindObjectsSortMode.None)
    .Cast<UnityEngine.Component>().Single(c=>c.transform.position.x<0);
var ripe=UnityEngine.Object.FindObjectsByType(nt,UnityEngine.FindObjectsSortMode.None)
    .Cast<UnityEngine.Component>().Where(c=>(bool)nt.GetProperty("Ripe").GetValue(c))
    .Select(c=>(ulong)nt.GetProperty("NetworkObjectId").GetValue(c)).OrderBy(id=>id);
return bt.GetProperty("Growing").GetValue(arch)+"|"+string.Join(",",ripe);
"""
        before = until(lambda: call("host", branch), lambda s: s.startswith("True|") and "," in s,
                       "lower nut regrown", timeout=18)
        call("guest", INTERACT)
        rows = until(lambda: [call(p, branch) for p in ("host", "guest")],
                     lambda pair: pair[0] == pair[1] and pair[0].startswith("False|") and pair[0].count(",") == 2,
                     "exactly one additional ripe nut on both peers", timeout=10)
        assert len(set(rows[0].split("|")[1].split(",")) - set(before.split("|")[1].split(","))) == 1
        print("Guest shook branch", before, "->", rows, flush=True)
        stop(guest)
