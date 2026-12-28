// Temporary standalone fixture. Compile only for a local development test.
// The only network traffic is normal NGO gameplay on loopback.
#if UNITY_STANDALONE_OSX && (DEVELOPMENT_BUILD || UNITY_EDITOR)
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine.UI;
using System.Reflection;
using SporeSlop.NetworkPlay;
using SporeSlop.NetworkPickup;
using SporeSlop.Player;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public sealed class PartnerRun : MonoBehaviour
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly MethodInfo MoveInput = typeof(NetworkPlayerController).GetMethod("RequestMove", Private);
    static string Setting(string key) => Environment.GetEnvironmentVariable("LEAF_TEST_" + key);
    string _dir;
    NetworkManager _net;
    NetworkPlayerController[] _players;
    UnityTransport _transport;
    int _seat, _count;
    NetworkPlayerController _me;
    StreamWriter _trace;
    static double Clock => DateTime.UtcNow.Ticks * 1e-7;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Application.isEditor && !string.IsNullOrEmpty(Setting("DIR")))
            DontDestroyOnLoad(new GameObject("Local partner test", typeof(PartnerRun)));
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
        foreach (var label in FindObjectsByType<Text>(FindObjectsSortMode.None))
            if (label.text.Contains("IP хоста")) label.enabled = false;
        using (_trace = new StreamWriter(Path.Combine(_dir, _seat + ".csv")))
        {
            _trace.WriteLine("phase,t,rtt,count,roles,ax,ay,az,bx,by,bz,hipDistance,handGap,headX,headY");
            for (int i=0; i<3; i++)
            {
                yield return Trial(i,start+i*6.8);
                _trace.Flush();
            }
        }
        _net.Shutdown();
        yield return new WaitForSecondsRealtime(.42f);
        File.WriteAllText(Path.Combine(_dir, _seat + ".done"), "done");
        Application.Quit();
    }

    IEnumerator Trial(int phase, double start)
    {
        while (Clock < start) yield return null;
        int first = (_seat & ~1) + phase % 2;
        if (_net.IsHost)
        {
            for (int i=0; i<_count; i++)
            {
                bool passenger = i % 2 != phase % 2;
                var m = _players[i].GetComponent<PlayerMovement>();
                var pos = new Vector3(i < 2 ? -4.8f : -7.5f, 1.08f, passenger ? 5.8f : 4.7f);
                m.ResetState(pos, Quaternion.LookRotation(passenger ? Vector3.back : Vector3.forward));
            }
            Physics.SyncTransforms();
        }
        var rides = _players.Select(a => a.GetComponent<ShoulderRide>()).ToArray();
        var rider = rides[first^1];
        var lower = rides[first];
        var upperRig = rider.GetComponentInChildren<Animator>();
        var baseRig = lower.GetComponentInChildren<Animator>();
        var hand = baseRig.GetBoneTransform(HumanBodyBones.LeftHand);
        var foot = upperRig.GetBoneTransform(HumanBodyBones.LeftFoot);
        var hips = upperRig.GetBoneTransform(HumanBodyBones.Hips);
        var head = upperRig.GetBoneTransform(HumanBodyBones.Head);
        var cam = Camera.main;
        var aim = FindFirstObjectByType<Unity.Cinemachine.CinemachinePanTilt>();
        aim.PanAxis.Value = 0;
        aim.TiltAxis.Value = 16;
        var end = new WaitForEndOfFrame();
        int step = 0;
        bool driver = first == _seat;
        void Move(Vector2 dir, bool jump = false) => MoveInput.Invoke(_me,new object[]{dir,false,jump});
        while (Clock - start < 6.65)
        {
            double t = Clock - start;
            if (step == 0 && t >= (driver ? .75 : 1.48))
            {
                rides[_seat].Press();
                ++step;
            }
            if (step == 1 && t >= 2.45)
            {
                if (driver) Move(Vector2.up);
                ++step;
            }
            if (step == 2 && t >= 2.96)
            {
                if (driver && phase == 1) Move(Vector2.up,true);
                else if (!driver && phase == 1) Move(Vector2.right);
                ++step;
            }
            if (step == 3 && t >= 3.10)
            {
                if (!driver && phase != 2) Move(phase == 1 ? Vector2.right : Vector2.zero,true);
                if (driver && phase == 2) lower.Press();
                ++step;
            }
            if (step == 4 && t >= 3.42)
            {
                Move(Vector2.zero);
                ++step;
            }
            yield return end;
            if (step == 1 && t >= 2.17)
            {
                var file = Path.Combine(_dir,$"{phase}-{_seat}.jpg");
                if (!File.Exists(file))
                {
                    var shot = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(file,shot.EncodeToJPG(94));
                    Destroy(shot);
                }
            }
            var a = lower.transform.position;
            var b = rider.transform.position;
            var roles = string.Concat(rides.Select(r => r.Carrying ? "C" : r.Riding ? "P" : "-"));
            var view = cam.WorldToViewportPoint(head.position);
            float gap = Vector3.Distance(hand.position,foot.position);
            var rtt = _seat==0 ? 0 : _transport.GetCurrentRtt(NetworkManager.ServerClientId);
            _trace.WriteLine(FormattableString.Invariant($"{phase},{Clock-start:F3},{rtt},{_players.Count(v=>v && v.IsSpawned)},{roles},{a.x:F3},{a.y:F3},{a.z:F3},{b.x:F3},{b.y:F3},{b.z:F3},{Vector3.Distance(a,hips.position):F3},{gap:F3},{view.x:F3},{view.y:F3}"));
        }
    }
}
#endif
