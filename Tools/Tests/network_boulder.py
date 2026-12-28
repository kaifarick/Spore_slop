"""Exercise the actual movement RPC, replicated push targets and one dynamic stone."""
import json
import math
import socket
import time
from contextlib import ExitStack

from network_latency import COMMON, LOCAL, PLACE, PROFILES, SETUP, Link


STONE = """
var stoneType=System.Type.GetType("SporeSlop.NetworkPlay.RollingStone, Assembly-CSharp",true);
var stones=UnityEngine.Object.FindObjectsByType(stoneType,UnityEngine.FindObjectsSortMode.None);
if (stones.Length!=1 || me==null) return "loading";
var stone=(UnityEngine.Component)stones[0];
var body=stone.GetComponent<UnityEngine.Rigidbody>();
bool Pressing(UnityEngine.Component player){
    var m=player.GetComponent("PlayerMovement");
    return (UnityEngine.Component)m.GetType().GetProperty("Pushing").GetValue(m)==stone;
}
"""

PROBE = COMMON + STONE + """
var p=body.transform.position;
return string.Join("|",stoneType.GetProperty("NetworkObjectId").GetValue(stone),
    body.isKinematic,actors.Length,actors.Count(Pressing),p.x,p.y,p.z);
"""

# Only the host stages a stationary stone above the guest on the main ramp.
RAMP = PLACE + STONE + """
Place(0,-2f,1.08f,0f,right);
Place(1,CATCH ? 7.5f : 6.3f,CATCH ? 1.59f : 1.2f,2.1f,CATCH ? right : -right);
body.position=new UnityEngine.Vector3(11.45f,2.77f,2.1f);
body.linearVelocity=body.angularVelocity=UnityEngine.Vector3.zero;
body.WakeUp();
UnityEngine.Physics.SyncTransforms();
return "rolling";
"""

GUARD = COMMON + STONE + """
var m=actors[1].GetComponent("PlayerMovement");
var anim=m.GetComponentInChildren<UnityEngine.Animator>().GetComponent("LocomotionBalance");
var braced=(UnityEngine.Component)m.GetType().GetProperty("Bracing").GetValue(m)==stone;
return string.Join("|",braced,anim.GetType().GetField("_kind",flags).GetValue(anim),
    actors[1].transform.position.x,body.transform.position.x);
"""

STEP_ASIDE = COMMON + """
System.Collections.IEnumerator Dodge(){
    Move(0,-1);
    yield return new UnityEngine.WaitForSeconds(.46f);
    Move(0,0);
}
me.StartCoroutine(Dodge());
return "stepping";
"""

# Reset the scene only between trials. Neither peer writes transforms during a push.
STAGE = PLACE + STONE + """
Move(0,0);
var f=(UnityEngine.Component)forage;
var start=f.transform.Find("Salt Bay/Boulder start");
var p=CLAY ? new UnityEngine.Vector3(-1.05f,.91f,3.35f) : start.position;
for (int i=0;i<actors.Length;i++){
    float z=OPPOSE ? 0f : (i-(actors.Length-1)*.5f)*(actors.Length==2?.78f:.68f);
    int sign=OPPOSE && i==1 ? -1 : 1;
    float x=UnityEngine.Mathf.Sqrt(1.38f*1.38f-z*z);
    Place(i,p.x-sign*x,1.08f,p.z+z,sign*right);
}
UnityEngine.Physics.SyncTransforms();
if(CLAY){
    body.linearVelocity=body.angularVelocity=UnityEngine.Vector3.zero;
    body.position=p;
    body.WakeUp();
}else stoneType.GetMethod("ReturnTo",flags).Invoke(stone,new object[]{start});
return "ready";
"""

TRIAL = COMMON + STONE + """
System.Collections.IEnumerator Push(){
    while(!System.IO.File.Exists(GATE)) yield return null;
    float start=UnityEngine.Time.time;
    Move(1,0);
    int matched=0,samples=0;
    while(UnityEngine.Time.time-start<PUSH_TIME){
        if(UnityEngine.Time.time-start>.55f){
            samples++;
            if(actors.All(Pressing)) matched++;
        }
        yield return null;
    }
    Move(0,0);
    System.IO.File.WriteAllText(RESULT,matched+" "+samples);
}
me.StartCoroutine(Push());
return "armed";
"""


def check_boulder(work, launch, evaluate, until, four, clay=False):
    def call(peer, source):
        (work / "boulder.cs").write_text(source)
        return evaluate(peer, "boulder")

    def read(peer):
        return call(peer, PROBE).split("|")

    def position(state):
        return tuple(map(float, state[4:]))

    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as probe:
        probe.bind((LOCAL, 0))
        port = probe.getsockname()[1]
    peers = ("host", "guest", "third", "fourth") if four else ("host", "guest")
    count = str(len(peers))
    with ExitStack() as stack:
        links = [stack.enter_context(Link(port)) for _ in peers[1:]]
        for name, at in zip(peers, [port] + [link.port for link in links]):
            method = "StartHost" if name == "host" else "StartClient"
            launch(name)
            assert call(name, SETUP.replace("PORT", str(at)).replace("METHOD", method))
        for peer in peers:
            until(lambda: read(peer), lambda s: len(s) == 7 and s[2] == count, peer + " spawn")
        stage = STAGE.replace("CLAY", str(clay).lower())
        trial = TRIAL.replace("PUSH_TIME", "1.02f" if clay else "1.6f")
        for profile in ([PROFILES[1]] if four else [PROFILES[0], PROFILES[1], PROFILES[-1]]):
            for link in links:
                link.configure(profile)
            assert call("host", stage.replace("OPPOSE", "false")) == "ready"
            gate = work / f"go{profile[0]}"
            results = {p: work / f"{p}{profile[0]}.push" for p in peers}
            for peer in peers:
                source = trial.replace("GATE", json.dumps(str(gate))).replace("RESULT", json.dumps(str(results[peer])))
                assert call(peer, source) == "armed"
            gate.touch()
            until(lambda: all(f.exists() and f.stat().st_size for f in results.values()), bool, "sample traces")
            counts = [tuple(map(int, f.read_text().split())) for f in results.values()]
            time.sleep(4)
            h, *guests = (read(p) for p in peers)
            error = max(math.dist(position(h), position(g)) for g in guests)
            print(profile, "joint frames", counts, "host", h, "guests", guests, "error", round(error, 3),
                  "dropped", sum(link.lost for link in links), flush=True)
            assert all(samples > 5 and joint >= .85 * samples for joint, samples in counts)
            assert h[1:4] == ["False", count, "0"]
            assert all(h[0] == g[0] and g[1:4] == ["True", count, "0"] for g in guests)
            x, _, z = position(h)
            if clay:
                assert 4.65 < x < 7 and abs(z - 3.35) < .75 and error < .09
            else:
                assert 2 < x < 6 and abs(z - 2.1) < .75 and error < .09
        if four or clay:
            return
        # Leave the adverse link active. Check authoritative contact and remote feedback.
        def guards():
            return [call(peer, GUARD).split("|") for peer in peers]

        assert call("host", RAMP.replace("CATCH", "true")) == "rolling"
        caught = until(guards, lambda rows: all(r[:2] == ["True", "Brace"] for r in rows), "guest braces")
        time.sleep(.65)
        held = guards()
        print("ramp catch", caught, "hold", held, flush=True)
        assert all(r[0] == "True" and 8.6 < float(r[3]) < 9.0 for r in held)
        assert abs(float(held[0][3]) - float(held[1][3])) < .08
        call("guest", STEP_ASIDE)
        released = until(guards, lambda rows: all(r[0] == "False" and float(r[3]) < 7.5 for r in rows),
                         "guest sidesteps and gravity resumes")
        assert call("host", RAMP.replace("CATCH", "false")) == "rolling"
        hit = until(guards, lambda rows: all(r[:2] == ["False", "Stumble"] and float(r[2]) < 6.18 for r in rows),
                    "guest stumbles on back hit")
        print("release", released, "back impact", hit, flush=True)
        # The guest opposes the host until disconnect. Only the host's contact survives.
        links[0].configure(PROFILES[1])
        call("host", stage.replace("OPPOSE", "true"))
        call("guest", COMMON + 'Move(-1,0);return "ready";')
        call("host", COMMON + 'Move(1,0);return "ready";')
        idle = until(lambda: read("host"), lambda s: s[3] == "2", "opposed push")
        time.sleep(.8)
        steady = read("host")
        assert steady[3] == "2" and math.dist(position(idle), position(steady)) < .16, (idle, steady)
        call("guest", COMMON + 'netType.GetMethod("Shutdown").Invoke(net,new object[]{false});return "bye";')
        alone = until(lambda: read("host"), lambda s: s[2:4] == ["1", "1"], "one pusher remains")
        time.sleep(.5)
        moving = read("host")
        call("host", COMMON + 'Move(0,0);return "done";')
        print("opposed", steady, "after exit", alone, moving, flush=True)
        assert position(moving)[0] > position(steady)[0] + .2 and moving[3] == "1"
