"""Three independent LAN profiles. Use --lineage in pickup_contention.py."""
import json
import socket
import uuid

from network_generations import NEST, PAIR, STATE, store_eggs
from network_latency import LOCAL, NET, SETUP
from network_mutations import SELECT_FORM
from pickup_contention import stop


def check_lineage(work, launch, evaluate, until):
    def call(peer, code):
        (work / "lineage.cs").write_text(code)
        return evaluate(peer, "lineage")

    def snapshot(peer, players, generation=None, eggs=None, action=None):
        def match(row):
            return (len(row) == 10 and row[2] == str(players)
                    and (generation is None or row[7] == str(generation))
                    and (eggs is None or row[9] == str(eggs))
                    and (action is None or row[0] == action))
        return until(lambda: call(peer, STATE).split("|"), match,
                     f"{peer} players={players} generation={generation} eggs={eggs} {action}", timeout=20)

    def launch_run(host, other=None):
        with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as probe:
            probe.bind((LOCAL, 0))
            port = probe.getsockname()[1]
        peers = {}
        for peer in ([host, other] if other else [host]):
            peers[peer] = launch(peer)
            if peer == "owner":
                # First entry as Longsnout. When the child returns choose the opposite base
                # for the next founder. The choice cannot alter the living child.
                choice = 1 if host == "parent" else 0
                if host == "owner":
                    choice = int(profile(peer)["active"]["model"] != "longsnout")
                assert call(peer, NET + SELECT_FORM.replace("INDEX", str(choice)) + "return true;")
            method = "StartHost" if peer == host else "StartClient"
            assert call(peer, SETUP.replace("PORT", str(port)).replace("METHOD", method))
            snapshot(peer, len(peers))
        if other:
            snapshot(host, 2)
        return peers

    def profile(peer):
        path = work / "profiles" / peer / "Plyukh/Local-1/lineage.json"
        return json.loads(path.read_text(encoding="utf-8"))

    def still_saved(before):
        # Only elapsed time may change during play, shutdown or a host handoff.
        after = profile("owner")
        previous_age = before["active"]["ageSeconds"]
        assert after["active"]["ageSeconds"] >= previous_age, (before, after)
        before["active"]["ageSeconds"] = after["active"]["ageSeconds"]
        assert after == before, (before, after)
        return True

    def press(peer, op):
        script = """
var use=gt.GetMethod("UseEgg",flags);
use.Invoke(mine,new[]{System.Enum.Parse(use.GetParameters()[0].ParameterType,"OP")});
return true;
"""
        if op == "F":
            script = 'gt.GetMethod("AnswerNest",flags).Invoke(mine,new object[]{false});return true;'
        assert call(peer, NEST + script.replace("OP", op))

    def conceive():
        snapshot("owner", 2, action="Invite")
        press("owner", "F")
        snapshot("parent", 2, action="Answer")
        press("parent", "F")
        snapshot("owner", 2, eggs=1)

    def mark(peer, index, trait="PowerArms"):
        # Restrict a spawned spore. The player still uses the normal host-validated E path.
        assert call(peer, NEST + PAIR + """
// The guest receives long arms, the host short. At conception both pass the
// changed copy and the second one wins. Profile reloads must never reroll it.
nt.GetField("_random",flags).SetValue(nest,new System.Random(15));
gt.GetField("_draws",flags).SetValue(Genes(INDEX),new System.Random(INDEX));
var st=System.Type.GetType("SporeSlop.Interaction.Evolugen, Assembly-CSharp",true);
var pod=UnityEngine.Object.FindObjectsByType(st,UnityEngine.FindObjectsSortMode.None)
    .Cast<UnityEngine.Component>().First(v=>v.gameObject.activeInHierarchy);
var pool=st.GetField("randomPool",flags);
var trait=((System.Array)pool.GetValue(pod)).Cast<UnityEngine.Object>().Single(o=>o.name=="TRAIT");
var only=System.Array.CreateInstance(trait.GetType(),1);
only.SetValue(trait,0);
pool.SetValue(pod,only);
pod.transform.position=actors[INDEX].transform.position+right*(INDEX==0?.66f:-.66f)-UnityEngine.Vector3.up*1.07f;
UnityEngine.Physics.SyncTransforms();
return true;
""".replace("INDEX", str(index)).replace("TRAIT", trait))
        recipient = "owner" if index == 1 else "parent"
        until(lambda: call(recipient, NEST + 'return gt.GetMethod("Hint").Invoke(mine,null)??"";'),
              lambda value: "Поглотить" in value, "owner can absorb")
        call(recipient, NEST + "grab.Invoke(me,new object[]{false});return true;")

    def strong(data):
        pairs = data["active"]["genes"]
        return any(p["locus"] == "power-arms" and "A" in (p["first"], p["second"]) for p in pairs)

    def arms(data):
        pair = next(p for p in data["active"]["genes"] if p["locus"] == "stretch-arms")
        return pair["first"] + pair["second"]

    def arm_scale(peer):
        return float(call(peer, NEST + """
var skin=actors[1].GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>().Single(s=>s.name=="Plyukh Skin");
return skin.bones.Single(b=>b.name.EndsWith(":LeftArm")).localScale.y;
"""))

    def speed(host, i):
        return float(call(host, NEST + """
var grabber=actors[INDEX].GetComponent("PlayerGrab");
return grabber.GetType().GetProperty("ThrowSpeed").GetValue(grabber);
""".replace("INDEX", str(i))))

    run = launch_run("parent", "owner")
    parent = snapshot("parent", 2, 1, 0)[6].replace("-", "")
    owner = snapshot("owner", 2, 1, 0)[6].replace("-", "")
    assert owner != parent
    models = NEST + 'return string.Join(",",actors.Select(a=>(string)gt.GetProperty("ModelId").GetValue(a.GetComponent("NetworkGenes"))));'
    assert profile("owner")["active"]["model"] == "longsnout"
    assert profile("parent")["active"]["model"] == "soft-plyukh"
    for peer in run:
        assert call(peer, models) == "soft-plyukh,longsnout"
    mark("parent", 1)
    until(lambda: profile("owner"), strong, "mutation confirmed on owner disk")
    mark("parent", 1, "LongArms")
    until(lambda: profile("owner"), lambda p: arms(p) == "Aa", "proportion confirmed on owner disk")
    until(lambda: arm_scale("parent"), lambda s: s > 1.299, "parent sees longer arms")
    assert not strong(profile("parent")) and arms(profile("parent")) == "aa"
    mark("parent", 0, "LongArms")
    until(lambda: profile("parent"), lambda p: arms(p) == "Ba", "short arms confirmed on host disk")
    print("PASS independent profiles, guest mutation persisted immediately", flush=True)
    conceive()
    store_eggs(call, until, "parent", "parent", [1])
    press("owner", "Browse")
    snapshot("owner", 2, action="Choosing")
    press("owner", "Confirm")
    snapshot("parent", 2, 1, 0, "Invite")
    press("parent", "F")
    snapshot("owner", 2, 1, 1, "Answer")
    press("owner", "F")
    snapshot("parent", 2, 1, 1)
    store_eggs(call, until, "parent", "owner", [2])
    snapshot("parent", 2, 1, 1, "Invite")
    press("parent", "Browse")
    snapshot("parent", 2, 1, 1, "Choosing")
    press("parent", "Confirm")
    descendant = snapshot("owner", 2, 2, 0)[6]
    snapshot("parent", 2, 2, 0)
    saved = profile("owner")
    tree = saved["active"]["family"]
    assert arms(saved) == "BA" and strong(saved) and len(tree) == 3 and not saved["history"], saved
    assert tree[-1] == dict(id=descendant.replace("-", ""), first=owner, second=parent), tree
    assert speed("parent", 1) == 7.5
    child_model = saved["active"]["model"]
    assert child_model in ("soft-plyukh", "longsnout")
    for peer in run:
        assert call(peer, models) == profile("parent")["active"]["model"] + "," + child_model
        assert abs(arm_scale(peer) - .8) < .001, peer
    print("PASS mixed parents, short arms expressed, long arms hidden, base", child_model, flush=True)
    assert call("parent", NEST + PAIR + "return true;")
    conceive()
    assert still_saved(saved) and len(profile("parent")["active"]["family"]) == 3
    # Advance only this isolated host's guest to just before its own limit.
    drink = 'gt.GetMethod("ConsumeRpc",flags).Invoke(mine,null);return true;'
    assert call("parent", NEST + """
var b=gt.GetProperty("Individual",flags).GetValue(Genes(1));
var end=(double)b.GetType().GetProperty("LifespanSeconds").GetValue(b);
b.GetType().GetMethod("ConfirmAge").Invoke(b,new object[]{end-45});
return true;
""")
    until(lambda: profile("owner"), lambda p: p["active"]["ageSeconds"] > 5500,
          "guest receives its own old-age checkpoint")
    assert call("owner", NEST + drink)
    assert call("parent", NEST + "Seed(-1.96f,1.08f,-3.8f);return true;")
    call("owner", NEST + "grab.Invoke(me,new object[]{false});return true;")
    until(lambda: call("parent", NEST + "return Holder();"), lambda h: str(h) == "1", "owner holds world prop")
    until(lambda: call("owner", NEST + 'return gt.GetMethod("Hint").Invoke(mine,null)??"";'),
          lambda text: "Выпить сок" in text, "out-of-reach request rejected, holder can drink")
    assert call("owner", NEST + drink)
    assert call("owner", NEST + drink)
    saved = until(lambda: profile("owner"), lambda p: p["active"]["extensionSeconds"] == 1800,
                  "guest confirmed the extension before shutdown")
    assert profile("parent")["active"]["extensionSeconds"] == 0
    print("PASS guest old-age checkpoint, only holder spends the juice once", flush=True)
    run["parent"].kill()
    run["parent"].wait(timeout=15)
    until(lambda: call("owner", NET + 'return netType.GetProperty("IsListening").GetValue(net);'),
          lambda value: not value, "abrupt host loss", timeout=40)
    stop(run["owner"])
    assert still_saved(saved)
    print("PASS child confirmed before host loss with prop and unused egg", flush=True)

    # Original parent absent. The returning guest imports only the active tree.
    run = launch_run("newhost", "owner")
    row = snapshot("owner", 2, 2, 0)
    assert row[6] == descendant and row[3:5] == ["0", "True"], row
    assert still_saved(saved) and speed("newhost", 1) == 7.5
    assert not strong(profile("newhost"))
    assert abs(arm_scale("newhost") - .8) < .001
    assert call("newhost", NEST + """
var st=System.Type.GetType("SporeSlop.Interaction.Evolugen, Assembly-CSharp",true);
return UnityEngine.Object.FindObjectsByType(st,UnityEngine.FindObjectsSortMode.None).Length==5 &&
    Holder()==ulong.MaxValue.ToString() && UnityEngine.GameObject.Find("Nest egg 1")==null;
""")
    # Prove that the new host uses the restored ability in the actual throw.
    assert call("newhost", NEST + PAIR + "Seed(-1.96f,1.08f,-3.8f);return true;")
    call("owner", NEST + "grab.Invoke(me,new object[]{false});return true;")
    until(lambda: call("newhost", NEST + "return Holder();"), lambda h: str(h) == "1", "new prop held")
    until(lambda: call("owner", NEST + 'return gt.GetMethod("Hint").Invoke(mine,null)??"";'),
          lambda text: "Передайте плод" in text, "new world has juice but owner cannot extend twice")
    assert call("owner", NEST + drink)
    assert call("newhost", NEST + """
var plant=((UnityEngine.Component)nest).GetComponent("NetworkForage");
return !(bool)plant.GetType().GetProperty("JuiceTaken").GetValue(plant);
""")
    call("owner", NEST + "grab.Invoke(me,new object[]{true});return true;")
    until(lambda: call("newhost", NEST + "return Holder();"), lambda h: str(h) == str(2**64-1), "prop thrown")
    print("PASS new host, unchanged ID, both ancestors, inherited throw, fresh world and empty nest", flush=True)
    stop(run["owner"])
    stop(run["newhost"])

    run = launch_run("owner")
    row = snapshot("owner", 1, 2, 0)
    assert row[6] == descendant and speed("owner", 0) == 7.5
    assert still_saved(saved)
    assert call("owner", NEST + """
var v=me.GetComponent("CreatureVitals");
v.GetType().GetMethod("AdjustSatiety").Invoke(v,new object[]{-100f});
v.GetType().GetField("starvationDamagePerSecond",flags).SetValue(v,5000f);
return true;
""")
    fresh = snapshot("owner", 1, 1, 0)[6]
    archive = profile("owner")
    assert fresh != descendant and len(archive["history"]) == 1
    assert arms(archive) == "aa"
    assert archive["active"]["model"] != child_model
    assert call("owner", models) == archive["active"]["model"]
    assert archive["history"][0]["family"] == tree and not strong(archive)
    stop(run["owner"])
    run = launch_run("owner")
    assert snapshot("owner", 1, 1, 0)[6] == fresh
    assert still_saved(archive)
    print("PASS guest becomes host, death and relaunch preserve only new founder and archived lineage", flush=True)
    stop(run["owner"])

    # Use only a synthetic profile in this test's temporary root. Exercise a graph longer
    # than the UI window and a join payload larger than a single network datagram.
    # Two equal variants should express the strong grade on a late join.
    arm_pair = next(p for p in saved["active"]["genes"] if p["locus"] == "stretch-arms")
    arm_pair["second"] = "B"
    tree = saved["active"]["family"]
    for _ in range(49):
        tree.append(dict(id=uuid.uuid4().hex, first=tree[-1]["id"], second=parent))
    path = work / "profiles" / "owner" / "Plyukh/Local-1/lineage.json"
    path.write_text(json.dumps(saved), encoding="utf-8")
    run = launch_run("newhost", "owner")
    row = snapshot("owner", 2, 51, 0)
    assert row[6].replace("-", "") == tree[-1]["id"] and row[4] == "True", row
    assert still_saved(saved) and speed("newhost", 1) == 7.5
    for peer in run:
        assert abs(arm_scale(peer) - .69) < .001, peer
    assert len(profile("newhost")["active"]["family"]) == 1
    print("PASS 51-generation transfer, no truncation and no cross-profile leak", flush=True)
    stop(run["owner"])
    stop(run["newhost"])
