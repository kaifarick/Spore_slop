"""Run NetworkPlayer in three local processes without controlling desktop windows."""
from concurrent.futures import ThreadPoolExecutor

from pickup_contention import stop

# Choose through the same local preference used by the two menu shortcuts.
SELECT_FORM = """
var session=((UnityEngine.Component)net).GetComponent("PickupSession");
var binding=System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var profiles=session.GetType().GetProperty("Profiles",binding).GetValue(session);
profiles.GetType().GetMethod("SelectFounder",binding).Invoke(profiles,new object[]{INDEX});
"""


ACTORS = """
// Pace the headless players while the runtime compiles the next fixture command.
UnityEngine.Application.targetFrameRate=60;
var type=System.Type.GetType("SporeSlop.NetworkPlay.NetworkGenes, Assembly-CSharp",true);
var actors=UnityEngine.Object.FindObjectsByType(type,UnityEngine.FindObjectsSortMode.None)
    .Cast<UnityEngine.Component>().OrderBy(a=>(ulong)type.GetProperty("OwnerClientId").GetValue(a)).ToArray();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var spore=System.Type.GetType("SporeSlop.Interaction.Evolugen, Assembly-CSharp",true);
var pods=UnityEngine.Object.FindObjectsByType(spore,UnityEngine.FindObjectsSortMode.None)
    .Cast<UnityEngine.Component>().OrderByDescending(c=>c.transform.position.z).ToArray();
var source=pods.FirstOrDefault();
"""

READ = ACTORS + """
var parts=new System.Collections.Generic.List<string>();
foreach(var a in actors){
    var skin=a.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>().Single(s=>s.enabled && s.name=="Plyukh Skin");
    bool Shape(string name)=>skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex(name))>99;
    var mounts=a.GetComponentsInChildren<UnityEngine.Transform>(true);
    bool Grown(string name)=>mounts.Any(m=>m.name==name && m.gameObject.activeInHierarchy && m.localScale.x>.99f);
    var copies = type.GetField("_copies",flags).GetValue(a);
    var move=a.GetComponent("PlayerMovement");
    float Stat(string name)=>(float)move.GetType().GetProperty(name).GetValue(move);
    var grab=a.GetComponent("PlayerGrab");
    var sound=mounts.Single(m=>m.name=="Plyukh Body").GetComponent<UnityEngine.AudioSource>().clip;
    int cue=sound==null?0:System.Array.IndexOf(new[]{"","GrowArms","GrowGills","GrowBelly","GrowFins","GrowPlates"},sound.name);
    var gait=skin.GetComponentInParent<UnityEngine.Animator>().GetComponent("PlyukhGait");
    var pose=gait.GetType().GetField("mutation",flags).GetValue(gait);
    bool combinedGait=(float)pose.GetType().GetProperty("Width").GetValue(pose)>.03f &&
        (float)pose.GetType().GetProperty("Lift").GetValue(pose)>.07f;
    int traits=(Shape("ForearmL") && Shape("ForearmR")?1:0) | (Shape("GillFan")?2:0) |
        (Shape("Girth")?4:0) | (Grown("Left fin") && Grown("Right fin")?8:0) | (Grown("Back plates")?16:0);
    var look=gait.GetComponent("PlyukhAppearance");
    var size=(UnityEngine.Vector4)look.GetType().GetProperty("SizeDelta",flags).GetValue(look);
    bool Settled(float x, float plus, float minus)=>System.Math.Abs(x-(x>0?plus:minus))<.001f;
    traits |= (Settled(size.x,.30f,-.2f)?32:0) | (Settled(size.y,.16f,-.12f)?64:0)
        | (Settled(size.z,.29f,-.19f)?128:0) | (Settled(size.w,.34f,-.19f)?256:0);
    bool combined=UnityEngine.Mathf.Abs(Stat("JumpHeight")-1.17f)<.005f;
    int stats=((float)grab.GetType().GetProperty("ThrowSpeed").GetValue(grab)>7?1:0) |
        (Stat("SprintDrain")<12?2:0) | (Stat("JumpHeight")<1 || combined?4:0) |
        (Stat("SprintSpeed")>8 || combined?8:0) | (Stat("StaggerDistance")<.15f?16:0);
    parts.Add(string.Join(",",type.GetProperty("IsOwner").GetValue(a),
        type.GetProperty("OwnGenotype").GetValue(a)!=null,
        (ulong)copies.GetType().GetProperty("Value").GetValue(copies)!=0,
        traits,stats,
        source!=null && (UnityEngine.Transform)a.GetComponent("PlayerInteraction").GetType().GetProperty("CurrentTarget")
            .GetValue(a.GetComponent("PlayerInteraction"))==source.transform,
        cue>0?1<<(cue-1):0,combinedGait));
}
return pods.Length+"|"+string.Join("|",parts);
"""

# Use the host to arrange the fixture. The two owners still issue their own normal interaction RPCs.
def arrange(indices):
    return ACTORS + """
var origin=source.transform.position;
foreach(int i in new int[]{INDICES}){
    var a=actors[i];
    var motor=a.GetComponent<UnityEngine.CharacterController>();
    var dir=i==0?UnityEngine.Vector3.right:UnityEngine.Vector3.left;
    motor.enabled=false;
    a.transform.position=origin+UnityEngine.Vector3.up*1.08f-dir*.72f;
    a.transform.Find("Visual").rotation=UnityEngine.Quaternion.LookRotation(dir);
    motor.enabled=true;
}
UnityEngine.Physics.SyncTransforms();return true;
""".replace("INDICES", indices)


PRESS = ACTORS + """
var owner=actors.Single(a=>(bool)type.GetProperty("IsOwner").GetValue(a)).GetComponent("NetworkPlayerController");
owner.GetType().GetMethod("GrabRpc",flags).Invoke(owner,new object[]{false});
return true;
"""


def check_mutations(work, launch, evaluate, until):
    scripts = {"state": READ, "arrange": arrange("0,1"), "use": PRESS}
    for peer, method, index in (("host", "StartHost", 1), ("guest", "StartClient", 1),
                                ("observer", "StartClient", 0)):
        scripts[peer] = """
var t=System.Type.GetType("Unity.Netcode.NetworkManager, Unity.Netcode.Runtime",true);
var net=t.GetProperty("Singleton").GetValue(null);
""" + SELECT_FORM.replace("INDEX", str(index)) + """
return t.GetMethod("METHOD").Invoke(net,null);
""".replace("METHOD", method)
    for key, code in scripts.items():
        (work / f"genes_{key}.cs").write_text(code)

    def state(peer):
        source, *actors = evaluate(peer, "genes_state").split("|")
        return int(source), [tuple(int(token) if token.isdigit() else token == "True"
                                   for token in a.split(",")) for a in actors if a]

    launch("host")
    state("host")
    assert evaluate("host", "genes_host")
    until(lambda: state("host"), lambda s: s[0] == 5 and len(s[1]) == 1, "host spawn")
    guest = launch("guest")
    state("guest")
    assert evaluate("guest", "genes_guest")
    until(lambda: state("guest"), lambda s: s[0] == 5 and len(s[1]) == 2, "guest join")
    # Establish a purely visual first trait before the observer joins.
    (work / "proportion.cs").write_text(ACTORS + """
var pool=spore.GetField("randomPool",flags);
var trait=((System.Array)pool.GetValue(source)).Cast<UnityEngine.Object>().Single(o=>o.name=="LongArms");
var only=System.Array.CreateInstance(trait.GetType(),1);
only.SetValue(trait,0);
pool.SetValue(source,only);
return true;
""")
    assert evaluate("host", "proportion")
    evaluate("host", "genes_arrange")
    until(lambda: state("host"), lambda s: all(a[5] for a in s[1]), "two contenders face one spore")
    # Reach is rechecked on the host. A second request cannot double the dose.
    with ThreadPoolExecutor(max_workers=2) as pool:
        list(pool.map(lambda p: evaluate(p, "genes_use"), ("guest", "host")))
    evaluate("guest", "genes_use")
    ready = until(lambda: state("host"), lambda s: s[0] == 4 and any(a[3] for a in s[1]),
                  "one public mutation")
    winner = next(i for i, a in enumerate(ready[1]) if a[3])
    trait = ready[1][winner][3]
    assert trait == 32
    # The four cosmetic reactions reuse the original clips at different pitches.
    clips = {0: 0, 1: 1, 2: 2, 4: 4, 8: 8, 16: 16, 32: 1, 64: 8, 128: 2, 256: 16}
    # Warm the reflection probe and set the frame cap before connecting, so the first
    # script compilation doesn't block the receive loop during late-join replication.
    launch("observer")
    state("observer")
    assert evaluate("observer", "genes_observer")
    for peer in ("host", "guest", "observer"):
        _, actors = until(lambda: state(peer), lambda s: s[0] == 4 and len(s[1]) == 3 and s[1][winner][3] == trait,
                          f"{peer} sees the same mutated creature")
        assert sum(a[3] for a in actors) == trait
        for index, (own, readable, changed, visible, stats, _, cue, _) in enumerate(actors):
            assert own == readable, peer
            assert changed == (bool(visible) and (own or peer == "host")), (peer, index)
            # Late joins see the settled shape without hearing an earlier swallow.
            assert cue == (0 if peer == "observer" else clips[visible]), (peer, index, visible, cue)
            if peer == "host":
                assert stats == (visible & 31), (peer, stats, visible)
        print(peer, "trait", trait, "shape and access checks passed", flush=True)

    # Move the winner along the actual trail. Every peer must see the accumulated silhouette.
    (work / "genes_next.cs").write_text(arrange(str(winner)))
    # After the five authored pickups, reuse the trail for four more finds in this
    # temporary run. They are spawned from the original network prefab on the host.
    (work / "extra.cs").write_text(ACTORS + """
var session=actors[0].GetComponent("NetworkPlayerController");
var manager=(UnityEngine.Component)session.GetType().GetProperty("NetworkManager").GetValue(session);
var pickup=manager.GetComponent("PickupSession");
var prefab=(UnityEngine.Component)pickup.GetType().GetField("evolugenPrefab",flags).GetValue(pickup);
var points=(UnityEngine.Transform[])pickup.GetType().GetField("additionalEvolugenStarts",flags).GetValue(pickup);
foreach(var point in points.Take(4)){
    var pod=UnityEngine.Object.Instantiate(prefab,point.position,point.rotation);
    pod.GetType().GetMethod("Spawn").Invoke(pod,new object[]{true});
}
return points.Length>=4;
""")
    for step in range(8):
        if step == 4:
            assert evaluate("host", "extra")
        remaining = 3 - step % 4
        evaluate("host", "genes_next")
        until(lambda: state("host"), lambda s: s[1][winner][5], "winner faces next spore")
        evaluate(("host", "guest")[winner], "genes_use")
        _, actors = until(lambda: state("host"),
                          lambda s: s[0] == remaining and s[1][winner][3] != trait and
                          (s[1][winner][3] & 31) == s[1][winner][4],
                          "host applies one new trait")
        new = actors[winner][3]
        assert trait & new == trait and new ^ trait in clips, (trait, new)
        cue = clips[new ^ trait]
        assert actors[winner][6] == cue, (new, actors)
        trait = new
        print("Remaining", remaining, "traits", trait, flush=True)
    assert trait == 511
    for peer in ("guest", "observer"):
        _, actors = until(lambda: state(peer),
                          lambda s: s[0] == 0 and s[1][winner][3] == trait and s[1][winner][7],
                          f"{peer} sees all nine traits and combines the gait")
        assert actors[winner][6] == cue, (peer, actors)
        assert all(own == readable and changed == (own and bool(visible))
                   for own, readable, changed, visible, _, _, _, _ in actors)
    (work / "forms.cs").write_text(ACTORS + """
var winner=actors[WINNER];
var skin=winner.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>().Single(s=>s.name=="Plyukh Skin");
var tail=winner.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>().Single(s=>s.name=="Tail Fluke");
int Scale(string bone, int axis)=>UnityEngine.Mathf.RoundToInt(
    100 * skin.bones.Single(b=>b.name.EndsWith(":"+bone)).localScale[axis]);
if ((string)type.GetProperty("ModelId").GetValue(winner)!="grebnik" ||
    (string)type.GetProperty("ModelId").GetValue(actors[2])!="plyukh-ochre") return "";
return tail.bones.Length==3 && tail.enabled && skin.sharedMesh.name=="Grebnik" &&
    skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex("FanCrest"))>99
    ?string.Join(",",Scale("LeftArm",1),Scale("RightLeg",1),Scale("Head",0),Scale("Spine1",0)):"";
""".replace("WINNER", str(winner)))
    samples = [list(map(int, evaluate(peer, "forms").split(","))) for peer in ("host", "guest", "observer")]
    print("Signed limb and body scales in percent", samples, flush=True)
    for arm, leg, head, trunk in samples:
        assert arm in (80, 130) and head in (81, 129) and trunk in (81, 134), samples
        assert min(abs(leg - 88), abs(leg - 116)) <= 2, samples
    assert all(max(axis) - min(axis) <= 2 for axis in zip(*samples)), samples
    print("PASS all peers agree on all proportions, both models, crest and active three-bone tail", flush=True)
    stop(guest)
    until(lambda: state("host"), lambda s: s[0] == 0 and len(s[1]) == 2, "exit leaves sources spent", timeout=48)
    print("Consumed once, no respawn on guest departure", flush=True)
    for peer in ("host", "guest", "observer"):
        log = (work / f"{peer}.log").read_text(errors="replace")
        print(peer, "receive queue warnings", log.count("Receive queue is full"), flush=True)
