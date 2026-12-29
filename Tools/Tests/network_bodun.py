"""Two local players, one real shell and a late interception over a delayed link."""
import json
import math
import socket
import time

from network_latency import COMMON, INTERACT, LOCAL, PLACE, PROFILES, SETUP, Link
from network_orchard import PROBE


RAM = """
var ram=(UnityEngine.MonoBehaviour)UnityEngine.Object.FindFirstObjectByType(
    System.Type.GetType("SporeSlop.NetworkPlay.Bodun, Assembly-CSharp",true));
var lane=ram.transform.forward;
var home=ram.transform.position;
var phase=ram.GetType().GetProperty("Phase");
var pos=ram.GetType().GetProperty("Position");
"""

# Record the replicated phase, not a series of slow CLI polls. The host steps in
# using the same movement request as a player, starting after the signal.
OBSERVE = PLACE + RAM + """
System.Collections.IEnumerator Record(){
    string last="";
    bool moved=false, walking=false, jumped=false;
    int turn=0;
    float peak=0;
    string pose="";
    var rigs=actors.Select(a=>a.GetComponentInChildren<UnityEngine.Animator>().GetComponent("LocomotionBalance")).ToArray();
    var kind=rigs[0].GetType().GetField("_kind",flags);
    var deadline=UnityEngine.Time.realtimeSinceStartup+80;
    float warning=0;
    while(ram && UnityEngine.Time.realtimeSinceStartup<deadline){
        var now=UnityEngine.Time.realtimeSinceStartup;
        string state=phase.GetValue(ram).ToString();
        if(state!=last){
            var p=(UnityEngine.Vector3)pos.GetValue(ram);
            System.IO.File.AppendAllText(OUTPUT, FormattableString.Invariant(
                $"{state} {now:F3} {p.x:F3} {p.z:F3}\\n"));
            last=state;
            if(state=="Warn"){
                warning=now;
                turn++;
                if(HOST && turn==2){
                    var spot=p+(home+lane*6.27f-p).normalized*2.35f;
                    Place(1,spot.x,1.08f,spot.z,-lane);
                }
                peak=0;
                pose="";
            }
        }
        if(turn>=1 && turn<=2 && peak>=0 && actors[turn-1]){
            var who=actors[turn-1];
            var root=who.transform.position;
            peak=UnityEngine.Mathf.Max(peak,root.y);
            var hit=kind.GetValue(rigs[turn-1]).ToString();
            if(hit!=pose){
                pose=hit;
                System.IO.File.AppendAllText(OUTPUT,"Pose"+turn+" "+hit+"\\n");
            }
            if(state=="Return"){
                System.IO.File.AppendAllText(OUTPUT,FormattableString.Invariant(
                    $"Land{turn} {peak:F3} {root.x:F3} {root.y:F3} {root.z:F3}\\n"));
                peak=-1;
            }
        }
        if(LEAP && turn==2 && !jumped && state=="Warn" && now-warning>1.33f){
            Move(0,0,false,true);
            jumped=true;
        }
        if(HOST && state=="Warn" && !moved && now-warning>.35f){
            Move(1,0);
            moved=walking=true;
        }
        var origin=(UnityEngine.Vector3)pos.GetValue(ram);
        float aim=origin.x+(home+lane*6.27f-origin).normalized.x*2.2f;
        if(!HOST && turn==1 && !moved && state=="Warn"){
            Move(-1,0);
            moved=true;
        }
        if(!HOST && turn==1 && moved && now-warning>.55f && state=="Warn" && !walking){
            walking=true;
            Move(0,0);
        }
        if(HOST && walking && (me.transform.position.x>=aim-.15f || state!="Warn")){
            Move(0,0);
            walking=false;
        }
        yield return null;
    }
}
ram.StartCoroutine(Record());
return true;
"""

NUT = """
var nt=System.Type.GetType("SporeSlop.NetworkPlay.SaltNut, Assembly-CSharp",true);
var p=UnityEngine.Object.FindObjectsByType(nt,UnityEngine.FindObjectsSortMode.None)
    .Cast<UnityEngine.Component>().Single(x=>(ulong)nt.GetProperty("NetworkObjectId").GetValue(x)==IDUL)
    .transform.position;
Place(1,p.x,1.05f,p.z+.68f,-forward);
"""

PROMPT = COMMON + """
var g=me.GetComponent("NetworkGenes");
return g.GetType().GetMethod("Hint").Invoke(g,null) ?? "";
"""


def check_bodun(work, launch, evaluate, until, mode):
    def call(peer, source):
        (work / "bodun.cs").write_text(source)
        return evaluate(peer, "bodun")

    def place(code):
        call("host", PLACE + RAM + code + "UnityEngine.Physics.SyncTransforms();return true;")
        time.sleep(.4)

    def use(hint, command=INTERACT):
        until(lambda: call("guest", PROMPT), lambda s: hint in s, "guest " + hint)
        call("guest", command)

    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
        sock.bind((LOCAL, 0))
        port = sock.getsockname()[1]
    with Link(port) as link:
        link.configure(PROFILES[-1] if mode in ("rough", "jump") else PROFILES[1])
        for peer, at, method in (("host", port, "StartHost"), ("guest", link.port, "StartClient")):
            launch(peer)
            assert call(peer, SETUP.replace("PORT", str(at)).replace("METHOD", method))
        query = PROBE.replace("TARGET", "x.transform.position.x<0")
        row = until(lambda: call("guest", query), lambda s: "|True|False|False|True|" in s, "ripe nut")
        identity = row.split("|")[0]
        nut = NUT.replace("IDUL", identity + "UL")
        traces = {peer: work / (peer + ".ram") for peer in ("host", "guest")}
        for peer, path in traces.items():
            source = OBSERVE.replace("OUTPUT", json.dumps(str(path))).replace("HOST", str(peer == "host").lower())
            source = source.replace("LEAP", str(mode == "jump" and peer == "guest").lower())
            assert call(peer, source)

        place(nut + "Place(0,home.x-1.25f,1.08f,home.z+2.2f,right);")
        use("Взять солёный орех")
        use("Съесть орех", COMMON + """
var g=me.GetComponent("NetworkGenes");
g.GetType().GetMethod("ConsumeRpc",flags).Invoke(g,null);
return true;
""")
        # Put the shell aside, then linger in front of the grazer. The guest
        # sidesteps on warning while the host walks into the frozen lane.
        place("Place(1,1.2f,1.08f,1f,right);")
        call("guest", INTERACT)
        bait = """
var origin=(UnityEngine.Vector3)pos.GetValue(ram);
var near=origin+(home+lane*6.27f-origin).normalized*1.72f;
Place(1,near.x,1.08f,near.z,-lane);
"""
        place(bait)

        def rows(path):
            return [line.split() for line in path.read_text().splitlines() if line.strip()]

        stops = []
        for peer, path in traces.items():
            history = until(lambda: rows(path), lambda r: any(x[0] == "Return" for x in r), peer + " interception", 12)
            events = [r for r in history if r[0] in ("Warn", "Rush", "Snort", "Return", "Butt", "Miss")]
            assert [r[0] for r in events] == ["Warn", "Rush", "Snort", "Return"], history
            warning = float(events[1][1]) - float(events[0][1])
            assert 1.15 < warning < 1.85, events
            stops.append(tuple(map(float, events[2][2:])))
            print(peer, "warning", round(warning, 3), "s, stopped at", stops[-1], flush=True)
        assert math.dist(*stops) < .05, stops

        def verify_hit(turn, plated=False):
            samples = []
            for peer, path in traces.items():
                label = f"Land{turn}"
                trace = until(lambda: rows(path), lambda r: any(x[0] == label for x in r), peer + label, 12)
                poses = [r[1] for r in trace if r[0] == f"Pose{turn}"]
                sample = next([float(x) for x in r[1:]] for r in trace if r[0] == label)
                assert 1.01 < sample[2] < 1.16, sample
                if mode == "jump" and turn == 2:
                    assert poses[-1] == "Startle" and 2.19 < sample[0] < 2.33, (poses, sample)
                    assert sum(row[0] == "Butt" for row in trace) == 1, trace
                elif plated:
                    assert poses[-2:] == ["Startle", "Stumble"], (peer, poses, trace)
                    assert 1.01 < sample[0] < 1.16, sample
                else:
                    assert poses[-2:] == ["Startle", "Toss"], (peer, poses, trace)
                    assert 1.33 < sample[0] < 1.66, sample
                samples.append(sample)
            print("Interception", turn, "peak and landing on each peer", samples, flush=True)
            assert abs(samples[0][0]-samples[1][0]) < .12, samples
            assert math.dist(samples[0][1:], samples[1][1:]) < .08, samples

        verify_hit(1)

        if mode == "plates":
            # Restrict one live spore to a single trait. The guest still has to
            # absorb it through Interact and wait for both peers to see the plates.
            place("""
Place(1,2.4f,1.08f,0,right);
var st=System.Type.GetType("SporeSlop.Interaction.Evolugen, Assembly-CSharp",true);
var pod=(UnityEngine.Component)UnityEngine.Object.FindFirstObjectByType(st);
var pool=st.GetField("randomPool",flags);
var trait=((System.Array)pool.GetValue(pod)).Cast<UnityEngine.Object>().Single(o=>o.name=="ReefPlates");
var only=System.Array.CreateInstance(trait.GetType(),1);
only.SetValue(trait,0);
pool.SetValue(pod,only);
pod.transform.position=actors[1].transform.position+right*.66f-UnityEngine.Vector3.up*1.07f;
""")
            use("Поглотить")
            for peer in traces:
                until(lambda: call(peer, COMMON + """
var g=actors[1].GetComponent("NetworkGenes");
return g.GetType().GetProperty("HasReefPlates",flags).GetValue(g);
"""), bool, peer + " sees plates", 10)

        # This time the guest stays in place to receive the second rush.
        until(lambda: call("host", COMMON + RAM + 'return phase.GetValue(ram).ToString();'),
              lambda s: s in ("Graze", "Watch", "Amble"), "back at pasture")
        time.sleep(1)
        place("Place(0,1.2f,1.08f,0,right);" + bait)
        verify_hit(2, plated=mode == "plates")
        if mode == "jump":
            # The guest cleared the horns, so the harvest already happened.
            print("Guest cleared the charge", link.delay, "ms, lost", link.lost, "of", link.count)
            return

        # Pick up the same prop and leave the session during the next warning.
        place("Place(0,1.2f,1.08f,0,right);" + nut)
        use("Поднять скорлупку")
        place(bait)
        call("guest", COMMON + RAM + """
System.Collections.IEnumerator Leave(){
    float end=UnityEngine.Time.time+4;
    while(UnityEngine.Time.time<end && phase.GetValue(ram).ToString()!="Warn") yield return null;
    if(phase.GetValue(ram).ToString()=="Warn")
        netType.GetMethod("Shutdown").Invoke(net,new object[]{false});
}
me.StartCoroutine(Leave());
return true;
""")
        phases = until(lambda: [r[0] for r in rows(traces["host"])],
                       lambda states: states.count("Return") == 3, "third rush after disconnect", 12)
        assert phases.count("Warn") == phases.count("Rush") == 3 and phases.count("Butt") == 1, phases
        result = call("host", COMMON + """
var h=((UnityEngine.Component)forage).transform.Find("Salt Bay/Arch rosette").GetComponent("HazelBranch");
return actors.Length+"|"+h.GetType().GetProperty("Growing").GetValue(h);
""")
        assert result == "1|False", result
        print("Guest left during warning, host harvested once", phases, flush=True)
        print("Simulated RTT", link.delay, "ms, jitter", link.jitter, "ms, lost", link.lost, "of", link.count)
