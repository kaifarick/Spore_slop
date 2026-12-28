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

public sealed class CrossingRun : MonoBehaviour
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly MethodInfo MoveInput = typeof(NetworkPlayerController).GetMethod("RequestMove", Private);
    static readonly MethodInfo Interact = typeof(NetworkPlayerController).GetMethod("GrabRpc", Private);
    static string Setting(string key) => Environment.GetEnvironmentVariable("LEAF_TEST_" + key);
    string _dir;
    NetworkManager _net;
    NetworkPlayerController[] _players;
    UnityTransport _transport;
    Rigidbody _cone;
    Rigidbody _stone;
    int _seat, _count;
    NetworkPlayerController _me;
    static double Clock => DateTime.UtcNow.Ticks * 1e-7;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Application.isEditor && !string.IsNullOrEmpty(Setting("DIR")))
            DontDestroyOnLoad(new GameObject("Local crossing test", typeof(CrossingRun)));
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
        _stone = FindFirstObjectByType<RollingStone>().GetComponent<Rigidbody>();
        _cone = FindObjectsByType<SaltCone>(FindObjectsSortMode.None)
            .OrderBy(x => x.NetworkObjectId).First().GetComponent<Rigidbody>();
        yield return Trial(start);
        _net.Shutdown();
        yield return new WaitForSecondsRealtime(.42f);
        File.WriteAllText(Path.Combine(_dir, _seat + ".done"), "done");
        Application.Quit();
    }

    static void Put(Rigidbody rb, Vector3 position)
    {
        rb.position = position;
        rb.rotation = Quaternion.identity;
        rb.linearVelocity = rb.angularVelocity = Vector3.zero;
        rb.WakeUp();
    }

    IEnumerator Trial(double start)
    {
        while (Clock < start) yield return null;
        var lamps = FindFirstObjectByType<ReedLanterns>();
        var flashes = (NetworkList<Vector3>)typeof(ReedLanterns).GetField("_flashes", Private).GetValue(lamps);
        var item = _cone.GetComponent<NetworkGrabbable>();
        var guest = _players[1].GetComponent<PlayerMovement>();
        if (_net.IsHost)
        {
            Put(_stone, new Vector3(12.24f, 2.95f, 1));
            guest.ResetState(new Vector3(12.24f, 3.08f, -.36f), Quaternion.identity);
        }

        bool go = false, stop = false, placed = false, held = false, thrown = false, jump = false, roll = false;
        using var report = new StreamWriter(Path.Combine(_dir, _seat + ".csv"));
        report.WriteLine("t,rtt,count,lights,sx,sy,sz,push,gx,gy,gz,holder,x,y,z");
        var end = new WaitForEndOfFrame();
        while (Clock - start < 25)
        {
            yield return end;
            var t = Clock - start;
            if (_seat == 1)
            {
                if (!go && t > .8)
                {
                    MoveInput.Invoke(_me, new object[]{Vector2.up, false, false});
                    go = true;
                }
                if (!stop && (_stone.transform.position.z > 4 || t > 3.25))
                {
                    MoveInput.Invoke(_me, new object[]{Vector2.zero, false, false});
                    stop = true;
                }
                if (!jump && t > 14)
                {
                    MoveInput.Invoke(_me, new object[]{Vector2.zero, false, true});
                    jump = true;
                }
            }

            // Only stage the initial poses. The host throws, the remote player
            // jumps and ordinary physics determine whether the loose cone flies.
            if (_net.IsHost)
            {
                if (!placed && t > 8)
                {
                    guest.ResetState(new Vector3(31.75f, 1.78f, -1.45f), Quaternion.identity);
                    _me.GetComponent<PlayerMovement>().ResetState(new Vector3(24.7f, 2.655f, -1.31f),
                        Quaternion.LookRotation(Vector3.right));
                    Put(_cone, new Vector3(25.22f, 1.815f, -1.31f));
                    placed = true;
                }
                if (!held && t > 8.25)
                {
                    Interact.Invoke(_me, new object[]{false});
                    held = true;
                }
                if (!thrown && t > 8.72)
                {
                    Interact.Invoke(_me, new object[]{true});
                    thrown = true;
                }
                if (!roll && t > 18)
                {
                    Put(_stone, new Vector3(26, 2.19f, 2.79f));
                    _stone.linearVelocity = Vector3.forward * 2.27f;
                    roll = true;
                }
            }
            var b = _stone.transform.position;
            var g = guest.transform.position;
            var c = _cone.transform.position;
            int lit = 0;
            for (int i = 0; i < flashes.Count; i++)
                if (flashes[i].y > 0) lit++;
            var rtt = _seat == 0 ? 0 : _transport.GetCurrentRtt(NetworkManager.ServerClientId);
            report.WriteLine(FormattableString.Invariant($"{t:F3},{rtt},{_players.Count(v=>v && v.IsSpawned)},{lit},{b.x:F3},{b.y:F3},{b.z:F3},{(guest.Pushing?1:0)},{g.x:F3},{g.y:F3},{g.z:F3},{item.HolderClientId},{c.x:F3},{c.y:F3},{c.z:F3}"));
        }
    }
}
#endif
