using System.Collections.Generic;
using UnityEngine;

namespace SporeSlop.Player
{
    // A render-only palette. The Animator, ragdoll joints, IK targets and colliders always
    // use the original bones. Evaluate after their final pose, including recovery blends.
    internal sealed class ProportionPose
    {
        readonly struct Bone
        {
            public readonly Transform Source, View;

            public Bone(Transform source, Transform view)
            {
                Source = source;
                View = view;
            }

            public void Copy(Vector3 offset, Vector3 scale)
            {
                View.SetPositionAndRotation(Source.position + offset, Source.rotation);
                View.localScale = scale;
            }

            // The common rig's limb segments run along local Y, in unit scale.
            public void Segment(Vector3 start, Vector3 end, Transform next, float thickness)
            {
                var old = next.position - Source.position;
                var axis = end - start;
                View.SetPositionAndRotation(start, Quaternion.FromToRotation(old, axis) * Source.rotation);
                View.localScale = new Vector3(thickness, axis.magnitude / Mathf.Max(.001f, old.magnitude), thickness);
            }
        }

        sealed class Limb
        {
            readonly Bone _upper, _lower;
            readonly Transform _tip;
            readonly Bone[] _distal;
            readonly float _side;

            public Limb(Bone upper, Bone lower, Transform tip, List<Bone> remaining, float side)
            {
                _upper = upper;
                _lower = lower;
                _tip = tip;
                _distal = remaining.FindAll(b => b.Source.IsChildOf(tip)).ToArray();
                _side = side;
                remaining.RemoveAll(b => b.Source == upper.Source || b.Source == lower.Source || b.Source.IsChildOf(tip));
            }

            public void Pose(Vector3 offset, float length, float thickness, float pin, Vector3 pole,
                Quaternion spread, float kneeSupport = 0f)
            {
                Vector3 root = _upper.Source.position, joint = _lower.Source.position, tip = _tip.position;
                Vector3 a = root + offset;
                Vector3 b = a + spread * (joint - root) * length;
                Vector3 c = a + spread * (tip - root) * length;
                if (pin > 0f && (offset != Vector3.zero || length != 1f))
                {
                    c = Vector3.Lerp(c, tip, pin);
                    // Preserve elbow/knee bend direction, using an anatomical hint near extension.
                    // A fixed contact wins over exact segment length on an unreachable frame.
                    Vector3 axis = c - a;
                    float d = Mathf.Max(.001f, axis.magnitude);
                    axis /= d;
                    float first = (joint - root).magnitude * length;
                    float second = (tip - joint).magnitude * length;
                    // If the target lies beyond shortened limbs, extend both segments
                    // in their original ratio rather than putting the stretch in one joint.
                    bool extended = d >= first + second;
                    float along = extended ? d * first / Mathf.Max(.001f, first + second)
                        : Mathf.Clamp((d*d + first*first - second*second) / (2f*d), 0f, d);
                    float bend = extended ? 0f : Mathf.Sqrt(Mathf.Max(0f, first*first - along*along));
                    Vector3 natural = Vector3.ProjectOnPlane(joint - root, tip - root);
                    Vector3 hinge = Vector3.ProjectOnPlane(natural + pole * Mathf.Max(0, .045f - natural.magnitude), axis);
                    b = a + axis * along + hinge.normalized * bend;
                }
                // A longer shin can force the knee through a tread even with the foot planted.
                if (b.y < joint.y && kneeSupport > 0f)
                    b = Vector3.Lerp(b, joint, kneeSupport);
                _upper.Segment(a, b, _lower.Source, thickness);
                _lower.Segment(b, c, _tip, thickness);
                foreach (var bone in _distal) bone.Copy(c - tip, Vector3.one);
            }

            public void Arm(Transform rig, Vector3 rise, Vector4 delta, float pin, float support, float shoulders)
            {
                var lateral = _side * rig.right;
                var shoulder = lateral * ((shoulders + delta.w * .15f) * rig.lossyScale.x);
                // Clear wide bellies and knees on the display skeleton only. Never
                // widen the physical get-up pose or rotate an arm away from a grip.
                float clearance = 45f * shoulders + 19f * Mathf.Max(0, delta.w) + 7f * Mathf.Abs(delta.x)
                    + 12f * Mathf.Max(0, -delta.w) + 30f * Mathf.Max(0, -delta.x) * Mathf.Max(0, delta.w);
                var spread = Quaternion.AngleAxis(_side * clearance * (1f - pin) * support, rig.forward);
                Pose(rise + shoulder, 1 + delta.x, 1 + .26f * delta.w, pin, lateral * .65f - rig.forward, spread);
            }
        }

        readonly struct Mount
        {
            readonly Transform _root, _parent;
            readonly Vector3 _position;
            readonly Quaternion _rotation;

            public Mount(Transform root, Transform displayParent)
            {
                _root = root;
                _parent = displayParent;
                _position = root.localPosition;
                _rotation = root.localRotation;
            }

            public void Follow()
            {
                _root.SetPositionAndRotation(_parent.TransformPoint(_position), _parent.rotation * _rotation);
            }

            public void Reset() => _root.SetLocalPositionAndRotation(_position, _rotation);
        }

        readonly Animator _animator;
        readonly PlayerRagdoll _ragdoll;
        readonly LedgeRescue _ledge;
        readonly PlayerGrab _grab;
        readonly PlayerMovement _movement;
        readonly Transform _rig, _hips, _leftAnkle, _rightAnkle;
        readonly SkinnedMeshRenderer _skin;
        readonly Transform[] _source, _display;
        readonly Bone[] _trunk, _head;
        readonly Bone _chest, _upperChest, _neck;
        readonly Mount[] _mounts;
        readonly Limb _leftArm, _rightArm, _leftLeg, _rightLeg;
        readonly int _upperLayer;
        bool _active;
        float _support = 1f, _pin, _risePin;

        public ProportionPose(PlyukhAppearance body)
        {
            _rig = body.transform;
            _animator = body.GetComponent<Animator>();
            _ragdoll = body.GetComponentInParent<PlayerRagdoll>();
            _ledge = body.GetComponentInParent<LedgeRescue>();
            _grab = body.GetComponentInParent<PlayerGrab>();
            _movement = body.GetComponentInParent<PlayerMovement>();
            _upperLayer = _animator.GetLayerIndex("UpperBody");
            _skin = body.Skin;
            _source = _skin.bones;
            _display = new Transform[_source.Length];
            var remaining = new List<Bone>();
            var bySource = new Dictionary<Transform, Bone>();
            var palette = new GameObject("Proportion bones").transform;
            palette.SetParent(_rig, false);
            for (int i = 0; i < _source.Length; i++)
            {
                Transform view = new GameObject("Skin " + _source[i].name).transform;
                view.SetParent(palette, false);
                var bone = new Bone(_source[i], view);
                _display[i] = view;
                remaining.Add(bone);
                bySource.Add(_source[i], bone);
            }

            Transform Get(HumanBodyBones id) => _animator.GetBoneTransform(id);
            Limb Chain(HumanBodyBones top, HumanBodyBones mid, HumanBodyBones end, float side) =>
                new(bySource[Get(top)], bySource[Get(mid)], Get(end), remaining, side);
            _leftArm = Chain(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, -1);
            _rightArm = Chain(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 1);
            _leftLeg = Chain(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, -1);
            _rightLeg = Chain(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 1);
            _hips = Get(HumanBodyBones.Hips);
            _chest = bySource[Get(HumanBodyBones.Chest)];
            _upperChest = bySource[Get(HumanBodyBones.UpperChest)];
            _neck = bySource[Get(HumanBodyBones.Neck)];
            _leftAnkle = Get(HumanBodyBones.LeftFoot);
            _rightAnkle = Get(HumanBodyBones.RightFoot);
            var head = Get(HumanBodyBones.Head);
            _head = remaining.FindAll(b => b.Source.IsChildOf(head)).ToArray();
            _trunk = remaining.FindAll(b => !b.Source.IsChildOf(head)).ToArray();
            var mounts = new List<Mount>();
            foreach (var socket in body.sockets)
                if (bySource.TryGetValue(socket.root.parent, out var bone))
                    mounts.Add(new Mount(socket.root, bone.View));
            _mounts = mounts.ToArray();
        }

        public void Reset()
        {
            if (!_active) return;
            _skin.bones = _source;
            foreach (var mount in _mounts) mount.Reset();
            _active = false;
            _support = 1f;
            _pin = _risePin = 0f;
        }

        public void Dispose()
        {
            Reset();
            Object.Destroy(_display[0].parent.gameObject);
        }

        public void Apply(Vector4 delta, float shoulders, float headLift)
        {
            if (!_active)
            {
                _skin.bones = _display;
                _active = true;
            }

            bool loose = _ragdoll && (_ragdoll.IsRagdolled || _ragdoll.IsGettingUp);
            bool hanging = _ledge && _ledge.Busy;
            bool seated = _movement && _movement.OnShoulders;
            bool holding = seated || (_movement && _movement.CarryingPartner) || _grab && (_grab.Held || _grab.Log || _grab.Pose.Active || _grab.ShowCatchPose);
            float layer = _upperLayer >= 0 && !loose ? _animator.GetLayerWeight(_upperLayer) : 0;
            _pin = Mathf.MoveTowards(_pin, hanging || holding ? 1f : layer, 12f * Time.deltaTime);
            // During the push and plant, long limbs must end at the same contacts as the common rig.
            _risePin = Mathf.MoveTowards(_risePin, _ragdoll && _ragdoll.IsGettingUp ? 1f : 0f, 6f * Time.deltaTime);
            _support = Mathf.MoveTowards(_support, loose || hanging || seated ? 0f : 1f, 9f * Time.deltaTime);

            var up = _rig.up;
            float hipHeight = Mathf.Max(Vector3.Dot(_hips.position - _leftAnkle.position, up),
                Vector3.Dot(_hips.position - _rightAnkle.position, up));
            hipHeight = Mathf.Clamp(hipHeight, 0f, .9f * _rig.lossyScale.y);
            Vector3 rise = up * (delta.y * hipHeight * _support);
            Vector3 girth = new Vector3(1 + delta.w, 1, 1 + delta.w * .55f);
            foreach (var bone in _trunk) bone.Copy(rise, girth);
            // Share the visual clearance with the upper spine so a large muzzle stays
            // connected to the shoulders. The physical neck and carried body stay untouched.
            Vector3 neckRise = Vector3.up * headLift;
            if (headLift > 0f)
            {
                _chest.Copy(rise + .25f * neckRise, girth);
                _upperChest.Copy(rise + .5f * neckRise, girth);
                _neck.Copy(rise + .8f * neckRise, girth);
            }
            var headScale = Vector3.one * (1f + delta.z);
            Vector3 headOffset = rise + neckRise;
            foreach (var bone in _head) bone.Copy(headOffset, headScale);
            float handPin = Mathf.Max(_pin, _risePin);
            float footPin = Mathf.Max(_support, _risePin);
            _leftArm.Arm(_rig, rise, delta, handPin, _support, shoulders);
            _rightArm.Arm(_rig, rise, delta, handPin, _support, shoulders);
            _leftLeg.Pose(rise, 1 + delta.y, 1 + .35f * delta.w, footPin, _rig.forward, Quaternion.identity, _risePin);
            _rightLeg.Pose(rise, 1 + delta.y, 1 + .35f * delta.w, footPin, _rig.forward, Quaternion.identity, _risePin);
            foreach (var mount in _mounts) mount.Follow();
        }
    }
}
