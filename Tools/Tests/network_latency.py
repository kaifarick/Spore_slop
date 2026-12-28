"""NetworkPlayer tests over loopback. Simulate link conditions without changing the app or OS."""

import heapq
import json
import math
import random
import select
import socket
import statistics
import threading
import time

from pickup_contention import FREE


LOCAL = "127.0.0.1"
# Added round trip, one-way jitter and independent loss probability per datagram.
PROFILES = [(0, 0, 0), (80, 0, 0), (115, 6, .015), (140, 10, .02)]


class Link:
    """One local client, one local Unity host. Never listens on a LAN interface."""

    def __init__(self, port):
        self.server = LOCAL, port
        self.client = None
        self.drop_next = None
        self.socket = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        self.socket.bind((LOCAL, 0))
        self.port = self.socket.getsockname()[1]
        self.stop = threading.Event()
        self.thread = threading.Thread(target=self.forward, daemon=True)
        self.configure(PROFILES[0])

    def configure(self, profile):
        self.delay, self.jitter, self.loss = profile
        self.count, self.lost = 0, 0

    def __enter__(self):
        self.thread.start()
        return self

    def __exit__(self, *_):
        self.stop.set()
        self.thread.join()
        self.socket.close()

    def forward(self):
        rng = random.Random(127)
        pending = []
        while not self.stop.is_set():
            now = time.monotonic()
            while pending and pending[0][0] <= now:
                _, addr, data = heapq.heappop(pending)
                self.socket.sendto(data, addr)
            wait = min(.02, max(0, pending[0][0] - now)) if pending else .02
            if not select.select([self.socket], [], [], wait)[0]:
                continue
            data, peer = self.socket.recvfrom(65535)
            if peer[0] != LOCAL:
                continue
            if self.client is None and peer != self.server:
                self.client = peer
            if peer not in (self.server, self.client) or self.client is None:
                continue
            self.count += 1
            marked = self.drop_next and peer == self.client and self.drop_next.exists()
            if marked:
                self.drop_next.unlink()
            if marked or rng.random() < self.loss:
                self.lost += 1
                continue
            lag = self.delay / 2 + rng.uniform(-self.jitter, self.jitter)
            target = self.client if peer == self.server else self.server
            heapq.heappush(pending, (time.monotonic() + lag / 1000, target, data))


NET = """
UnityEngine.Application.targetFrameRate=60;
var netType=System.Type.GetType("Unity.Netcode.NetworkManager, Unity.Netcode.Runtime",true);
var net=netType.GetProperty("Singleton").GetValue(null);
var tr=((UnityEngine.Component)net).GetComponent("UnityTransport");
"""

SETUP = NET + """
tr.GetType().GetMethods().Single(m=>m.Name=="SetConnectionData" &&
    m.GetParameters()[0].ParameterType==typeof(string)).Invoke(tr,
    new object[]{"127.0.0.1",(ushort)PORT,"127.0.0.1"});
return netType.GetMethod("METHOD").Invoke(net,null);
"""

COMMON = NET + """
var type=System.Type.GetType("SporeSlop.NetworkPlay.NetworkPlayerController, Assembly-CSharp",true);
var flags=System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var actors=UnityEngine.Object.FindObjectsByType(type,UnityEngine.FindObjectsSortMode.None)
    // Despawn precedes end-of-frame destruction when rebirth replaces this controller.
    .Cast<UnityEngine.MonoBehaviour>().Where(a=>(bool)type.GetProperty("IsSpawned").GetValue(a))
    .OrderBy(a=>(ulong)type.GetProperty("OwnerClientId").GetValue(a)).ToArray();
var me=actors.SingleOrDefault(a=>(bool)type.GetProperty("IsLocalPlayer").GetValue(a));
var move=type.GetMethod("RequestMove",flags) ?? type.GetMethod("MoveRpc",flags);
var grab=type.GetMethod("GrabRpc",flags);
void Move(float x,float z,bool sprint=false,bool jump=false) =>
    move.Invoke(me,new object[]{new UnityEngine.Vector2(x,z),sprint,jump});
var forageType=System.Type.GetType("SporeSlop.NetworkPlay.NetworkForage, Assembly-CSharp",true);
var forage=UnityEngine.Object.FindFirstObjectByType(forageType);
var fruit=forage==null ? null : (UnityEngine.Component)forageType.GetProperty("Target").GetValue(forage);
string Holder()=>fruit.GetType().GetProperty("HolderClientId").GetValue(fruit).ToString();
"""

STATE = COMMON + """
if (me==null || fruit==null) return "loading";
var xyz=actors.Select(a=>a.transform.position.ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
return string.Join("|",actors.Length,Holder(),fruit.GetType().GetProperty("NetworkObjectId").GetValue(fruit),
    fruit.transform.position.ToString("F3",System.Globalization.CultureInfo.InvariantCulture),
    string.Join(";",xyz),string.Join(",",actors.Select(a=>a.GetComponent("LedgeRescue"))
    .Select(r=>r.GetType().GetProperty("Phase").GetValue(r))),fruit.GetComponent<UnityEngine.Collider>().enabled);
"""

MOTION = COMMON + """
var visual=me.transform.Find("Visual");
var target=me.transform.Find("CameraTarget");
var anim=me.GetComponentInChildren<UnityEngine.Animator>();
var measure=tr.GetType().GetMethod("GetCurrentRtt");
var trace=new System.Text.StringBuilder();
double Now()=>UnityEngine.Time.realtimeSinceStartupAsDouble;
var inv=System.Globalization.CultureInfo.InvariantCulture;
System.Collections.IEnumerator Record() {
    yield return new UnityEngine.WaitForSeconds(.4f);
    double zero=Now();
    for(int trial=0;trial<4;trial++){
        int phase=-1;
        double begin=Now();
        while(Now()-begin<2.2){
            double t=Now()-begin;
            int next=t<.52?0:t<1.06?1:2;
            if(phase!=next) {
                phase=next;
                if(DROP && phase==1) System.IO.File.WriteAllText(OUTPUT+".drop","");
                Move(0,phase==0?(trial%2==0?1:-1):0,trial>=2,phase==2);
            }
            var root=me.transform.position;
            var shown=visual.position;
            trace.AppendLine(string.Join(" ",trial,phase,(Now()-zero).ToString("F5",inv),
                root.z.ToString("F5",inv),shown.z.ToString("F5",inv),target.position.z.ToString("F5",inv),
                root.y.ToString("F5",inv),shown.y.ToString("F5",inv),anim.GetFloat("Speed").ToString("F3",inv),
                measure.Invoke(tr,new object[]{0UL})));
            yield return null;
        }
    }
    System.IO.File.WriteAllText(OUTPUT,trace.ToString());
}
me.StartCoroutine(Record());
return true;
"""


def summarize(trace):
    data = [list(map(float, s.split())) for s in trace.splitlines()]
    result = {"rtt_ms": statistics.median(row[9] for row in data), "frames": len(data)}
    samples = []
    for trial in range(4):
        rows = [r for r in data if r[0] == trial]
        def onset(column, phase, threshold):
            seq = [r for r in rows if r[1] == phase]
            return next((round((r[2] - seq[0][2])*1000) for r in seq
                         if abs(r[column] - seq[0][column]) > threshold), None)
        first, end = rows[0], rows[-1]
        peak = max(row[6] for row in rows) - first[6]
        shown_peak = max(row[7] for row in rows) - first[7]
        release = next(r for r in rows if r[1] == 1)
        settled = next(r for r in rows if r[1] >= 1 and abs(end[3] - r[3]) < .02)
        distance = abs(end[3] - first[3])
        samples.append(dict(root=onset(3, 0, .01), visible=onset(4, 0, .01), camera=onset(5, 0, .01),
                            stop_ms=round(1000 * (settled[2] - release[2])),
                            stop_m=round(abs(end[3] - release[3]), 3),
                            lead=round(max(abs(r[3] - r[4]) for r in rows), 3),
                            lift=round(max(abs(r[6] - r[7]) for r in rows), 3),
                            backstep=round(max((a[4] - b[4]) * (-1)**trial for a,b in zip(rows,rows[1:])), 3),
                            root_jump=onset(6, 2, .03), jump=onset(7, 2, .03), speed=onset(8, 0, .1), distance=round(distance, 3),
                            apex=round(peak, 3), shown_apex=round(shown_peak, 3),
                            residual=round(max(abs(end[4]-end[3]), abs(end[5]-end[3]), abs(end[7]-end[6])), 3)))
    for k in samples[0]:
        result[k] = [s[k] for s in samples]
    return result


PLACE = COMMON + """
var right=UnityEngine.Vector3.right;
var forward=UnityEngine.Vector3.forward;
void Place(int i,float x,float y,float z,UnityEngine.Vector3 dir){
    var m=actors[i].GetComponent("PlayerMovement");
    m.GetType().GetMethod("ResetState").Invoke(m,new object[]{new UnityEngine.Vector3(x,y,z),
        UnityEngine.Quaternion.LookRotation(dir),true,null});
}
void Seed(float x,float y,float z) {
    var rb=fruit.GetComponent<UnityEngine.Rigidbody>();
    rb.position=new UnityEngine.Vector3(x,y,z);
    rb.linearVelocity=rb.angularVelocity=UnityEngine.Vector3.zero;
    rb.WakeUp();
}
"""

INTERACT = COMMON + "grab.Invoke(me,new object[]{false});return true;"

CATCH = COMMON + """
System.Collections.IEnumerator Receive(){
    double deadline=UnityEngine.Time.realtimeSinceStartupAsDouble+8;
    while(Holder()!=ulong.MaxValue.ToString()){
        if(UnityEngine.Time.realtimeSinceStartupAsDouble>=deadline) yield break;
        yield return null;
    }
    grab.Invoke(me,new object[]{false});
}
me.StartCoroutine(Receive());
return true;
"""

RESCUE = COMMON + """
string Phase(UnityEngine.Component a){
    var r=a.GetComponent("LedgeRescue");
    return r.GetType().GetProperty("Phase").GetValue(r).ToString();
}
System.Collections.IEnumerator Bump(){
    var trace=new System.Text.StringBuilder();
    yield return new UnityEngine.WaitForSeconds(.4f);
    var start=UnityEngine.Time.realtimeSinceStartupAsDouble;
    bool stopped=false,attempted=false;
    bool experiment=((UnityEngine.Behaviour)me.GetComponent("LedgeRescue")).enabled;
    var startPosition=actors[0].transform.position;
    bool bumped=false;
    trace.AppendLine(experiment?"rescue enabled":"rescue disabled");
    string last="";
    Move(0,-1,true);
    while(true){
        var t=UnityEngine.Time.realtimeSinceStartupAsDouble-start;
        if(!stopped && t>=.5){Move(0,0);stopped=true;}
        string state=Phase(actors[0])+"/"+Phase(me);
        if(!bumped && UnityEngine.Vector3.Distance(startPosition,actors[0].transform.position)>.04f){
            trace.AppendLine("bumped");
            bumped=true;
        }
        if(state!=last){
            trace.AppendLine($"{t:F2} {state} {actors[0].transform.position:F2} {me.transform.position:F2}");
            last=state;
        }
        if(!attempted && Phase(actors[0])=="Hanging"){
            grab.Invoke(me,new object[]{false});
            attempted=true;
        }
        if(t>5 || (attempted && state=="Free/Free") || (!experiment && bumped && t>1.8))break;
        yield return null;
    }
    System.IO.File.WriteAllText(OUTPUT,trace.ToString());
}
me.StartCoroutine(Bump());
return true;
"""


def xyz(s):
    return tuple(map(float,s.strip("()").split(",")))


def race(call, peers, work):
    # Arm both owners first so CLI compilation time cannot decide the winner.
    gate = work / "race.go"
    gate.unlink(missing_ok=True)
    for peer in peers:
        call(peer, COMMON + """
System.Collections.IEnumerator Race(){
    while(!System.IO.File.Exists(FLAG)) yield return null;
    grab.Invoke(me,new object[]{false});
}
me.StartCoroutine(Race());
return true;
""".replace("FLAG", json.dumps(str(gate))))
    gate.touch()


def group_motion(work, peers, call, until):
    # Four parallel lanes away from the prop and spores. Fire all inputs on the same local gate.
    call("host", PLACE + """
for(int i=0;i<4;i++) Place(i,-2.4f+1.6f*i,1.08f,1,forward);
return true;
""")
    gate = work / "run.go"
    for peer in peers:
        call(peer, COMMON + """
System.Collections.IEnumerator Jog(){
    while(!System.IO.File.Exists(FLAG)) yield return null;
    Move(0,1);
    yield return new UnityEngine.WaitForSeconds(.4f);
    Move(0,0);
    yield return new UnityEngine.WaitForSeconds(.45f);
    Move(0,0,false,true);
    var samples=new System.Collections.Generic.List<ulong>();
    var measure=tr.GetType().GetMethod("GetCurrentRtt");
    float peak=0;
    for(int i=0;i<120;i++){
        if((bool)type.GetProperty("IsServer").GetValue(me)==false)
            samples.Add((ulong)measure.Invoke(tr,new object[]{0UL}));
        peak=UnityEngine.Mathf.Max(peak,me.transform.position.y);
        yield return null;
    }
    samples.Sort();
    System.IO.File.WriteAllText(OUTPUT,string.Join("|",samples.Count==0?0UL:samples[samples.Count/2],
        peak.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)));
}
me.StartCoroutine(Jog());
return true;
""".replace("FLAG", json.dumps(str(gate))).replace("OUTPUT", json.dumps(str(work / (peer+".run")))))
    gate.touch()
    samples = []
    positions = []
    for peer in peers:
        path = work / (peer+".run")
        until(path.exists, bool, peer+" motion")
        rtt, peak = path.read_text().split("|")
        assert 2.0 < float(peak) < 2.4, (peer, peak)
        samples.append((peer, int(rtt), float(peak)))
        roots = list(map(xyz, call(peer, STATE).split("|")[4].split(";")))
        assert len(roots) == 4 and all(2 < p[2] < 3.3 and abs(p[1]-1.08) < .05 for p in roots), roots
        positions.append(roots)
    error = max(math.dist(a, b) for view in positions[1:] for a,b in zip(positions[0],view))
    print("Four simultaneous jogs, stops and jumps (peer, RTT, peak y)", samples, "error", error, flush=True)
    assert error < .05, positions


def group(work, launch, call, until, port, guest):
    peers = ["host", "guest", "extra1", "extra2"]
    with Link(port) as second, Link(port) as third:
        links = [guest, second, third]
        for i, link in enumerate(links):
            link.configure((115, 6, .015))
            if i:
                name = peers[i+1]
                launch(name)
                assert call(name, SETUP.replace("PORT", str(link.port)).replace("METHOD", "StartClient"))
                until(lambda: call(name, STATE), lambda s: s.startswith(str(i+2)+"|"), "late join")

        def confirm(allowed):
            positions = []
            for name in peers:
                s = until(lambda: call(name, STATE).split("|"),
                          lambda s: s[0] == str(len(peers)) and s[1] in allowed and s[2] == item and
                          (s[6] == "True") == (s[1] == FREE), "group " + name)
                allowed = [s[1]]
                positions.append(xyz(s[3]))
            if s[1] == FREE:
                assert all(math.dist(p,positions[0]) < .06 for p in positions), positions
            return s[1]

        group_motion(work, peers, call, until)
        item = call("host", STATE).split("|")[2]
        call("host", PLACE + """
Place(0,-3,1.08f,2,right); Place(1,-.68f,1.08f,2,right);
Place(2,.68f,1.08f,2,-right); Place(3,3,1.08f,2,-right);
Seed(0,.4f,2);
return true;
""")
        time.sleep(1)
        confirm([FREE])
        rtt = [call(name, NET+'return tr.GetType().GetMethod("GetCurrentRtt").Invoke(tr,new object[]{0UL}).ToString();')
               for name in peers[1:]]
        race(call, peers[1:3], work)
        winner = peers[int(confirm(["1", "2"]))]
        print("Four players, RTT", rtt, "winner", winner, "item", item, flush=True)
        call(winner, NET + 'netType.GetMethod("Shutdown").Invoke(net,new object[]{false});return true;')
        peers.remove(winner)
        time.sleep(2)
        confirm([FREE])
        # Walk-up placement uses the actual resting position of the original item.
        call("host", PLACE + """
var p=fruit.transform.position;
Place(1,4,1.08f,2,-right);
Place(0,p.x-.68f,1.08f,p.z,right);
return true;
""")
        time.sleep(.5)
        call("host", INTERACT)
        confirm(["0"])
        call("host", PLACE + "Place(0,-2,1.08f,-3.8f,right);return true;")
        time.sleep(.6)
        call("host", INTERACT)
        time.sleep(1.5)
        confirm([FREE])
        print("Three survivors, disconnected holder released", item, "recovered and dropped at home", flush=True)

        # Only the disposable players opt into the dormant return experiment.
        for name in peers:
            call(name, NET + '((UnityEngine.Behaviour)((UnityEngine.Component)net).GetComponent("ForageRoute")).enabled=true;return true;')
        call("host", PLACE + """
var p=fruit.transform.position;
Place(0,p.x-.68f,1.08f,p.z,right);
return true;
""")
        call("host", INTERACT)
        confirm(["0"])
        call("host", COMMON + "for(int i=0;i<2;i++) grab.Invoke(me,new object[]{false});return true;")
        for peer in peers:
            until(lambda: call(peer, COMMON + """
var run=UnityEngine.GameObject.Find("NetworkForage(Clone)").GetComponent("NetworkForage");
return string.Join("|",run.GetType().GetProperty("Delivered").GetValue(run),fruit==null);
"""), lambda s:s=="1|True", "exactly one credit on " + peer, timeout=8)
        print("Optional deposit counted once",[(link.lost,link.count) for link in links],flush=True)


def interactions(call, state, until, work, item):
    def arrange(code):
        call("host", PLACE + code + "UnityEngine.Physics.SyncTransforms();return true;")
        time.sleep(.65)

    def verify(expected):
        for peer in ("host", "guest"):
            s = until(lambda: state(peer), lambda s: s[1] in expected and s[2] == item and
                    (s[6] == "True") == (s[1] == FREE), peer + " holder " + str(expected), timeout=9)
            expected = [s[1]]
        return s

    arrange("Place(0,-.68f,1.08f,2,right); Place(1,.68f,1.08f,2,-right); Seed(0,.4f,2);")
    race(call, ("guest", "host"), work)
    winner = verify(["0", "1"])[1]
    call(("host", "guest")[int(winner)], INTERACT)
    verify([FREE])
    print("Race and drop", winner, item, flush=True)
    arrange("Place(0,15.55f,3.08f,0,right); Place(1,20,3.08f,0,-right); Seed(19.32f,2.38f,0);")
    call("guest", INTERACT)
    verify(["1"])
    arrange("Place(1,19.05f,3.08f,0,-right);")
    for a, b, who in [("guest", "host", "0"), ("host", "guest", "1")]:
        call(b, CATCH)
        call(a, COMMON + "grab.Invoke(me, new object[]{true});return true;")
        verify([who])
        print("Caught", b, item, flush=True)
    call("guest", INTERACT)
    verify([FREE])
    arrange("Place(0,3,1.08f,-6.24f,forward);Place(1,3,1.08f,-3.5f,-forward);Seed(0,.4f,2);")
    file = work / "rescue.txt"
    file.unlink(missing_ok=True)
    call("guest", RESCUE.replace("OUTPUT", json.dumps(str(file))))
    until(file.exists, bool, "rescue")
    trace = file.read_text()
    print("Ledge bump", trace, flush=True)
    assert "bumped" in trace, trace
    experiment = trace.startswith("rescue enabled")
    if experiment:
        assert "Hanging" in trace and "Helping" in trace, trace
    else:
        phases = [line.split()[1] for line in trace.splitlines() if "/" in line]
        assert phases == ["Free/Free"], trace
    time.sleep(.5)
    verify([FREE])
    roots = []
    for peer in ("host", "guest"):
        s = state(peer)
        assert s[5] == "Free,Free", s
        roots.append(list(map(xyz, s[4].split(";"))))
    if experiment:
        assert all(v[1] > .95 and v[2] > -6.5 for v in roots[0]), roots
    assert all(math.dist(a, b) < .05 for a, b in zip(*roots)), roots


def gap(work, call, until, state):
    # The guest decides from the displayed position. The host checks real takeoff and landing.
    call("host", PLACE + "Place(1,12.9f,3.08f,0,right);return true;")
    time.sleep(.8)
    # Record when the jump reaches the authority, including presses that expired at the lip.
    host_trace = work / "takeoff.txt"
    host_trace.unlink(missing_ok=True)
    call("host", COMMON + """
var actor=actors[1];
var lastJump=type.GetField("_receivedJump",flags);
var before=lastJump.GetValue(actor);
var mover=actor.GetComponent("PlayerMovement");
var grace=mover.GetType().GetField("_ledgeGraceUntil",flags);
System.Collections.IEnumerator Record(){
    float until=UnityEngine.Time.time+12;
    while(lastJump.GetValue(actor).Equals(before) && UnityEngine.Time.time<until)yield return null;
    var rtt=tr.GetType().GetMethod("GetCurrentRtt").Invoke(tr,new object[]{1UL});
    string outcome=float.IsNegativeInfinity((float)grace.GetValue(mover))?"consumed":"expired";
    System.IO.File.WriteAllText(OUTPUT,$"host {actor.transform.position:F3} grace={outcome} RTT={rtt}");
}
me.StartCoroutine(Record());
return true;
""".replace("OUTPUT", json.dumps(str(host_trace))))
    path = work / "gap.txt"
    path.unlink(missing_ok=True)
    call("guest", COMMON + """
System.Collections.IEnumerator Cross(){
    yield return new UnityEngine.WaitForSeconds(.4f);
    var visual=me.transform.Find("Visual");
    float start=UnityEngine.Time.time, peak=0, takeoff=0;
    bool stopped=false;
    Move(1,0,true);
    while(UnityEngine.Time.time-start < 2.8f){
        float x=visual.position.x;
        if(takeoff==0 && x>=15.25f){
            takeoff=x;
            Move(1,0,true,true);
        }
        if(!stopped && x>=18.7f){
            Move(0,0);
            stopped=true;
        }
        peak=UnityEngine.Mathf.Max(peak,me.transform.position.y);
        yield return null;
    }
    Move(0,0);
    System.IO.File.WriteAllText(OUTPUT,string.Join("|",takeoff.ToString("F3",System.Globalization.CultureInfo.InvariantCulture),
        peak.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)));
}
me.StartCoroutine(Cross());
return true;
""".replace("OUTPUT", json.dumps(str(path))))
    until(path.exists, bool, "cross gap")
    print(host_trace.read_text() if host_trace.exists() else "No jump arrived", flush=True)
    takeoff, peak = map(float, path.read_text().split("|"))
    roots = [xyz(state(peer)[4].split(";")[1]) for peer in ("host", "guest")]
    print("Gap, displayed x at command", takeoff, "peak y", peak, "final", roots, flush=True)
    assert 15.25 <= takeoff < 16 and peak > 3.9, roots
    assert math.dist(*roots) < .05 and roots[0][0] > 18.6 and roots[0][1] > 2.95, roots


def check_latency(work, launch, evaluate, until, mode):
    def call(peer, code):
        (work / "link.cs").write_text(code)
        return evaluate(peer, "link")

    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as probe:
        probe.bind((LOCAL, 0))
        port = probe.getsockname()[1]
    with Link(port) as link:
        for name, at, method in [("host", port, "StartHost"), ("guest", link.port, "StartClient")]:
            launch(name)
            started = call(name, SETUP.replace("PORT", str(at)).replace("METHOD", method))
            assert started, name

        def state(peer):
            return call(peer, STATE).split("|")
        for peer in ("host", "guest"):
            until(lambda: state(peer), lambda s: s[0] == "2", peer + " spawn")
        profiles = [] if mode in ("group", "stop") else list(PROFILES)
        if mode in ("all", "stop"):
            profiles.append((115, 0, 0))
        for profile in profiles:
            drop_stop = profile == (115, 0, 0)
            link.configure(profile)
            time.sleep(1.3)
            print("Link", profile, flush=True)
            if mode in ("motion", "all", "stop"):
                call("host", PLACE + "Place(0,-2,1.08f,0,right);Place(1,1.5f,1.08f,0,-right);return true;")
                time.sleep(.65)
                file = work / "motion.csv"
                file.unlink(missing_ok=True)
                if drop_stop:
                    link.drop_next = work / "motion.csv.drop"
                call("guest", MOTION.replace("OUTPUT", json.dumps(str(file))).replace("DROP", str(drop_stop).lower()))
                until(file.exists, bool, "guest motion")
                result = summarize(file.read_text())
                print("Motion", json.dumps(result), flush=True)
                assert all(.9 < x < 1.4 for x in result["apex"]), result
                assert max(result["residual"]) < .04, result
                assert max(result["lead"]) <= .25 and max(result["lift"]) <= .32, result
                assert all(abs(a - b) < .02 for a, b in zip(result["apex"],result["shown_apex"])), result
                assert all(1.35 < x < 2.7 for x in result["distance"][:2]), result
                assert all(2.6 < x < 4.3 for x in result["distance"][2:]), result
                for metric in ("visible", "camera", "jump", "speed"):
                    assert all(x is not None and 0 <= x < 100 for x in result[metric]), result
                assert max(result["stop_ms"]) < 620, result
                roots = [xyz(state(peer)[4].split(";")[1]) for peer in ("host", "guest")]
                assert math.dist(*roots) < .05, roots
            if drop_stop:
                assert link.lost == 4, link.lost
                link.drop_next = None
                print("Forced drops", link.lost, flush=True)
                continue
            if mode in ("interactions", "all"):
                interactions(call, state, until, work, state("host")[2])
            if mode in ("gap", "all"):
                gap(work, call, until, state)
            print("Datagrams", link.count, "dropped", link.lost, flush=True)
        if mode in ("group", "all"):
            group(work, launch, call, until, port, link)
