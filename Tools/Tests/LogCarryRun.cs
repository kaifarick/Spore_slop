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

public sealed class LogCarryRun : MonoBehaviour
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly MethodInfo MoveInput = typeof(NetworkPlayerController).GetMethod("RequestMove", Private);
    static readonly MethodInfo Interact = typeof(NetworkPlayerController).GetMethod("GrabRpc", Private);
    static string Setting(string key) => Environment.GetEnvironmentVariable("LEAF_TEST_" + key);
    string _dir;
    NetworkManager _net;
    NetworkPlayerController[] _players;
    UnityTransport _transport;
    SharedLog _wood;
    int _seat, _count;
    NetworkPlayerController _me;
    StreamWriter _trace;
    static double Clock => DateTime.UtcNow.Ticks * 1e-7;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Application.isEditor && !string.IsNullOrEmpty(Setting("DIR")))
            DontDestroyOnLoad(new GameObject("Local log test", typeof(LogCarryRun)));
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
        _wood = FindFirstObjectByType<SharedLog>();
        if (_seat == 0)
        {
            for(int i=0;i<_count;i++)
            {
                var place = i < 2 ? new Vector3(i == 0 ? -.47f : 4.47f, 1.05f, -3.65f)
                    : new Vector3(i == 2 ? .72f : 3.28f, 1.05f, 1.13f);
                _players[i].GetComponent<PlayerMovement>().ResetState(place,
                    Quaternion.LookRotation(i == 0 ? Vector3.right : i == 1 ? Vector3.left : Vector3.back));
            }
            // Side camera on the host for wrist inspection. Guests use the normal view.
            Camera.main.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled = false;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                canvas.enabled = false;
        }
        else
        {
            var pan = FindFirstObjectByType<Unity.Cinemachine.CinemachinePanTilt>();
            if (pan)
            {
                pan.PanAxis.Value = _seat==1 ? -90 : 180;
                pan.TiltAxis.Value = 12;
            }
        }
        using (_trace = new StreamWriter(Path.Combine(_dir, _seat + ".csv")))
        {
            _trace.WriteLine("t,rtt,holders,x,y,z,axisZ,l,r,gap");
            yield return Trial(start);
        }
        if (_net.IsListening) _net.Shutdown();
        yield return new WaitForSecondsRealtime(.42f);
        File.WriteAllText(Path.Combine(_dir, _seat + ".done"), "done");
        Application.Quit();
    }

    void LateUpdate()
    {
        if (!_wood || _seat != 0) return;
        var center = _wood.transform.position;
        center.y = .88f;
        Camera.main.fieldOfView = 40;
        Camera.main.transform.position = center + new Vector3(-.72f,2.1f,-6.27f);
        Camera.main.transform.LookAt(center);
    }

    float FurthestWrist(NetworkPlayerController actor)
    {
        var rig = actor.GetComponentInChildren<Animator>();
        float gap = 0;
        foreach (var hand in new[] {HumanBodyBones.LeftHand, HumanBodyBones.RightHand})
        {
            var p = _wood.transform.InverseTransformPoint(rig.GetBoneTransform(hand).position);
            var closest = new Vector3(Mathf.Clamp(p.x,-1.9f,1.9f), Mathf.Clamp(p.y,-.24f,.24f),
                Mathf.Clamp(p.z,-.24f,.24f));
            gap = Mathf.Max(gap,Vector3.Distance(p,closest));
        }
        return gap;
    }

    IEnumerator Trial(double start)
    {
        var endFrame = new WaitForEndOfFrame();
        int step = 0, shot = 0, frame = -1;
        bool record = _seat == 0 && Setting("CAPTURE") == "1";
        double[] when = { .55, 3.62, 4.94, 5.74, 6.34, 6.79, 7.75, 9.12, 10.56, 11.8 };
        int solo = 0;
        double[] pivot = { 1.15, 2.24, 3.15 };
        double[] shots = { 3.37, 4.68, 5.61, 7.56, 8.8, 10.32, 11.61 };
        while (Clock - start < 13.05)
        {
            double t = Clock - start;
            if (_seat == 0 && solo < pivot.Length && t >= pivot[solo])
            {
                var move = solo == 0 ? Vector2.left : solo == 1 ? Vector2.up : Vector2.zero;
                MoveInput.Invoke(_me, new object[]{move,false,false});
                solo++;
            }
            if (step < when.Length && t >= when[step])
            {
                if (_seat == 1 && step == 8) yield break;
                if ((_seat == 0 && step is 0 or 9) || (_seat == 1 && step is 1 or 6 or 7))
                    Interact.Invoke(_me,new object[]{false});
                if (_seat < 2 && step >= 2 && step <= 5)
                {
                    Vector2 dir = step == 2 || step == 4 && _seat == 0 ? Vector2.up :
                        step == 4 ? Vector2.down : Vector2.zero;
                    MoveInput.Invoke(_me, new object[]{dir,false,false});
                }
                step++;
            }
            yield return endFrame;
            if (!_net.IsListening) yield break;
            var center = _wood.transform.position;
            var axis = _wood.transform.right;
            float gap = 0;
            int n = 0;
            foreach (var p in _players)
            {
                if (!p || !p.GetComponent<PlayerGrab>().Log) continue;
                n++;
                gap = Mathf.Max(gap,FurthestWrist(p));
            }
            var rtt = _seat == 0 ? 0 : _transport.GetCurrentRtt(NetworkManager.ServerClientId);
            _trace.WriteLine(FormattableString.Invariant($"{t:F4},{rtt},{n},{center.x:F4},{center.y:F4},{center.z:F4},{axis.z:F4},{center.y-1.9f*axis.y:F4},{center.y+1.9f*axis.y:F4},{gap:F4}"));
            if (record && t >= 0 && (int)(t * 30) > frame)
            {
                frame = (int)(t * 30);
                var view = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(_dir, $"{frame:D4}.jpg"), view.EncodeToJPG(94));
                Destroy(view);
            }
            if (shot < shots.Length && t >= shots[shot])
            {
                if (_seat == 0 || shot == 1 || shot == 3)
                {
                    var screen = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(_dir,$"{_seat}-{shot}.png"),screen.EncodeToPNG());
                    Destroy(screen);
                }
                shot++;
            }
        }
    }
}
#endif
