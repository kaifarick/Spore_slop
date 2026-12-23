using System;
using System.Collections.Generic;
using SporeSlop.Genetics;
using UnityEngine;

namespace SporeSlop.Player
{
    internal enum GrowthPart { None, Arms, Gills, Belly, Fins, Plates, LongArms, LongLegs, LargeHead, Broad,
        ShortArms, ShortLegs, SmallHead, Slim }

    // Per-rig presentation only. The visual root is at the soles. Gameplay owns the capsule.
    [DefaultExecutionOrder(1100)]
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class PlyukhAppearance : MonoBehaviour
    {
        [SerializeField] SkinnedMeshRenderer skin;
        [SerializeField, Range(0.8f, 1.25f)] float stature = 1f;
        [SerializeField, Range(0f, 1f)] float leftForearm, rightForearm, girth, gillFan;
        [Serializable]
        public struct Socket
        {
            public string id;
            public Transform root;
        }

        public CreatureForm[] forms;
        public Socket[] sockets;

        internal CreatureForm[] SelectableForms() => Array.FindAll(forms, form => !form.archived);

        sealed class Binding
        {
            public int[] Shapes;
            public Transform[] Mounts;
            public ushort Bit;
            public float Strength, From, Value;
        }

        Binding[] _bindings = Array.Empty<Binding>();
        Vector3 _from, _to;
        Vector2 _fromOrnaments, _toOrnaments;
        ushort _target;
        Vector4 _fromSize, _toSize;
        ProportionPose _pose;
        Vector2 _shoulderOffsets;
        PlayerRagdoll _ragdoll;
        internal CreatureForm Form { get; private set; }
        internal MutationDisplay Display { get; private set; }
        internal Vector4 SizeDelta { get; private set; }

        void LateUpdate()
        {
            Display?.Tick();
            float shoulders = Mathf.Lerp(_shoulderOffsets.x, _shoulderOffsets.y, Belly);
            float headLift = _ragdoll && Form ? _ragdoll.HeadLift(Form, 1f + SizeDelta.z) : 0f;
            if (SizeDelta == Vector4.zero && shoulders == 0f && headLift == 0f)
            {
                _pose?.Reset();
                return;
            }
            _pose ??= new ProportionPose(this);
            _pose.Apply(SizeDelta, shoulders, headLift);
        }

        void OnDisable() => _pose?.Reset();
        void OnDestroy() => Display?.Dispose();

        internal void BindForm(string id, DiploidGenome rules)
        {
            var form = Array.Find(forms, f => f.id == id);
            if (!form) throw new InvalidOperationException($"Unknown form {id}");
            if (Display == null)
            {
                Display = new MutationDisplay(this);
                Array.Resize(ref sockets, sockets.Length + 2);
                sockets[^2] = new Socket { id = "cheeks", root = Display.Cheeks };
                sockets[^1] = new Socket { id = "spring", root = Display.Spring };
            }
            var mounts = new Dictionary<string, Transform>();
            foreach (var socket in sockets)
            {
                if (!socket.root || !socket.root.IsChildOf(transform) || string.IsNullOrEmpty(socket.id) ||
                    socket.root.GetComponentInChildren<Collider>(true) || socket.root.GetComponentInChildren<Rigidbody>(true) ||
                    mounts.ContainsValue(socket.root))
                    throw new InvalidOperationException($"Bad cosmetic socket {socket.id}");
                mounts.Add(socket.id, socket.root);
            }
            _pose?.Dispose();
            _pose = null;
            var bones = form.MapBones(skin);
            form.Validate(rules, mounts);
            ResetTraits();
            Form = form;
            _shoulderOffsets = form.shoulderOffsets;
            skin.sharedMesh = form.source.sharedMesh;
            skin.bones = bones;
            skin.sharedMaterial = form.material;
            Display.Fit(form);
            for (int i = 0; i < skin.sharedMesh.blendShapeCount; ++i)
                skin.SetBlendShapeWeight(i, 0f);
            _bindings = Array.ConvertAll(form.modules, m => new Binding
            {
                Bit = rules.VisibleBit(m.trait),
                Shapes = Array.ConvertAll(m.shapes, key => skin.sharedMesh.GetBlendShapeIndex(key)),
                Mounts = Array.ConvertAll(m.sockets, key => mounts[key]),
                Strength = m.strength
            });
            GetComponent<PlyukhGait>()?.BindSkin();
            skin.GetComponent<CreatureBlink>()?.BindSkin();
        }

        // Snapshot interrupted growth at its displayed weight, never at the old destination.
        internal void Show(DiploidGenome rules, BodyExpression expression, float seconds)
        {
            var traits = rules.Resolve(expression);
            _target = expression.Visible;
            _fromSize = SizeDelta;
            var added = traits.Proportions - _toSize;
            _toSize = traits.Proportions;
            foreach (var binding in _bindings) binding.From = binding.Value;
            _from = _traits;
            _fromOrnaments = _ornaments;
            var previous = _to;
            var previousOrnaments = _toOrnaments;
            _to = new Vector3(traits.Forearms, traits.GillFan, traits.Girth);
            _toOrnaments = new Vector2(traits.Fins, traits.Plates);
            if (seconds <= 0f)
                Blend(1f);
            else if (added != Vector4.zero)
                GrowthStarted?.Invoke(added.x < 0 ? GrowthPart.ShortArms : added.x > 0 ? GrowthPart.LongArms :
                    added.y < 0 ? GrowthPart.ShortLegs : added.y > 0 ? GrowthPart.LongLegs :
                    added.z < 0 ? GrowthPart.SmallHead : added.z > 0 ? GrowthPart.LargeHead :
                    added.w < 0 ? GrowthPart.Slim : GrowthPart.Broad, seconds);
            else
                BeginGrowth(_to - previous, _toOrnaments - previousOrnaments, seconds);
        }

        internal void Blend(float t)
        {
            SizeDelta = Vector4.Lerp(_fromSize, _toSize, t);
            SetTraits(Vector3.Lerp(_from, _to, t), Vector2.Lerp(_fromOrnaments, _toOrnaments, t));
            foreach (var b in _bindings)
            {
                b.Value = Mathf.Lerp(b.From, (_target & b.Bit) != 0 ? b.Strength : 0f, t);
                foreach (var mount in b.Mounts) Grow(mount, b.Value);
            }
            UpdateShapes();
        }

        internal SkinnedMeshRenderer Skin => skin;
        Vector3 _traits;
        Vector2 _ornaments;
        internal float Arms => _traits.x;
        internal float Gills => _traits.y;
        internal float Belly => _traits.z;
        internal float Fins => _ornaments.x;
        internal float Plates => _ornaments.y;
        internal event System.Action<GrowthPart, float> GrowthStarted;

        // Only a live increase has an onset. A joining peer receives the settled look.
        internal void BeginGrowth(Vector3 shapesAdded, Vector2 ornamentsAdded, float seconds)
        {
            var part = shapesAdded.x > 0f ? GrowthPart.Arms :
                shapesAdded.y > 0f ? GrowthPart.Gills :
                shapesAdded.z > 0f ? GrowthPart.Belly :
                ornamentsAdded.x > 0f ? GrowthPart.Fins :
                ornamentsAdded.y > 0f ? GrowthPart.Plates : GrowthPart.None;
            if (part != GrowthPart.None)
                GrowthStarted?.Invoke(part, seconds);
        }

        // Age is visible to the party, unlike the owner's private lifespan and alleles.
        MaterialPropertyBlock _ageTint;
        internal void SetAge(byte stage)
        {
            if (skin == null || (stage == 0 && _ageTint == null)) return;
            _ageTint ??= new MaterialPropertyBlock();
            skin.GetPropertyBlock(_ageTint);
            _ageTint.SetColor("_BaseColor", stage == 2 ? new Color(.86f, .96f, 1f) :
                stage == 1 ? new Color(.97f, .99f, 1f) : Color.white);
            skin.SetPropertyBlock(_ageTint);
        }

        internal void ResetTraits()
        {
            Display?.Reset();
            SetAge(0);
            _pose?.Reset();
            Form = null;
            _shoulderOffsets = Vector2.zero;
            _fromSize = _toSize = Vector4.zero;
            _target = 0;
            _to = Vector3.zero;
            _toOrnaments = Vector2.zero;
            Blend(1f);
            GrowthStarted?.Invoke(GrowthPart.None, 0f);
        }

        internal void SetTraits(Vector3 traits, Vector2 ornaments)
        {
            _traits = traits;
            _ornaments = ornaments;
        }

        static void Grow(Transform mount, float amount)
        {
            if (mount == null)
                return;
            bool visible = amount > 0f;
            mount.localScale = Vector3.one * (visible ? amount : 1f);
            if (mount.gameObject.activeSelf != visible)
                mount.gameObject.SetActive(visible);
        }

        void Awake()
        {
            _ragdoll = GetComponentInParent<PlayerRagdoll>();
            Apply(stature, leftForearm, rightForearm, girth, gillFan);
        }

#if UNITY_EDITOR
        // Preview Inspector changes during Play Mode, on the main thread.
        bool _preview;
        void OnValidate() => _preview = true;
        void Update()
        {
            if (!_preview)
                return;
            _preview = false;
            Apply(stature, leftForearm, rightForearm, girth, gillFan);
        }
#endif

        public void Apply(float height, float left, float right, float body, float gills)
        {
            stature = Mathf.Clamp(height, 0.8f, 1.25f);
            transform.localScale = Vector3.one * stature;
            leftForearm = Mathf.Clamp01(left);
            rightForearm = Mathf.Clamp01(right);
            girth = Mathf.Clamp01(body);
            gillFan = Mathf.Clamp01(gills);
            UpdateShapes();
        }

        void UpdateShapes()
        {
            // Keep the original authoring sliders available independently of module bindings.
            foreach (var b in _bindings)
                foreach (int index in b.Shapes)
                    skin.SetBlendShapeWeight(index, b.Value * 100f);

            if (_bindings.Length == 0 || leftForearm + rightForearm + gillFan + girth > 0f)
            {
                Preview("ForearmL", leftForearm);
                Preview("ForearmR", rightForearm);
                Preview("GillFan", gillFan);
                Preview("Girth", girth);
            }
        }

        void Preview(string shape, float amount)
        {
            int index = skin.sharedMesh.GetBlendShapeIndex(shape);
            if (index < 0) return;
            float weight = amount * 100f;
            if (_bindings.Length > 0) weight = Mathf.Max(weight, skin.GetBlendShapeWeight(index));
            skin.SetBlendShapeWeight(index, weight);
        }
    }
}
