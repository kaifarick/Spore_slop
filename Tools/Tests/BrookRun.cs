// Temporary standalone fixture. Compile only for a local development test.
// The only network traffic is normal NGO gameplay on loopback.
#if UNITY_STANDALONE_OSX && (DEVELOPMENT_BUILD || UNITY_EDITOR)
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using SporeSlop.NetworkPlay;
using SporeSlop.NetworkPickup;
using SporeSlop.Player;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public sealed class BrookRun : MonoBehaviour
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly MethodInfo MoveInput = typeof(NetworkPlayerController).GetMethod("RequestMove", Private);
    static readonly MethodInfo Interact = typeof(NetworkPlayerController).GetMethod("GrabRpc", Private);
    static string Setting(string key) => Environment.GetEnvironmentVariable("LEAF_TEST_" + key);
    string _dir;
    NetworkManager _net;
    NetworkPlayerController[] _players;
    UnityTransport _transport;
    IslandBrook _brook;
    Rigidbody _cone;
    Rigidbody _stone;
    Vector3 _stoneStart;
    int _seat, _count;
    NetworkPlayerController _me;
    StreamWriter _trace;
    static double Clock => DateTime.UtcNow.Ticks * 1e-7;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Application.isEditor && !string.IsNullOrEmpty(Setting("DIR")))
            DontDestroyOnLoad(new GameObject("Local brook test", typeof(BrookRun)));
    }

    IEnumerator Start()
    {
        _dir = Setting("DIR");
        _seat = int.Parse(Setting("SEAT"));
        _count = int.Parse(Setting("COUNT"));
        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        yield return null;
        _net = NetworkManager.Singleton;
        _transport = (UnityTransport)_net.NetworkConfig.NetworkTransport;
        var profiles = _net.GetComponent<PickupSession>().Profiles;
        if (profiles.Persistent) throw new InvalidOperationException("Fresh founders only");
        profiles.SelectFounder(_seat % profiles.Forms.Length);
        _transport.SetConnectionData("127.0.0.1", ushort.Parse(Setting("PORT")), "127.0.0.1");
        if (!(_seat == 0 ? _net.StartHost() : _net.StartClient()))
            throw new InvalidOperationException("Start failed");
        yield return new WaitUntil(() => _net.LocalClient != null && _net.LocalClient.PlayerObject != null);
        _me = _net.LocalClient.PlayerObject.GetComponent<NetworkPlayerController>();
        bool reeds = Setting("REEDS") == "1";
        if (reeds && _net.IsHost) yield return PrimeReeds();
        File.WriteAllText(Path.Combine(_dir, _seat + ".joined"), _net.LocalClientId + " " + profiles.NextFounder);
        var gate = Path.Combine(_dir, "start");
        while (!File.Exists(gate)) yield return null;
        var start = long.Parse(File.ReadAllText(gate)) * .001 + DateTime.UnixEpoch.Ticks * 1e-7;
        _players = FindObjectsByType<NetworkPlayerController>(FindObjectsSortMode.None)
            .Where(s => s.IsSpawned).OrderBy(s => s.OwnerClientId).ToArray();
        if (_players.Length != _count || _me != _players[_seat])
            throw new InvalidOperationException("Wrong seats");
        _brook = FindFirstObjectByType<IslandBrook>();
        _stone = FindFirstObjectByType<RollingStone>().GetComponent<Rigidbody>();
        _stoneStart = _stone.position;
        _cone = FindObjectsByType<SaltCone>(FindObjectsSortMode.None)
            .OrderBy(x => x.NetworkObjectId).First().GetComponent<Rigidbody>();
        if (reeds) yield return Reeds(start);
        else using (_trace = new StreamWriter(Path.Combine(_dir, _seat + ".csv")))
        {
            _trace.WriteLine("phase,t,rtt,count,split,cx,cy,cz,holder,rockX,rockY,rockZ,ax,ay,az,bx,by,bz,pushing");
            for (int i=0; i<4; i++)
            {
                yield return Trial(i,start+i*8);
                _trace.Flush();
            }
        }
        _net.Shutdown();
        yield return new WaitForSecondsRealtime(.42f);
        File.WriteAllText(Path.Combine(_dir, _seat + ".done"), "done");
        Application.Quit();
    }

    // The host opens before the launcher lets another process join.
    // Keep the host inside the fold until even the last guest has seen it.
    IEnumerator PrimeReeds()
    {
        var pocket = FindFirstObjectByType<ReedPocket>();
        var cone = FindFirstObjectByType<SaltCone>().GetComponent<Rigidbody>();
        Put(cone,new Vector3(-4.22f,.13f,19.35f));
        cone.linearVelocity = Vector3.forward*5;
        yield return new WaitUntil(() => pocket.Open);
        _me.GetComponent<PlayerMovement>().ResetState(new Vector3(-4.24f,.56f,20.06f),Quaternion.identity);
        Put(cone,new Vector3(1,.4f,5));
    }

    IEnumerator Reeds(double start)
    {
        var pocket = FindFirstObjectByType<ReedPocket>();
        var stems = pocket.GetComponents<BoxCollider>();
        var cones = FindObjectsByType<SaltCone>(FindObjectsSortMode.None).OrderBy(x => x.NetworkObjectId)
            .Select(c=>c.GetComponent<Rigidbody>()).ToArray();
        var endFrame = new WaitForEndOfFrame();
        bool leave=false, load=false, go=false, stop=false;
        using var report = new StreamWriter(Path.Combine(_dir, _seat + ".csv"));
        report.WriteLine("t,rtt,open,solid,players,x0,z0,x1,z1,runner");
        while (Clock < start) yield return null;
        while (Clock-start < 22)
        {
            double t = Clock-start;
            if (_net.IsHost && !leave && t>1)
            {
                _me.GetComponent<PlayerMovement>().ResetState(new Vector3(-5.4f,.55f,19.1f),Quaternion.identity);
                leave=true;
            }
            if (_net.IsHost && !load && t>9.2)
            {
                Put(cones[0],new Vector3(-3.92f,-.21f,19.72f));
                Put(cones[1],new Vector3(-3.98f,-.21f,19.24f));
                _players[1].GetComponent<PlayerMovement>().ResetState(new Vector3(-4.26f,.61f,17.4f),Quaternion.identity);
                load=true;
            }
            if (_seat==1)
            {
                if (!go && t>11.45)
                {
                    MoveInput.Invoke(_me,new object[]{Vector2.up,true,false});
                    go=true;
                }
                if (!stop && t>12.08)
                {
                    MoveInput.Invoke(_me,new object[]{Vector2.zero,false,false});
                    stop=true;
                }
                if (t>13.65) break; // The player who broke it disconnects mid-cycle.
            }
            yield return endFrame;
            var a = cones[0].transform.position;
            var b = cones[1].transform.position;
            float runner = _players[1] ? _players[1].transform.position.z : -1;
            var rtt = _seat==0 ? 0 : _transport.GetCurrentRtt(NetworkManager.ServerClientId);
            report.WriteLine(FormattableString.Invariant($"{Clock-start:F3},{rtt},{(pocket.Open?1:0)},{stems.Count(c=>c.enabled)},{_players.Count(p=>p && p.IsSpawned)},{a.x:F3},{a.z:F3},{b.x:F3},{b.z:F3},{runner:F3}"));
        }
    }

    static void Put(Rigidbody rb, Vector3 position)
    {
        rb.position = position;
        rb.rotation = Quaternion.identity;
        rb.linearVelocity = rb.angularVelocity = Vector3.zero;
        rb.WakeUp();
    }

    // Repeat the same drop at the spring. Move only the stone and the
    // receiver. On the third run push off the actual clearing, then let go.
    static readonly Vector2 Approach = new Vector2(-.46f,1).normalized;
    void SetUp(int phase)
    {
        for (int i=0; i<_count; i++)
        {
            var p = _players[i];
            p.GetComponent<PlayerGrab>().ForceRelease();
            var pos = new Vector3(-2.44f+(i-2)*1.6f,1.08f,7.42f);
            if (i<2)
            {
                if (phase==3) pos = new Vector3(-5.34f,i==0 ? .9f : 1.05f,i==0 ? 17.20f : 18.10f);
                else if (phase==2)
                {
                    var forward = new Vector3(Approach.x,0,Approach.y);
                    pos = _stoneStart - forward*1.31f + Vector3.Cross(Vector3.up,forward)*(i==0 ? -.44f : .44f);
                    pos.y = 1.08f;
                }
                else if (i==0) pos = new Vector3(-4.8f,.59f,10.48f);
                else pos = new Vector3(phase==0 ? -2.04f : -7.9f,.36f,22.94f);
            }
            else if (phase==2) pos = new Vector3(-7.3f+(i-2)*5.45f,1.24f,8.35f);
            p.GetComponent<PlayerMovement>().ResetState(pos,Quaternion.LookRotation(
                phase==3 ? Vector3.right : i==1 && phase!=2 ? Vector3.back : Vector3.forward));
        }
        Put(_stone,phase==0 || phase==2 ? _stoneStart : new Vector3(-3.23f,-.11f,17.65f));
        Put(_cone,phase==2 ? new Vector3(1,.43f,4) : new Vector3(-4.8f,.26f,11.38f));
        Physics.SyncTransforms();
    }

    // Start on the bar with a cone already floating. From here on only send
    // movement and E. Both players get their observations from their own window.
    enum Step { Push, Cross, Catch, ReturnToBar, UpBar, Upstream, Leave }
    Step _step;
    double _nextTap;
    Vector2 Steer(int seat, double t, Vector3 player, Vector3 stone, Vector3 cone, ulong holder, out bool tap)
    {
        tap = false;
        if (seat > 1 || t < 4.65) return Vector2.zero;
        if (_step==Step.Push)
        {
            if (stone.x < -1.05f && t < 7.7) return Vector2.right;
            _step++;
        }
        if (t < 8) return Vector2.zero;
        var here = new Vector2(player.x,player.z);
        Vector2 To(float x, float z) => new Vector2(x,z)-here;
        if (seat==0)
        {
            if (_step==Step.Cross && player.x> -5.03f) return To(-5.4f,18.75f).normalized;
            if (_step==Step.Cross) _step++;
            if (_step==Step.Catch && holder==0) _step++;
            if (_step==Step.ReturnToBar && player.x< -5.9f) return To(-5.4f,20.05f).normalized;
            if (_step==Step.ReturnToBar) _step++;
            if (_step==Step.UpBar && player.z>16f) return To(-5.42f,15.63f).normalized;
            if (_step==Step.UpBar) _step++;
            if (_step==Step.Upstream && player.z>12.06f) return To(-4.83f,11.3f).normalized;
            if (_step==Step.Upstream) { tap=true; _step++; }
            if (_step==Step.Leave) return player.z>9.2f ? Vector2.down : Vector2.zero;
        }
        else
        {
            if (_step==Step.Cross && player.z<21.72f) return To(-1.88f,22.58f).normalized;
            if (_step==Step.Cross) _step++;
            if (t<15 || cone.z<19 || holder==1) return Vector2.zero;
        }
        var reach = To(cone.x,cone.z);
        if (reach.magnitude < .81f && t>_nextTap)
        {
            tap=true;
            _nextTap=t+.55;
        }
        return Vector2.ClampMagnitude(reach*1.6f,1);
    }

    IEnumerator Trial(int phase,double start)
    {
        while (Clock<start) yield return null;
        if (_net.IsHost) SetUp(phase);
        var item = _cone.GetComponent<NetworkGrabbable>();
        bool grab=false, release=false, go=false, stop=false;
        var endFrame = new WaitForEndOfFrame();
        var lastMove = Vector2.zero;
        double nextInput=0;
        while (Clock-start<(phase==3 ? 26 : 7.95))
        {
            double t = Clock-start;
            if (phase==3 && t>=nextInput)
            {
                nextInput = t+.05;
                var dir = Steer(_seat,t,_me.transform.position,_stone.transform.position,
                    _cone.transform.position,item.HolderClientId,out bool tap);
                if ((dir-lastMove).sqrMagnitude>.0001f)
                {
                    MoveInput.Invoke(_me,new object[]{dir,false,false});
                    lastMove=dir;
                }
                if (tap) Interact.Invoke(_me,new object[]{false});
            }
            if (phase<2 && _seat==1)
            {
                if (!grab && t>6.05)
                {
                    Interact.Invoke(_me,new object[]{false});
                    grab=true;
                }
                if (!release && t>7.23)
                {
                    Interact.Invoke(_me,new object[]{false});
                    release=true;
                }
            }
            if (phase==2 && _seat<2)
            {
                if (!go && t>.75)
                {
                    MoveInput.Invoke(_me,new object[]{Approach,false,false});
                    go=true;
                }
                // Until the reset arrives a guest still sees the previous fork position.
                if (go && !stop && (_stone.transform.position.z>7.23f || t>4.5))
                {
                    MoveInput.Invoke(_me,new object[]{Vector2.zero,false,false});
                    stop=true;
                }
            }
            yield return endFrame;
            var a = _players[0].transform.position;
            var b = _players[1].transform.position;
            var c = _cone.transform.position;
            var r = _stone.transform.position;
            var rtt = _seat==0 ? 0 : _transport.GetCurrentRtt(NetworkManager.ServerClientId);
            int pushing = _players.Count(p=>p.GetComponent<PlayerMovement>().Pushing);
            _trace.WriteLine(FormattableString.Invariant($"{phase},{Clock-start:F3},{rtt},{_players.Count(v=>v && v.IsSpawned)},{_brook.Split:F3},{c.x:F3},{c.y:F3},{c.z:F3},{item.HolderClientId},{r.x:F3},{r.y:F3},{r.z:F3},{a.x:F3},{a.y:F3},{a.z:F3},{b.x:F3},{b.y:F3},{b.z:F3},{pushing}"));
        }
    }
}
#endif
