"""Scripted Salt Bay outings on separate macOS players. Keep traces in Builds."""
import csv
import json
import math
import socket
import tempfile
import time
from contextlib import ExitStack
from pathlib import Path

from network_boulder import STONE
from network_cones import CONES, OBSERVE
from network_latency import COMMON, LOCAL, PLACE, PROFILES, SETUP, Link
from network_orchard import ACTION

# A fixed probe on the tall frond at the sand ramp. Reuse its vertex buffer across samples.
PLANT_SETUP = """
var field=UnityEngine.GameObject.Find("BrineRun/Fronds").GetComponent<UnityEngine.MeshFilter>();
var loose=UnityEngine.GameObject.Find("Loose pollen").GetComponent<UnityEngine.ParticleSystem>();
var leaves=new System.Collections.Generic.List<UnityEngine.Vector3>(field.sharedMesh.vertexCount);
field.sharedMesh.GetVertices(leaves);
var near=new UnityEngine.Vector3(5.51f,1.49f,5.05f);
int tip=0;
float best=1f;
for(int j=0;j<leaves.Count;++j){
    float d=(field.transform.TransformPoint(leaves[j])-near).sqrMagnitude;
    if(d<best){best=d;tip=j;}
}
if(best>.04f)return "missing flower patch";
"""
PLANT_ROW = """
    field.sharedMesh.GetVertices(leaves);
    Point(field.transform.TransformPoint(leaves[tip]));
    rows.Append(",").Append(loose.particleCount);
"""

# Read the actual batched vertices on both peers. Joining triangles at a
# slope can split a print, so require presence, not equal vertex counts.
SAND_SETUP = """
var dust=UnityEngine.GameObject.Find("Landing dust").GetComponent<UnityEngine.ParticleSystem>();
var marks=UnityEngine.GameObject.Find("Sand impressions").GetComponent<UnityEngine.MeshFilter>().sharedMesh;
var imprint=new System.Collections.Generic.List<UnityEngine.Vector4>();
"""
SAND_ROW = """
    marks.GetUVs(0,imprint);
    int left=0,right=0,groove=0;
    foreach(var v in imprint){
        if(v.z<0)left++;else if(v.z>1.5f)groove++;else right++;
    }
    rows.AppendFormat(inv,",{0},{1},{2},{3},{4:F3}",left,right,groove,dust.particleCount,imprint.Count == 0 ? 0f : marks.bounds.max.y);
"""

# Every process submits only its own inputs and records what it sees. The shared
# file starts their clocks together, without paying CLI latency for each action.
RUN = COMMON + STONE + CONES + r"""
var genes=me.GetComponent("NetworkGenes");
var action=genes.GetType().GetMethod("UseMutationRpc",flags);
void Fire(string name) => action.Invoke(genes,new[]{System.Enum.Parse(action.GetParameters()[0].ParameterType,name)});
void E(bool toss=false) => grab.Invoke(me,new object[]{toss});
var view=((UnityEngine.Component)net).GetComponent("NetworkPlayerView");
var look=view.GetType().GetField("look",flags).GetValue(view);
var pan=look.GetType().GetProperty("PanTilt").GetValue(look);
void Aim(float yaw,float pitch){
    void Axis(string name,float degrees){
        var field=pan.GetType().GetField(name);
        var axis=field.GetValue(pan);
        axis.GetType().GetField("Value").SetValue(axis,degrees);
        field.SetValue(pan,axis);
    }
    Axis("PanAxis",yaw);
    Axis("TiltAxis",pitch);
}
var rows=new System.Text.StringBuilder();
var mv=actors.Select(a=>a.GetComponent("PlayerMovement")).ToArray();
var grips=cones.Select(c=>c.GetComponent("NetworkGrabbable")).ToArray();
var heads=actors.Select(a=>a.GetComponent("NetworkGenes")).ToArray();
var tail=heads.Select(g=>g.GetType().GetField("_tail",flags).GetValue(g)).ToArray();
var inv=System.Globalization.CultureInfo.InvariantCulture;
void Point(UnityEngine.Vector3 v) => rows.AppendFormat(inv,",{0:F3},{1:F3},{2:F3}",v.x,v.y,v.z);
// SURFACE_SETUP
void Sample(float t){
    rows.Append(t.ToString("F3",inv));
    Point(stone.transform.position);
    for(int i=0;i<cones.Length;i++){
        var c=cones[i];
        Point(c.transform.position);
        var id=(ulong)grips[i].GetType().GetProperty("HolderClientId").GetValue(grips[i]);
        rows.AppendFormat(inv,",{0:F3},{1}",c.transform.up.y,id==ulong.MaxValue ? -1 : (int)id);
    }
    for(int i=0;i<actors.Length;i++){
        Point(actors[i].transform.position);
        var m=mv[i];
        bool brace=(UnityEngine.Component)m.GetType().GetProperty("Bracing").GetValue(m)==stone;
        bool pad=(bool)tail[i].GetType().GetProperty("Value").GetValue(tail[i]);
        rows.Append(","+(Pressing(actors[i])?1:brace?2:0)+","+(pad?1:0));
    }
    // SURFACE_ROW
    rows.AppendLine();
}
bool walking=false;
UnityEngine.Vector2 goal;
float nextInput=0;
float gain=.76f;
void Go(float x,float z,float speed=.76f){
    gain=speed;
    goal=new UnityEngine.Vector2(x,z);
    walking=true;
    nextInput=0;
}
void Approach(int cone,float speed=.76f){
    var p=cones[cone].transform.position;
    var d=(p-me.transform.position);
    var n=new UnityEngine.Vector2(d.x,d.z).normalized;
    Go(p.x-.6f*n.x,p.z-.6f*n.y,speed);
}
void Walk(float t){
    if(!walking || t<nextInput) return;
    nextInput=t+.04f;
    var p=me.transform.position;
    var delta=goal-new UnityEngine.Vector2(p.x,p.z);
    if(delta.magnitude<.075f){
        Move(0,0);walking=false;
    }else{
        var v=UnityEngine.Vector2.ClampMagnitude(delta*gain,1);
        Move(v.x,v.y);
    }
}
var queue=new System.Collections.Generic.Queue<(float when,System.Action run)>();
void At(float when,System.Action run)=>queue.Enqueue((when,run));
EVENTS
System.Collections.IEnumerator Record(){
    while(!System.IO.File.Exists(GATE)) yield return null;
    float start=UnityEngine.Time.realtimeSinceStartup;
    float next=0;
    while(true){
        float t=UnityEngine.Time.realtimeSinceStartup-start;
        while(queue.Count>0 && queue.Peek().when<=t)queue.Dequeue().run();
        Walk(t);
        if(t>=next){ Sample(t); next=t+.04f; }
        if(t>=DURATION)break;
        yield return null;
    }
    Move(0,0);
    System.IO.File.WriteAllText(OUTPUT,rows.ToString());
}
me.StartCoroutine(Record());
return "armed";
"""

RESET = PLACE + STONE + """
for(int i=0;i<actors.Length;i++) Place(i,-3.6f+1.6f*i,1.08f,-2f,forward);
UnityEngine.Physics.SyncTransforms();
forageType.GetMethod("Restart",flags).Invoke(forage,null);
return "reset";
"""


def pose(x, z, angle, y=1.08):
    return f"{x}f,{y}f,{z}f,UnityEngine.Quaternion.Euler(0,{angle}f,0)*forward"


def drive(angle):
    rad = math.radians(angle)
    return f"walking=false;Move({math.sin(rad):.5f}f,{math.cos(rad):.5f}f)"


STOP = "walking=false;Move(0,0)"
GUST = 'Fire("Sneeze")'
TAIL = 'Fire("SpringTail")'


def play_sandbox(work, launch, evaluate, until, mode):
    base = Path.cwd() / "Builds/Sandbox"
    base.mkdir(exist_ok=True, parents=True)
    out = Path(tempfile.mkdtemp(prefix=mode+"-", dir=base))
    print("Recordings", out, flush=True)

    def call(peer, source):
        (work / "trial.cs").write_text(source)
        return evaluate(peer, "trial")

    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as probe:
        probe.bind((LOCAL, 0))
        port = probe.getsockname()[1]
    peers = []
    links = []
    with ExitStack() as stack:
        def join(name, profile):
            endpoint = port
            if peers:
                link = stack.enter_context(Link(port))
                link.configure(profile)
                links.append(link)
                endpoint = link.port
            launch(name)
            method = "StartClient" if peers else "StartHost"
            assert call(name, SETUP.replace("PORT", str(endpoint)).replace("METHOD", method))
            peers.append(name)
            for p in peers:
                until(lambda: call(p, OBSERVE), lambda s: s.startswith(f"{len(peers)};"), p + " replicas")

        def grant(index, ability):
            assert call(peers[index], ACTION.replace("METHOD", "TestMutationRpc").replace("ABILITY", ability))

        def stage(*positions):
            assert call("host", RESET) == "reset"
            lines = [f"Place({i},{p});" for i, p in enumerate(positions) if p]
            assert call("host", PLACE + "\n".join(lines) + '\nUnityEngine.Physics.SyncTransforms(); return "placed";') == "placed"

        def trial(label, duration, plans, photos=()):
            gate = work / (label + ".start")
            paths = [out / f"{label}-{p}.csv" for p in peers]
            for i, p in enumerate(peers):
                events = list(plans[i]) if i < len(plans) else []
                for frame, at in enumerate(photos):
                    dest = json.dumps(str(out / f"{label}-{p}-{frame}.png"))
                    events.append((at, f"UnityEngine.ScreenCapture.CaptureScreenshot({dest})"))
                commands = "\n".join(f"At({t}f,()=>{{{cmd};}});" for t, cmd in sorted(events))
                code = RUN.replace("EVENTS", commands).replace("GATE", json.dumps(str(gate)))
                code = code.replace("OUTPUT", json.dumps(str(paths[i]))).replace("DURATION", f"{duration}f")
                probe = {"plants": (PLANT_SETUP, PLANT_ROW), "sand": (SAND_SETUP, SAND_ROW)}.get(mode)
                if probe:
                    code = code.replace("// SURFACE_SETUP", probe[0]).replace("// SURFACE_ROW", probe[1])
                assert call(p, code) == "armed"
            gate.touch()
            until(lambda: all(f.exists() and f.stat().st_size for f in paths), bool, label, timeout=duration+12)
            tracks = []
            for path in paths:
                with path.open() as stream:
                    tracks.append([list(map(float, r)) for r in csv.reader(stream)])
            if mode == "plants":
                plant_summary(label, tracks)
            elif mode == "sand":
                sand_summary(label, tracks)
            else:
                summarize(label, tracks)

        join("host", PROFILES[0])
        join("guest", PROFILES[1])
        if mode == "plants":
            plants(stage, trial, grant)
        elif mode == "sand":
            sand(stage, trial)
        elif mode == "pair":
            pair(stage, trial, grant)
        else:
            join("third", PROFILES[1])
            crew(stage, trial, grant, join, links)
        print("Lost packets", [link.lost for link in links])


def summarize(label, tracks):
    # Seconds, stone XYZ, three (XYZ, up.y, holder) tuples, then one
    # (XYZ, contact, tail open) tuple per player. -1 means no holder.
    for track in tracks:
        assert len(track) >= 2 and all(len(r) == 19 + 5 * len(tracks) for r in track), label
        assert all(math.isfinite(value) for r in track for value in r), label
        assert all(b[0] > a[0] for a, b in zip(track, track[1:])), label
    rows = tracks[0]
    start, end = rows[0], rows[-1]
    slots = range(19, len(end), 5)
    print(label, "frames", len(rows), "players", [start[i:i+3] for i in slots], "->", [end[i:i+3] for i in slots])
    print("stone", start[1:4], "->", end[1:4], "max pushers", max(sum(r[i+3]==1 for i in slots) for r in rows))
    for cone, k in enumerate((4, 9, 14)):
        first = next((r[0] for r in rows if math.dist(r[k:k+3], start[k:k+3]) > .1), None)
        changes = [(b[0], int(b[k+4])) for a, b in zip(rows, rows[1:]) if b[k+4] != a[k+4]]
        print("cone", cone, "first", first, "peak", max(r[k+1] for r in rows), "end", end[k:k+4],
              "holder changes", changes)
    err = max(math.dist(end[i:i+3], tr[-1][i:i+3]) for tr in tracks[1:] for i in (1,4,9,14))
    print("last sample delta (can still be moving)", round(err, 3), flush=True)


def sand(stage, trial):
    # Once staged, all motion and takeoffs use the normal movement RPC.
    stage(pose(-4.3, -.65, 90), pose(-.1, -3.1, 0))
    trial("walk", 5, [[(0, "Aim(48,38)"), (.7, drive(90)), (2.79, STOP)], [(0, "Aim(5,37)")]])
    stage(pose(10.3, -.35, 270, 2.51), pose(4.05, -2.05, 54))
    trial("leap", 5, [[(0, "Aim(235,26)"), (.65, drive(270)), (1, "Move(-1,0,false,true)"), (1.84, STOP)],
                      [(0, "Aim(45,21)")]])
    stage(pose(-3.28, 2.1, 90), pose(.4, 4.55, 180))
    trial("roll", 6.6, [[(0, "Aim(63,35)"), (.9, drive(90)), (3.1, STOP), (3.4, drive(180)), (3.97, STOP)],
                        [(0, "Aim(178,33)")]])
    stage(pose(7, 1.6, 90, 1.43), pose(10, -.5, 270, 2.43))
    trial("hill", 5.3, [[(0, "Aim(101,28)")], [(0, "Aim(244,41)"), (.9, drive(270)), (2.84, STOP)]])


def sand_summary(label, tracks):
    for peer, rows in zip(("host", "guest"), tracks):
        left, right, groove, dust, height = [max(col) for col in zip(*(r[-5:] for r in rows))]
        print(label, peer, "paw vertices", left, right, "groove", groove, "dust", dust, "height", height, flush=True)
        assert not any(rows[0][-5:-1]), (peer, label, "marks carried over between runs")
        assert min(left, right) > 0, (peer, label, "missing paw")
        assert (groove > 0) == (label == "roll"), (peer, label, "unexpected rolling contact")
        assert (dust > 0) == (label == "leap") and rows[-1][-2] == 0, (peer, label, "landing dust")
        if label == "hill":
            assert height > .25, (peer, "missing inclined prints")


def plants(stage, trial, grant):
    # The observer watches the same tall frond from across the flowers.
    stage(pose(3.12, 6.45, 123), pose(5.36, 2.38, 0))
    trial("step", 5.2, [[(0, "Aim(102,16)")], [(0, "Aim(-12,18)"), (1, drive(0)), (2.15, STOP)]])
    stage(pose(4.78, 7.36, 165), pose(3.02, 5.08, 90))
    grant(1, "Sneeze")
    trial("gust", 5.5, [[(0, "Aim(149,14)")], [(0, "Aim(71,14)"), (1.36, GUST), (3.34, GUST)]])
    stage(pose(3.5, 5.08, 90), pose(5.40, 6.97, 180))
    grant(0, "SpringTail")
    lay = """var c0=cones[0].GetComponent<UnityEngine.Rigidbody>();
    c0.position=new UnityEngine.Vector3(4.12f,.4f,5.08f);
    c0.linearVelocity=c0.angularVelocity=UnityEngine.Vector3.zero; UnityEngine.Physics.SyncTransforms()"""
    trial("tail", 5.4, [[(0, "Aim(72,16);" + lay), (.87, "E()"), (1.9, TAIL), (2.32, "E()")],
                        [(0, "Aim(157,14)")]])
    stage(pose(-3.197, 1.572, 67.87), pose(4.26, 7.04, 166))
    trial("roll", 8.6, [[(0, "Aim(63,18)"), (.98, drive(67.87)), (5.02, STOP)], [(0, "Aim(129,16)")]])


def plant_summary(label, tracks):
    for peer, rows in zip(("host", "guest"), tracks):
        # The last four values are the tip position in world space and live particle count.
        tip = slice(-4, -1)
        shift = max(math.dist(r[tip], rows[0][tip]) for r in rows)
        lowest = min(r[-3] for r in rows)
        pollen = max(r[-1] for r in rows)
        print(label, peer, "max displacement", round(shift, 3), "minimum y", lowest, "pollen", pollen, flush=True)
        assert shift > .35 and pollen > 0, (label, peer, "missed reaction")
        assert math.dist(rows[-1][tip], rows[0][tip]) < .16 and rows[-1][-1] == 0, (label, peer, "did not recover")
        if label == "roll":
            assert lowest < .44, (peer, "boulder did not flatten leaves")
        if label == "tail":
            assert max(r[5] for r in rows) > 1.8, (peer, "no spring launch")


def pair(stage, trial, grant):
    # No transforms are written during an outing. Players walk, turn, pick up and roll again.
    def route(i, slow):
        pace = ".45f" if slow else ".76f"
        approach = [(1,"Aim(-85,18);Go(-3.52f,1.03f)" if not i else "Aim(-85,18);Go(-2.97f,.48f)"),
                (2.65,"Aim(45,14)"),(3.35,drive(45)),(5.25,STOP),
                (7.2,f"Aim(17,26);Approach(1,{pace})" if not i else f"Aim(72,26);Approach(2,{pace})"),
                (9.55,"E()"),(10.5,"Aim(-135,24);Go(-.46f,5.72f)" if not i else "Aim(-135,24);Go(1.66f,3.58f,.52f)"),
                (12.65,"E()"),(13.45,"Aim(35,24);Go(.71f,7.88f)" if not i else "Aim(45,24);Go(4.44f,5.46f)")]
        return approach

    together = [route(i, False) + [(15.25, "Go(2.82f,8.41f)" if not i else "Go(4.42f,6.8f)"),
                                  (16.88, "Aim(-135,26)"), (17.5, drive(-135)), (19.42, STOP)]
                for i in range(2)]
    trial("outing", 23, together, [.72, 3.21, 4.92, 6.66, 9.42, 10.36, 13.43, 17.4, 19.1, 22])
    # Adjust the approach and let one player clear a path for the return.
    stage(pose(-1.5,0,90),pose(1.5,0,-90))
    grant(1,"Sneeze")
    a, b = [route(i, True) for i in range(2)]
    a += [(15.16,"Aim(110,24);Go(2.61f,8.16f)"),
          (17.35,"Aim(-116,27);Go(3.34f,7.61f,.48f)"),(19.4,drive(-135)),(22.15,STOP)]
    b += [(14.85,"Aim(-8,24);Go(3.72f,6.64f,.44f)"),(16.40,GUST),
          (17.1,"Aim(-120,23);Go(4.78f,5.95f)"),(18.64,STOP)]
    trial("second",25,[a,b],[4.65,7,9.37,10.34,13.35,16.33,17.65,19.65,21.6,24])
    posts = (pose(-3.115,1.437,45), pose(-2.563,.885,45))
    # Keep the input fixed and change camera pitch or yaw only.
    for name,yaw,tilt in (("normal",45,14),("lookdown",45,34),("offset",68,22)):
        stage(*posts)
        push = [(0,f"Aim({yaw},{tilt})"),(.5,drive(45)),(2.4,STOP)]
        trial(name, 4.7, [push,push], [.4,1.66,2.1,2.42,3.8])
    grant(0,"SpringTail")
    stage(pose(.8,3.82,0),pose(-.95,4.8,90))
    trial("pop", 4, [[(0,"Aim(0,12)"),(.8,TAIL)],[(0,"Aim(90,14)"),(.92,GUST)]], [.62,1.05,1.36,2.2])


def crew(stage, trial, grant, join, links):
    grant(0,"SpringTail")
    grant(1,"Sneeze")
    # Use the same positions and compare a gust at ground level, a launch
    # without a catcher and the relay. The catcher faces the incoming flight.
    set_up = (pose(.8,3.82,0),pose(-.95,4.8,90))
    catcher = pose(4.05,4.8,-90)
    pop = [(.8,TAIL)]
    gust = [(.92,GUST)]
    for label, inputs in (("gust",[[],gust]), ("air",[pop,gust])):
        stage(*set_up, pose(4.1,2.4,-90))
        trial(label,4,inputs)
    for name, when in (("early",.66),("catch",1.14),("late",1.57)):
        stage(*set_up,catcher)
        trial(name,3.8,[pop, gust+[(2.24,"E()")],[(when,"E()"),(2.28,"E(true)")]])
    # Run after your gust to shorten the return pass.
    stage(*set_up,catcher)
    receive = gust+[(1.48,"Go(.63f,4.8f)"),(2.7,"E()")]
    toss = [(1.14,"E()"),(2.82,"E(true)")]
    trial("follow",5,[pop,receive,toss])
    # Can the two abilities move a stationary stone? Do not use any movement input.
    stage(pose(-1.9,.76,0),pose(-3.48,2.1,90),pose(3,3.6,-90))
    trial("heavy",3.3,[pop,gust])
    join("fourth", PROFILES[1])
    for link in links:
        link.configure(PROFILES[-1])
    # Players 3+4 drive a boulder. The two mutation owners try to change the outcome.
    push = [(.5,drive(45)),(2.4,STOP)]
    helpers=(pose(-3.115,1.437,45),pose(-2.563,.885,45))
    for label, spells in (("straight",[[],[]]),("crosswind",[[],[(1.18,GUST)]]),
                          ("disrupt",[[(1.34,TAIL)],[(1.49,GUST)]])):
        stage(pose(2.73,4.67,-90),pose(-1.37,5.75,90),*helpers)
        trial(label,5.4,spells+[push,push])
    # Same relay with two more hands. Fourth player picks up a side cone to protect it.
    stage(*set_up,catcher,pose(1.75,4.04,0))
    trial("save",4.4,[pop,gust+[(2.24,"E()")],[(1.14,"E()"),(2.28,"E(true)")],[(.4,"E()"),(3.1,"E()")]])
    stage(*set_up,catcher,pose(1.75,4.04,0))
    trial("relay",5,[pop,receive,toss,[(.4,"E()"),(3.9,"E()")]])
    # Four-way co-push on the flat, then a different division of roles.
    stage(*(pose(-1.9-math.sqrt(1.38**2-d**2),2.1+d,90) for d in (-1.02,-.34,.34,1.02)))
    trial("four",5.5,[[ (.4,drive(90)),(2.01,STOP)]]*4)
    # Two bracing defenders. Compare releasing movement with actually leaving the lane.
    stage(pose(-3.28,2.1,90), pose(-.52,2.1,-90),pose(-3.07,2.83,90),pose(-.73,2.83,-90))
    trial("contest",5.5,[[ (.4,drive(a)),(t,STOP)] for a,t in [(90,3.4),(-90,2.2),(90,3.4),(-90,2.2)]])
    stage(pose(-3.28,2.1,90), pose(-.52,2.1,-90),pose(-3.07,2.83,90),pose(-.73,2.83,-90))
    trial("yield",5.5,[[(.4,drive(90)),(3.4,STOP)],[(.4,drive(-90)),(2.2,drive(180)),(2.84,STOP)],
                       [(.4,drive(90)),(3.4,STOP)],[(.4,drive(-90)),(2.2,drive(0)),(2.84,STOP)]])

