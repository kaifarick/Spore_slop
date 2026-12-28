// Unity Pipeline script run --file Tools/Tests/LeafCost.cs --entry LeafCost.Measure
// Run during Play Mode on NetworkPlayer at the lobby. Synthetic steady contacts,
// single-threaded. Time only the host's Advance, never setup, rendering or simulation.
using System;
using System.Reflection;
using System.Diagnostics;
using SporeSlop.NetworkPlay;
using SporeSlop.Player;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class LeafCost
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static GameObject Prefab(string name) =>
        AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + name + ".prefab");

    public static string Measure()
    {
        if (!Application.isPlaying) return "Enter Play Mode first";
        var root = new GameObject("Leaf CPU fixture");
        try
        {
            var top = new Vector3(100, 25, 100);
            var source = Prefab("NetworkForage").GetComponentInChildren<SpringLeaf>();
            var leaf = Object.Instantiate(source, top, Quaternion.identity, root.transform);
            var type = typeof(SpringLeaf);
            type.GetMethod("Bind", Flags).Invoke(leaf, new object[] { true });
            var tick = (Func<float,float>)type.GetMethod("Advance", Flags)
                .CreateDelegate(typeof(Func<float,float>), leaf);
            var land = type.GetMethod("Land", Flags);
            object[] args = land.GetParameters().Length == 2 ? new object[]{11f,0f} : new object[]{3.1f};
            var players = new PlayerMovement[4];
            var props = new Rigidbody[3];
            var times = new double[31];
            Physics.SyncTransforms();

            string Cost(int count, bool launch)
            {
                long alloc = 0;
                for (int batch = -3; batch < times.Length; ++batch)
                {
                    long ticks = 0;
                    for (int i = 0; i < (launch ? 40 : 1); ++i)
                    {
                        if (launch)
                        {
                            foreach (var m in players) m.ResetState(m.transform.position, Quaternion.identity);
                            foreach (var body in props) body.linearVelocity = Vector3.zero;
                            Physics.SyncTransforms();
                            land.Invoke(leaf, args);
                            for (int s=count; s<8; ++s) tick(.02f);
                        }
                        long startBytes = GC.GetAllocatedBytesForCurrentThread();
                        long start = Stopwatch.GetTimestamp();
                        for (int step=0; step<count; ++step) tick(.02f);
                        ticks += Stopwatch.GetTimestamp() - start;
                        if (batch >= 0) alloc += GC.GetAllocatedBytesForCurrentThread() - startBytes;
                    }
                    if(batch >= 0) times[batch] = 1e6 * ticks / Stopwatch.Frequency / count / (launch ? 40 : 1);
                }
                Array.Sort(times);
                return $"median={times[15]:F3}us p95={times[29]:F3}us alloc={alloc}B";
            }

            var empty = Cost(600, false);
            for (int i=0; i<4; ++i)
            {
                var go = new GameObject("Test player");
                go.transform.SetParent(root.transform);
                go.transform.position = top + new Vector3(i%2==0 ? -.7f : .7f, 1.08f, i<2 ? -1 : 1);
                go.AddComponent<CharacterController>();
                players[i] = go.AddComponent<PlayerMovement>();
            }
            for (int i=0; i<3; ++i)
            {
                var go = Object.Instantiate(Prefab(i==1 ? "SaltNut" : "SaltCone"), top, Quaternion.identity,root.transform);
                var shape = go.GetComponent<Collider>();
                var body = props[i] = go.GetComponent<Rigidbody>();
                body.isKinematic=false;
                shape.enabled=true;
                Physics.SyncTransforms();
                float bottom = shape.ClosestPoint(shape.bounds.center-Vector3.up*25).y;
                go.transform.position += new Vector3((i-1)*1.1f,top.y-bottom+.002f,0);
            }
            Physics.SyncTransforms();
            var load = Cost(600, false);
            var release = Cost(1, true);
            var compression = Cost(8, true);
            int lifted = Array.FindAll(players,p=>!p.IsGrounded).Length;
            int sent = Array.FindAll(props,p=>p.linearVelocity.y>1).Length;
            return $"empty {empty}, loaded {load}, release {release}, 8-step average {compression}, players {lifted}/4 props {sent}/3";
        }
        finally { Object.DestroyImmediate(root); }
    }
}
