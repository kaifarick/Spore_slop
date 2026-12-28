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
using SporeSlop.Interaction;
using SporeSlop.Player;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public sealed class LeafGripRun : MonoBehaviour
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly MethodInfo MoveInput = typeof(NetworkPlayerController).GetMethod("RequestMove", Private);
    static readonly MethodInfo Interact = typeof(NetworkPlayerController).GetMethod("GrabRpc", Private);
    static string Setting(string key) => Environment.GetEnvironmentVariable("LEAF_TEST_" + key);
    string _dir;
    NetworkManager _net;
    NetworkPlayerController[] _players;
    UnityTransport _transport;
    Transform _leaf;
    Rigidbody[] _cones;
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
            DontDestroyOnLoad(new GameObject("Local leaf test", typeof(LeafGripRun)));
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
        File.WriteAllText(Path.Combine(_dir, _seat + ".joined"), _net.LocalClientId + " " + profiles.NextFounder);
        var gate = Path.Combine(_dir, "start");
        while (!File.Exists(gate)) yield return null;
        var start = long.Parse(File.ReadAllText(gate)) * .001 + DateTime.UnixEpoch.Ticks * 1e-7;
        _players = FindObjectsByType<NetworkPlayerController>(FindObjectsSortMode.None)
            .Where(s => s.IsSpawned).OrderBy(s => s.OwnerClientId).ToArray();
        if (_players.Length != _count || _me != _players[_seat])
            throw new InvalidOperationException("Wrong seats");
        _leaf = GameObject.Find("Crown leaf").transform;
        var pan = FindFirstObjectByType<Unity.Cinemachine.CinemachinePanTilt>();
        if (pan)
        {
            pan.PanAxis.Value = 90;
            pan.TiltAxis.Value = 14;
        }
        var run = FindFirstObjectByType<NetworkForage>();
        _stone = FindFirstObjectByType<RollingStone>().GetComponent<Rigidbody>();
        _stoneStart = _stone.position;
        _cones = FindObjectsByType<SaltCone>(FindObjectsSortMode.None)
            .OrderBy(x => x.NetworkObjectId).Take(2).Select(x => x.GetComponent<Rigidbody>()).ToArray();
        using (_trace = new StreamWriter(Path.Combine(_dir, _seat + ".csv")))
        {
            _trace.WriteLine("phase,t,rtt,jump,x,y,prop,owner,leaf,lowestPlayer,lowerCone,upperCone,ground,blend,left,right,visual,delta,count,poseY,airGrip,stone,coneView,coneBody,viewX,bodyX,stoneView,shell");
            double begin = start;
            // Keep the disconnect last.
            foreach (int i in new[] { 0, 1, 2, 3, 5, 6, 7, 4 })
            {
                int receiver = i == 1 ? 0 : i == 3 && _count == 4 ? 2 : i == 4 ? _count-1 : 1;
                int jumper = i == 0 ? 0 : i == 3 && _count == 4 ? 3 : receiver == 0 ? 1 : 0;
                var item = i == 7 ? FindObjectsByType<SaltNut>(FindObjectsSortMode.None)
                        .Where(x => x.Ripe).OrderBy(x => x.NetworkObjectId).First().GetComponent<NetworkGrabbable>()
                    : i is 3 or 6 ? _cones[0].GetComponent<NetworkGrabbable>() : run.Target;
                int duration = i is 6 or 7 ? 6 : 5;
                yield return Trial(i, begin, duration, jumper, receiver, item);
                begin += duration;
                _trace.Flush();
                if (!_net.IsListening) break;
            }
        }
        if (_net.IsListening) _net.Shutdown();
        yield return new WaitForSecondsRealtime(.42f);
        File.WriteAllText(Path.Combine(_dir, _seat + ".done"), "done");
        Application.Quit();
    }

    void Place(int jumper, int receiver, NetworkGrabbable item, int phase)
    {
        // An arbitrary cut between trials can now be in the middle of a bend.
        _leaf.GetComponent<SpringLeaf>().ResetLeaf();
        bool loose = phase == 2;
        bool pass = phase is 6 or 7;
        if (phase == 6) Put(_stone, _stoneStart);
        if (phase == 7) Put(_cones[0], new Vector3(27f, 1f, 2f));
        for (int i = 0; i < _count; ++i)
        {
            var p = _players[i];
            p.GetComponent<PlayerGrab>().ForceRelease();
            var pos = phase == 5 ? new Vector3(31.27f + (i % 2 == 0 ? -1 : 1), 1.79f, i < 2 ? -3.76f : -1.46f)
                : loose ? new Vector3(31.27f + (i % 2 == 0 ? -.8f : .8f), 1.79f, i < 2 ? -3.61f : -1.61f)
                : i == jumper ? new Vector3(30.59f, 1.79f, -3.82f)
                : i == receiver ? new Vector3(31.41f, 1.79f, -1.4f)
                : new Vector3(27.5f, 1.58f, i * 1.15f - 3.3f);
            if (pass && (i == jumper || i == receiver))
                pos = new Vector3(i == jumper ? 2.32f : 5.92f, 1.08f, 2f);
            var rot = Quaternion.LookRotation(pass && i == receiver ? Vector3.left : Vector3.right);
            p.GetComponent<PlayerMovement>().ResetState(pos, rot);
        }
        if (loose)
        {
            Put(_cones[0], new Vector3(30.07f, 1.1f, -2.61f));
            Put(_cones[1], new Vector3(32.47f, 1.1f, -2.61f));
        }
        if (phase == 5)
        {
            Put(_cones[0], new Vector3(27f, 1f, 2f));
            Put(_cones[1], new Vector3(28f, 1f, 2f));
        }
        Put(item.GetComponent<Rigidbody>(), pass ? new Vector3(3f, .42f, 2f)
            : phase == 5 ? new Vector3(29f, 1f, 2f)
            : loose ? new Vector3(31.27f, 1.08f, -2.61f)
            : new Vector3(32.11f, 1.08f, -1.4f));
        Physics.SyncTransforms();
    }

    static void Put(Rigidbody rb, Vector3 position)
    {
        rb.position = position;
        rb.linearVelocity = rb.angularVelocity = Vector3.zero;
        rb.WakeUp();
    }

    IEnumerator Trial(int phase, double begin, int duration, int jumper, int receiver, NetworkGrabbable item)
    {
        while (Clock < begin) yield return null;
        var actor = _players[receiver];
        var caster = _players[jumper];
        var pose = actor.GetComponent<PlayerGrab>().Pose;
        var anim = actor.GetComponentInChildren<Animator>();
        var left = anim.GetBoneTransform(HumanBodyBones.LeftHand);
        var right = anim.GetBoneTransform(HumanBodyBones.RightHand);
        var visual = (Transform)typeof(Grabbable).GetField("visual", Private).GetValue(item.GetComponent<Grabbable>());
        var coneView = _cones[0].transform.Find("GripVisual");
        var body = item.GetComponent<Rigidbody>();
        var nut = item.GetComponent<SaltNut>();
        bool pass = phase is 6 or 7, ate = false;
        bool loose = phase is 2 or 5;
        if (_net.IsHost)
        {
            if (phase == 3)
                FindFirstObjectByType<NetworkForage>().Target.GetComponent<Rigidbody>().position = new Vector3(30, 1, 1);
            Place(jumper, receiver, item, phase);
        }
        bool jumped = false, picked = false, moving = false, stopped = false, dropped = false;
        int layer = anim.GetLayerIndex("UpperBody");
        var endFrame = new WaitForEndOfFrame();
        while (Clock - begin < duration - .07)
        {
            double t = Clock - begin;
            if (pass)
            {
                // Pick up from the sand, pass both ways, then drop. Use the normal catch window.
                // Press E at visible release, the same cue with and without latency.
                bool free = item.HolderClientId == NetworkGrabbable.NoHolder;
                if (!picked && (_seat == jumper && t >= .68 || _seat == receiver && t >= 1.68 && free))
                {
                    Interact.Invoke(_me, new object[] { false });
                    picked = true;
                }
                if (nut && !ate && _seat == receiver && t >= 2.67)
                {
                    _me.GetComponent<NetworkGenes>().ConsumeRpc();
                    ate = true;
                }
                if (!dropped && (_seat == jumper && t >= 1.68 || _seat == receiver && t >= 3.19))
                {
                    Interact.Invoke(_me, new object[] { true });
                    dropped = true;
                }
                if (!moving && _seat == jumper && t >= 3.19 && free)
                {
                    Interact.Invoke(_me, new object[] { false });
                    moving = true;
                }
                if (!stopped && _seat == jumper && t >= 4.54)
                {
                    Interact.Invoke(_me, new object[] { false });
                    stopped = true;
                }
            }
            else if (_seat == jumper && t >= 1 && !jumped)
            {
                if (phase == 5) Put(_stone, new Vector3(31.27f, 2.16f, -2.61f));
                else MoveInput.Invoke(_me, new object[] { Vector2.zero, false, true });
                jumped = true;
            }
            if (!pass && _seat == receiver && !loose)
            {
                if (!picked && t >= (phase == 0 ? 1.99 : phase == 1 ? 2.075 : .68))
                {
                    Interact.Invoke(_me, new object[] { false });
                    picked = true;
                }
                if (phase == 4 && t > 2.61)
                {
                    _net.Shutdown();
                    yield break;
                }
                if (phase < 2 && !moving && t > 2.23)
                {
                    MoveInput.Invoke(_me, new object[] { Vector2.right, false, false });
                    moving = true;
                }
                if (moving && t > 3.2 && !stopped)
                {
                    MoveInput.Invoke(_me, new object[] { Vector2.zero, false, false });
                    stopped = true;
                }
                if (!dropped && t >= 3.95 && phase != 4)
                {
                    Interact.Invoke(_me, new object[] { phase == 3 });
                    dropped = true;
                }
            }
            // NGO interpolates replicas between IK and the rendered frame.
            float poseY = actor ? actor.transform.position.y : 0f;
            yield return endFrame;
            if (!_net.IsListening) yield break;
            bool valid = actor && actor.IsSpawned;
            bool grip = valid && pose.Active && pose.SampleFrame == Time.frameCount && item.HolderClientId == actor.OwnerClientId;
            var at = valid ? actor.transform.position : Vector3.zero;
            var l = grip ? Vector3.Distance(left.position, pose.Wrist(-1)) : -1;
            var r = grip ? Vector3.Distance(right.position, pose.Wrist(1)) : -1;
            int ground = valid && anim.GetBool("IsGrounded") ? 1 : 0;
            var blend = valid ? anim.GetLayerWeight(layer) : 0;
            var offset = grip ? Vector3.Distance(visual.position, pose.Center) : -1;
            var rtt = _seat == 0 ? 0 : _transport.GetCurrentRtt(NetworkManager.ServerClientId);
            float lowest = loose ? _players.Min(p => p.transform.position.y) : 0f;
            float a = _cones[0].position.y, b = _cones[1].position.y;
            _trace.WriteLine(FormattableString.Invariant($"{phase},{Clock-begin:F4},{rtt},{caster.transform.position.y:F4},{at.x:F4},{at.y:F4},{item.transform.position.y:F4},{item.HolderClientId},{_leaf.position.y:F4},{lowest:F4},{Mathf.Min(a,b):F4},{Mathf.Max(a,b):F4},{ground},{blend:F3},{l:F4},{r:F4},{visual.position.y:F4},{offset:F4},{_players.Count(a => a && a.IsSpawned)},{poseY:F4},{(grip && pose.AirGrip ? 1 : 0)},{_stone.position.y:F4},{coneView.position.y:F5},{_cones[0].position.y:F5},{visual.position.x:F5},{body.position.x:F5},{_stone.transform.position.y:F5},{(nut && nut.IsShell ? 1 : 0)}"));
        }
    }
}
#endif
