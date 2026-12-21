"""NetworkPlayer integration check. Use three separate local players, one over a lossy link."""
import socket

from network_latency import LOCAL, PLACE, SETUP, Link
from pickup_contention import stop


NEST = PLACE + """
var nt=System.Type.GetType("SporeSlop.NetworkPlay.NetworkNest, Assembly-CSharp",true);
var nest=UnityEngine.Object.FindFirstObjectByType(nt);
var gt=System.Type.GetType("SporeSlop.NetworkPlay.NetworkGenes, Assembly-CSharp",true);
UnityEngine.Component Genes(int i)=>actors[i].GetComponent("NetworkGenes");
var mine=me==null?null:me.GetComponent("NetworkGenes");
object Prompt(object g)=>gt.GetProperty("Prompt",flags).GetValue(g);
object Field(object p,string k)=>p.GetType().GetField(k).GetValue(p);
uint Token()=>(uint)Field(Prompt(mine),"Token");
void Reply(uint ticket,bool no)=>gt.GetMethod("NestRpc",flags).Invoke(mine,new object[]{ticket,no});
"""
STATE = NEST + """
if(mine==null || nest==null) return "loading";
var p=Prompt(mine);
var other=actors.Where(a=>a!=me).Select(a=>a.GetComponent("NetworkGenes"));
object Count(object g)=>gt.GetProperty("EggCount",flags).GetValue(g);
bool hidden=other.All(g=>(uint)Field(Prompt(g),"Token")==0 && (int)Count(g)==0 &&
    (System.Guid)gt.GetProperty("CreatureId").GetValue(g)==System.Guid.Empty &&
    gt.GetProperty("OwnGenotype").GetValue(g)==null);
return string.Join("|",Field(p,"Action"),Token(),actors.Length,nt.GetProperty("Conceived").GetValue(nest),
    hidden,Field(p,"Partner"),gt.GetProperty("CreatureId").GetValue(mine),
    gt.GetProperty("Generation").GetValue(mine),gt.GetMethod("NestMessage",flags).Invoke(mine,null),Count(mine));
"""
PAIR = """
Place(0,-2.70f,1.08f,-3.80f,right);
Place(1,-1.30f,1.08f,-3.80f,-right);
"""
LEAVE = "Place(1,1.0f,1.08f,-3.80f,-right);"


def check_generations(work, launch, evaluate, until):
    def call(name, code):
        (work / "family.cs").write_text(code)
        return evaluate(name, "family")

    def read(name):
        return call(name, STATE).split("|")

    def expect(name, action=None, count=0, size=3, eggs=None):
        def match(row):
            return (len(row) == 10 and (eggs is None or row[9] == str(eggs)) and (action is None or row[0] == action)
                    and row[2:4] == [str(size), str(count)])
        row = until(lambda: read(name), match, f"{name} {action} offspring={count} players={size}", timeout=12)
        if name != "host":
            assert row[4] == "True", row
        return row

    def send(name, decline=False, token=None):
        if token is None:
            call(name, NEST + 'gt.GetMethod("AnswerNest",flags).Invoke(mine,new object[]{'
                 + str(decline).lower() + '});return true;')
            return
        value = f"{token}u"
        call(name, NEST + f"Reply({value},{str(decline).lower()});return true;")

    def setup(body):
        assert call("host", NEST + body + "UnityEngine.Physics.SyncTransforms();return true;")

    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as probe:
        probe.bind((LOCAL, 0))
        port = probe.getsockname()[1]
    with Link(port) as link:
        link.configure((115, 6, .015))
        for i, peer in enumerate(("host", "guest", "observer")):
            proc = launch(peer)
            method = "StartHost" if not i else "StartClient"
            assert call(peer, SETUP.replace("PORT", str(link.port if i == 1 else port)).replace("METHOD", method))
            expect(peer, size=i + 1)

        # Runtime CLI round trips can take longer than the default hunger timer on a slow machine.
        pause_hunger = """
foreach(var actor in actors){
    var v = actor.GetComponent("CreatureVitals");
    v.GetType().GetField("hungerPerSecond",flags).SetValue(v,0f);
}
"""
        setup(PAIR + "Place(2,-2.70f,1.08f,-2.55f,-forward);" + pause_hunger)
        # Two invitees both target the host. A queued press must never count as an answer.
        before = expect("guest", "Invite")
        observer = expect("observer", "Invite")
        assert before[5] == observer[5] == expect("host", "Invite")[6]
        send("guest")
        send("observer", token=observer[1])
        answer = expect("host", "Answer")
        # The guest uses a delayed link. Local send order does not determine who
        # reaches the host first. Exactly one contender must be named and waiting.
        contenders = {before[6]: "guest", observer[6]: "observer"}
        assert answer[5] in contenders and "Согласиться" in answer[8], (before, answer, observer)
        assert "Яйцо получит Плюх " + answer[5][:4].upper() in answer[8], answer
        winner = contenders[answer[5]]
        loser = "guest" if winner == "observer" else "observer"
        expect(winner, "Waiting")
        expect(loser, "Alone")
        send("host", decline=True)
        expect(winner, "Declined")
        print("PASS contention, private request and refusal", flush=True)

        setup("Place(2,-5f,1.08f,-3.8f,right);")
        expect("host", "Invite")
        send("host")
        stale = expect("guest", "Answer")[1]
        setup(LEAVE)
        send("guest", token=stale)
        expect("guest", "None")
        setup(PAIR + 'nt.GetField("invitationSeconds",flags).SetValue(nest,1.5f);')
        expect("host", "Invite")
        send("host")
        expect("guest", "Answer")
        expect("host", "Expired")
        print("PASS leaving, delayed acceptance and expiry", flush=True)

        setup('nt.GetField("invitationSeconds",flags).SetValue(nest,12f);')
        expect("host", "Invite")
        send("host")
        expect("guest", "Answer")
        send("host", decline=True)
        expect("guest", "Cancelled")
        setup(LEAVE + "Place(2,-1.30f,1.08f,-3.80f,-right);")
        expect("host", "Invite")
        send("observer")
        expect("host", "Answer")
        call("observer", NEST + 'netType.GetMethod("Shutdown").Invoke(net,new object[]{false});return true;')
        expect("host", "Alone", size=2)
        stop(proc)
        proc = launch("observer")
        assert call("observer", SETUP.replace("PORT", str(port)).replace("METHOD", "StartClient"))
        expect("observer")
        setup(PAIR + "Place(2,-5f,1.08f,-3.8f,right);" + pause_hunger)
        print("PASS sender cancellation, disconnect before consent and replacement peer", flush=True)

        # A parent has one copy of strong forearms. Restrict only this spawned spore.
        setup("""
nt.GetField("invitationSeconds",flags).SetValue(nest,12f);
nt.GetField("_random",flags).SetValue(nest,new System.Random(1));
var st=System.Type.GetType("SporeSlop.Interaction.Evolugen, Assembly-CSharp",true);
var pod=(UnityEngine.Component)UnityEngine.Object.FindFirstObjectByType(st);
var pool=st.GetField("randomPool",flags);
var trait=((System.Array)pool.GetValue(pod)).Cast<UnityEngine.Object>().Single(o=>o.name=="PowerArms");
var only=System.Array.CreateInstance(trait.GetType(),1);
only.SetValue(trait,0);
pool.SetValue(pod,only);
pod.transform.position=actors[0].transform.position+right*.66f-UnityEngine.Vector3.up*1.07f;
""")
        until(lambda: call("host", NEST + 'return gt.GetMethod("Hint").Invoke(mine,null)??"";'),
              lambda value: "Поглотить" in value, "parent reaches spore")
        call("host", NEST + "grab.Invoke(me,new object[]{false});return true;")
        copies = """
ulong Copies(object g){
    var v=gt.GetField("_copies",flags).GetValue(g);
    return (ulong)v.GetType().GetProperty("Value").GetValue(v);
}
"""
        assert str(call("host", NEST + copies + "return Copies(mine);")) == "4"
        expect("host", "Invite")
        send("host")
        valid = expect("guest", "Answer")[1]
        send("guest", token=stale)
        expect("host", "Waiting")
        send("guest", token=valid)
        send("guest", token=valid)
        for peer in ("host", "guest", "observer"):
            expect(peer, count=1)
        print(f"PASS one conception, duplicate ignored, 115 ms added RTT, lost {link.lost}/{link.count}", flush=True)
        record = """
var stock=(System.Collections.IDictionary)nt.GetField("_eggs",flags).GetValue(nest);
var children=(System.Collections.IList)stock[0UL];
var entry=children[0];
var baby=entry.GetType().GetField("Item2").GetValue(entry);
var family=baby.GetType().GetProperty("Family").GetValue(baby);
object Get(object target,string key)=>target.GetType().GetProperty(key).GetValue(target);
var rules=gt.GetField("_rules",flags).GetValue(mine);
var inherited=rules.GetType().GetMethod("PackCopies").Invoke(rules,new[]{Get(baby,"Genes")});
return string.Join("|",Get(family,"Id"),Get(family,"Generation"),Get(Get(family,"First"),"Id"),
    Get(Get(family,"Second"),"Id"),inherited);
"""
        child = call("host", NEST + record).split("|")
        hud = """
var label=UnityEngine.GameObject.Find("PlayerHUD").transform.Find("NestHint/Label");
var text=label.GetComponents<UnityEngine.MonoBehaviour>().Single(c=>c.GetType().Name=="Text");
return label.gameObject.activeInHierarchy?(string)text.GetType().GetProperty("text").GetValue(text):"";
"""
        for name in ("host", "guest"):
            label = until(lambda: call(name, NEST + hud), lambda s: ("Мои яйца 1" if name == "host" else "Мои яйца 0") in s, "in-game count")
            assert "лап" not in label.lower() and child[0] not in label, label
        assert child[1:] == ["2", before[5], before[6], "4"] and child[0] not in child[2:4], child
        assert str(call("observer", NEST + copies + "return Copies(Genes(0));")) == "0"
        assert str(call("observer", NEST + 'return ((System.Collections.IDictionary)nt.GetField("_eggs",flags).GetValue(nest)).Count;')) == "0"
        print("PASS first-generation pair -> F2 inherited forearms, both parent IDs, private alleles", flush=True)
        def egg(peer, action, ticket=None):
            code = """
var op=gt.GetMethod("EggRpc",flags);
var kind=System.Enum.Parse(op.GetParameters()[1].ParameterType,"ACTION");
op.Invoke(mine,new object[]{TICKET,kind});return true;
"""
            call(peer, NEST + code.replace("ACTION", action).replace("TICKET",
                 "Token()" if ticket is None else f"{ticket}u"))

        # Neither the recipient nor a bystander has an egg. A copied ticket cannot transfer one.
        h = expect("host", "Invite", 1, eggs=1)
        egg("guest", "Browse")
        egg("observer", "Confirm", h[1])
        expect("guest", "Invite", 1, eggs=0)
        send("guest")
        assert "Яйцо получит Плюх " + before[6][:4].upper() in expect("host", "Answer", 1)[8]
        send("host")
        expect("guest", "Invite", 2, eggs=1)
        send("host")
        expect("guest", "Answer", 2)
        send("guest")
        expect("guest", "Invite", 3, eggs=1)
        expect("host", "Invite", 3, eggs=2)
        egg("host", "Browse")
        first = expect("host", "Choosing", 3, eggs=2)
        assert "№1" in first[8] and "лап" not in first[8].lower() and child[0] not in first[8], first
        egg("host", "Next")
        picked = expect("host", "Choosing", 3)
        assert "№3" in picked[8], picked
        egg("host", "Confirm", first[1])
        expect("host", "Choosing", 3)
        egg("host", "Previous")
        egg("host", "Cancel")
        expect("host", "Invite", 3, eggs=2)
        print("PASS reciprocal ownership, browse, cancellation, stale selection and private counts", flush=True)

        # Both enter selection. The host can hatch without disturbing the guest's choice.
        egg("guest", "Browse")
        guest = expect("guest", "Choosing", 3, eggs=1)
        assert "№2" in guest[8], guest
        egg("host", "Browse")
        owner = expect("host", "Choosing", 3, eggs=2)
        egg("host", "Confirm")
        reborn = expect("host", count=1, eggs=0)
        assert reborn[6:8] == [child[0], "2"], reborn
        assert str(call("host", NEST + copies + "return Copies(mine);")) == "4"
        egg("host", "Confirm", owner[1])
        egg("host", "Browse")
        assert expect("host", "Alone", 1, eggs=0)[6] == child[0]
        assert expect("guest", "Choosing", 1, eggs=1)[6] == before[6]
        expect("observer", count=1, eggs=0)
        print("PASS host inherited the selected genome, sibling expired, partner unchanged", flush=True)

        setup(LEAVE)
        expect("guest", "None", 1)
        egg("guest", "Confirm", guest[1])
        assert expect("guest", "None", 1, eggs=1)[6] == before[6]
        setup(PAIR)
        expect("guest", "Invite", 1)
        egg("guest", "Browse")
        valid = expect("guest", "Choosing", 1)
        egg("guest", "Confirm")
        guest_new = expect("guest", count=0, eggs=0)
        assert guest_new[6] != before[6] and guest_new[7] == "2", guest_new
        egg("guest", "Confirm", valid[1])
        assert expect("guest", "Invite", eggs=0)[6] == guest_new[6]
        assert expect("host", "Invite", eggs=0)[6] == child[0]
        expect("observer")
        print("PASS walking away closes selection, guest rebirth and replay over delayed link", flush=True)

        # Two living descendants, one egg each. Kill the guest while inspecting theirs.
        setup(pause_hunger)
        send("guest")
        expect("host", "Answer")
        send("host")
        expect("guest", "Invite", 1, eggs=1)
        send("host")
        expect("guest", "Answer", 1)
        send("guest")
        expect("host", "Invite", 2, eggs=1)
        egg("guest", "Browse")
        dying = expect("guest", "Choosing", 2, eggs=1)
        setup("""
var v = actors[1].GetComponent("CreatureVitals");
v.GetType().GetMethod("AdjustSatiety").Invoke(v,new object[]{-100f});
v.GetType().GetField("starvationDamagePerSecond",flags).SetValue(v,5000f);
""")
        founder = expect("guest", count=1, eggs=0)
        assert founder[7] == "1" and founder[6] != dying[6], founder
        egg("guest", "Confirm", dying[1])
        assert expect("guest", count=1, eggs=0)[6] == founder[6]
        assert expect("host", count=1, eggs=1)[6] == child[0]
        print("PASS guest starved during selection, fresh founder and no posthumous hatch", flush=True)
        # A separate natural death over the delayed connection. No health override
        # on this body. Give the guest time to receive the elder warning first.
        setup("""
var v = actors[1].GetComponent("NetworkPlayerVitals");
v.GetType().GetMethod("Activity",flags).Invoke(v,null);
var person=gt.GetProperty("Individual",flags).GetValue(Genes(1));
var end=(double)person.GetType().GetProperty("LifespanSeconds").GetValue(person);
person.GetType().GetMethod("ConfirmAge").Invoke(person,new object[]{end-5});
""")
        until(lambda: call("guest", NEST + """
var v=me.GetComponent("NetworkPlayerVitals");
return v.GetType().GetMethod("AgeLabel",flags).Invoke(v,null)??"";
"""), lambda label: "Осталось" in label, "guest receives warning", timeout=8)
        replacement = until(lambda: read("guest"), lambda row: len(row)==10 and row[6] != founder[6]
                            and row[7]=="1" and row[3]=="1", "old-age replacement", timeout=15)
        assert expect("guest", count=1, eggs=0)[6] == replacement[6]
        assert expect("host", count=1, eggs=1)[6] == child[0]
        print("PASS natural death, guest receives a new founder, host keeps its egg", flush=True)
        call("guest", NEST + 'netType.GetMethod("Shutdown").Invoke(net,new object[]{false});return true;')
        expect("host", "Alone", count=1, size=2)
        egg("host", "Browse")
        expect("host", "Choosing", 1, size=2)
        egg("host", "Confirm")
        assert expect("host", "Alone", size=2, eggs=0)[7] == "3"
        print(f"PASS F3 after partner disconnected, lost {link.lost}/{link.count} datagrams", flush=True)
        stop(proc)
