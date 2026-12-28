"""Roll from the nest, compare the fallen cones, then interrupt a remote pick-up."""
import math
import socket
import time

from network_boulder import STONE
from network_latency import COMMON, INTERACT, LOCAL, PLACE, PROFILES, SETUP, Link
from pickup_contention import FREE

CONES = """
var kind=System.Type.GetType("SporeSlop.NetworkPlay.SaltCone, Assembly-CSharp",true);
var cones=UnityEngine.Object.FindObjectsByType(kind,UnityEngine.FindObjectsSortMode.None)
    .Cast<UnityEngine.Component>().OrderBy(c=>(ulong)kind.GetProperty("NetworkObjectId").GetValue(c)).ToArray();
if(me==null || cones.Length!=3) return "loading";
"""

OBSERVE = COMMON + CONES + """
return actors.Length+";"+string.Join(";",cones.Select(c=>{
    var p=c.transform.position;
    var prop=c.GetComponent("NetworkGrabbable");
    return string.Join("|",kind.GetProperty("NetworkObjectId").GetValue(c),p.x,p.y,p.z,c.transform.up.y,
        prop.GetType().GetProperty("HolderClientId").GetValue(prop),c.GetComponent<UnityEngine.Collider>().enabled);
}));
"""

PUSH = PLACE + STONE + """
var p=body.position;
Place(0,p.x-1f,1.08f,p.z-1f,right+forward);
Place(1,4.2f,1.08f,5f,-right);
UnityEngine.Physics.SyncTransforms();
System.Collections.IEnumerator Push(){
    yield return new UnityEngine.WaitForSeconds(.4f);
    Move(.7071f,.7071f);
    yield return new UnityEngine.WaitForSeconds(2.68f);
    Move(0,0);
}
me.StartCoroutine(Push());
return "pushing";
"""

APPROACH = PLACE + CONES + """
var pos=cones[2].transform.position;
Place(INDEX,pos.x+.63f,1.08f,pos.z,-right);
UnityEngine.Physics.SyncTransforms();
return "ready";
"""


def check_cones(work, launch, evaluate, until, stop):
    def call(peer, source):
        (work / "cones.cs").write_text(source)
        return evaluate(peer, "cones")

    def read(peer):
        parts = call(peer, OBSERVE).split(";")
        return parts[0], [p.split("|") for p in parts[1:]]

    def position(row):
        return tuple(map(float, row[1:4]))

    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as probe:
        probe.bind((LOCAL, 0))
        port = probe.getsockname()[1]
    with Link(port) as link:
        peers = ("host", "guest")
        processes = {}
        for peer, at, method in zip(peers, (port, link.port), ("StartHost", "StartClient")):
            processes[peer] = launch(peer)
            assert call(peer, SETUP.replace("PORT", str(at)).replace("METHOD", method))
        for peer in peers:
            until(lambda: read(peer), lambda s: s[0] == "2" and len(s[1]) == 3, peer + " spawn")
        initial = read("host")[1]
        link.configure(PROFILES[-1])
        assert call("host", PUSH) == "pushing"
        time.sleep(6)
        host, guest = (read(p)[1] for p in peers)
        error = max(math.dist(position(h), position(g)) for h, g in zip(host, guest))
        print("profile", PROFILES[-1], "host", host, "guest", guest, "max error", round(error, 4))
        assert error < .1 and len({c[0] for c in host}) == 3
        for start, h, g in zip(initial, host, guest):
            assert start[0] == h[0] == g[0] and h[5:] == g[5:] == [FREE, "True"]
            assert math.dist(position(start), position(h)) > .38
            assert abs(float(h[4]) - float(g[4])) < .1
        assert sum(float(c[4]) < .65 for c in host) >= 2

        def grip(peer, count, holder):
            def matches(state):
                return (state[0] == count and state[1][2][0] == host[2][0]
                        and state[1][2][5:] == [holder, str(holder == FREE)])
            print(peer, until(lambda: read(peer), matches, peer + " grip " + holder)[1][2])

        def take(peer, index):
            assert call("host", APPROACH.replace("INDEX", str(index))) == "ready"
            time.sleep(.5)
            assert call(peer, INTERACT)

        take("guest", 1)
        for peer in peers:
            grip(peer, "2", "1")
        # The grip update can arrive before interpolation lifts the remote body.
        time.sleep(.8)
        lifted = [read(p)[1][2] for p in peers]
        assert all(row[5:] == ["1", "False"] and float(row[2]) > 1 for row in lifted), lifted
        assert math.dist(*map(position, lifted)) < .1, lifted
        print("lifted", lifted)
        assert call("guest", INTERACT)
        for peer in peers:
            grip(peer, "2", FREE)
        time.sleep(1.2)
        standing = [read(p)[1][2] for p in peers]
        print("replanted", standing)
        assert all(float(row[4]) > .98 and abs(float(row[2]) - .4) < .04 for row in standing)
        assert call("guest", INTERACT)
        for peer in peers:
            grip(peer, "2", "1")
        stop(processes["guest"])
        grip("host", "1", FREE)
        time.sleep(.9)
        take("host", 0)
        grip("host", "1", "0")
        print("lost packets", link.lost)
