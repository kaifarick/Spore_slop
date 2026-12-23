using System;
using System.Collections.Generic;
using SporeSlop.Genetics;
using UnityEngine;

namespace SporeSlop.Player
{
    // One compatible skin on the shared animated skeleton. Appendages can own extra bones.
    [CreateAssetMenu(menuName = "SporeSlop/Creature form")]
    public sealed class CreatureForm : ScriptableObject
    {
        [Serializable]
        public struct Module
        {
            public LocusDefinition trait;
            public string[] shapes;
            public string[] sockets;
            [Range(0.01f, 1f)] public float strength;
        }

        public string id, displayName;
        [Tooltip("Keep this form available to existing lineages, but hide it from new founders and previews.")]
        public bool archived;
        [Tooltip("Rounded visual head bounds in head-bone space, in metres at normal size.")]
        public Vector3 headCenter = new(0f, .13f, .08f), headHalfSize = new(.31f, .25f, .3f);
        [Min(0f)] public float headRounding = .15f;
        [Tooltip("Extra forward reach of the muzzle and body sink at a free stop, in metres.")]
        [Range(0f, .12f)] public float stopReach, stopSink;
        public Texture2D portrait;
        public SkinnedMeshRenderer source;
        public Material material;
        [Tooltip("Outward offset per shoulder in metres on the visual rig at rest and with a full belly.")]
        public Vector2 shoulderOffsets;
        public Module[] modules;

        static readonly string[] Animated = { "Blink", "LookRight", "LookLeft", "LookUp", "LookDown",
            "Inhale", "GillLow", "GillMid", "GillHigh" };

        // Support distance of a box with rounded corners along the floor normal.
        internal float HeadExtent(Vector3 normal)
        {
            float radius = Mathf.Min(headRounding, Mathf.Min(headHalfSize.x, Mathf.Min(headHalfSize.y, headHalfSize.z)));
            Vector3 direction = new(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
            return Vector3.Dot(direction, headHalfSize - radius * Vector3.one) + radius;
        }

        internal Transform[] MapBones(SkinnedMeshRenderer target)
        {
            if (!source || !source.sharedMesh || !material || string.IsNullOrWhiteSpace(displayName))
                throw new InvalidOperationException($"Incomplete form {id}");
            var core = target.bones;
            var incoming = source.bones;
            if (core.Length != incoming.Length) throw new InvalidOperationException($"Incompatible bone count on {id}");
            var byName = new Dictionary<string, int>();
            for (int i = 0; i < core.Length; i++) byName.Add(core[i].name, i);
#if UNITY_EDITOR
            var poses = target.sharedMesh.bindposes;
            var next = source.sharedMesh.bindposes;
#endif
            for (int i = 0; i < incoming.Length; i++)
            {
                string key = incoming[i].name;
                if (!byName.Remove(key, out int index))
                    throw new InvalidOperationException($"Missing or duplicate bone {key} on {id}");
#if UNITY_EDITOR
                for (int j = 0; j < 16; j++)
                    if (Mathf.Abs(poses[index][j] - next[i][j]) > 0.0001f)
                        throw new InvalidOperationException($"Incompatible bind pose {id}/{key}");
#endif
                incoming[i] = core[index];
            }
            return incoming;
        }

        internal void Validate(DiploidGenome rules, Dictionary<string, Transform> sockets)
        {
            var mesh = source.sharedMesh;
            var keys = new HashSet<string>(Animated);
            foreach (var key in Animated)
                if (mesh.GetBlendShapeIndex(key) < 0)
                    throw new InvalidOperationException($"Missing animation shape {id}/{key}");
            var used = new HashSet<string>();
            var defined = new HashSet<LocusDefinition>();
            foreach (var module in modules)
            {
                if (!module.trait || !defined.Add(module.trait) || !(module.strength > 0 && module.strength <= 1) ||
                    (module.shapes.Length + module.sockets.Length == 0 &&
                     (module.trait.Dimension == Proportion.None || module.trait.SizeDelta == 0)))
                    throw new InvalidOperationException($"Missing or duplicate mutation binding on {id}");
                rules.VisibleBit(module.trait);
                foreach (string shape in module.shapes)
                    if (!keys.Add(shape) || mesh.GetBlendShapeIndex(shape) < 0)
                        throw new InvalidOperationException($"Missing or occupied shape {id}/{shape}");
                foreach (string slot in module.sockets)
                    if (!used.Add(slot) || !sockets.ContainsKey(slot))
                        throw new InvalidOperationException($"Missing or occupied socket {id}/{slot}");
            }
            if (defined.Count != rules.Loci.Count)
                throw new InvalidOperationException($"Not all traits have a binding on {id}");
        }
    }
}
