using System.Collections.Generic;
using UnityEngine;

namespace SporeSlop.Player
{
    [DisallowMultipleComponent, RequireComponent(typeof(PlyukhAppearance))]
    public sealed partial class PlyukhGait : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.08f)] float hipSway = 0.047f;
        [SerializeField, Range(0f, 0.08f)] float compression = 0.046f;
        [SerializeField, Range(0f, 0.12f)] float stepWidth = 0.078f;
        [SerializeField, Range(0f, 20f)] float spineTwist = 11f;
        [SerializeField, Range(0f, 12f)] float headNod = 5.5f;
        [SerializeField, Range(0f, 6f)] float attentionRange = 3.8f;
        [SerializeField] PlyukhIdle idle = new();
        [SerializeField] PlyukhMutationPose mutation = new();
        internal PlyukhIdle Idle => idle;
        internal float GrowthInertia => mutation.Inertia;

        // Other displayed creatures are valid targets even on a client with disabled controllers.
        static readonly List<PlyukhGait> Visible = new();
        PlyukhGait _focus;
        Animator _rig;
        PlyukhAppearance _body;
        SkinnedMeshRenderer _skin;
        Transform _spine, _chest, _shoulders, _neck, _head;
        Transform _leftArm, _rightArm, _leftForearm, _rightForearm;
        int _right, _left, _up, _down, _blink;
        int _frame = -1;
        float _step, _sway, _twist, _dip, _neckDip, _neckRoll, _idle;
        Vector2 _eyes, _look;
        bool _moving;
        float _stopTime, _nose, _sink, _brakeNod, _pivot;

        void Awake()
        {
            _rig = GetComponent<Animator>();
            _body = GetComponent<PlyukhAppearance>();
            _skin = _body.Skin;
            _spine = _rig.GetBoneTransform(HumanBodyBones.Spine);
            _chest = _rig.GetBoneTransform(HumanBodyBones.Chest);
            _shoulders = _rig.GetBoneTransform(HumanBodyBones.UpperChest);
            _neck = _rig.GetBoneTransform(HumanBodyBones.Neck);
            _head = _rig.GetBoneTransform(HumanBodyBones.Head);
            _leftArm = _rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _rightArm = _rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _leftForearm = _rig.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _rightForearm = _rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
            BindSkin();
        }

        internal void BindSkin()
        {
            if (!_skin) return;
            ClearStop();
            Mesh mesh = _skin.sharedMesh;
            _right = mesh.GetBlendShapeIndex("LookRight");
            _left = mesh.GetBlendShapeIndex("LookLeft");
            _up = mesh.GetBlendShapeIndex("LookUp");
            _down = mesh.GetBlendShapeIndex("LookDown");
            _blink = mesh.GetBlendShapeIndex("Blink");
            idle.Bind(_skin);
        }

        void OnEnable()
        {
            Visible.Add(this);
            _body.GrowthStarted += mutation.Begin;
        }

        void OnDisable()
        {
            _hatching = false;
            _bow = _nestTarget = 0f;
            Visible.Remove(this);
            _body.GrowthStarted -= mutation.Begin;
            ClearPose();
        }

        internal void ClearPose()
        {
            mutation.Cancel();
            if (_frame < 0)
                return;
            _frame = -1;
            _step = _sway = _twist = _dip = _neckDip = _neckRoll = _idle = 0f;
            ClearStop();
            _eyes = _look = Vector2.zero;
            _focus = null;
            idle.Clear();
            SetEyes();
        }

        // Sample both feet before the IK solver moves them. The long step compresses
        // the hips, then the pelvis rides over the loaded leg as the feet pass.
        internal void PrepareStep(float support, float swing, float stride, float turn, float edge, bool holding,
            float rest, float freedom, Transform thrown, in BrakingStep brake)
        {
            _frame = Time.frameCount;
            _brakeNod = brake.Nod;
            _pivot = brake.Twist;
            float speed = _rig.GetFloat("Speed");
            float rush = Mathf.InverseLerp(2f, 6f, speed);
            _step = stride * Mathf.Lerp(1f, 0.38f, rush);
            float unladen = holding ? 0f : _step;
            _sway = support * unladen;
            _twist = swing * unladen * spineTwist;
            _dip = swing * swing * unladen;
            float follow = 1f - Mathf.Exp(-13f * Time.deltaTime);
            _neckDip = Mathf.Lerp(_neckDip, _dip, follow);
            _neckRoll = Mathf.Lerp(_neckRoll, _sway, follow);
            _idle = speed < 0.2f && rest > 0f ? _idle + Time.deltaTime : 0f;
            Vector2 goal = Attention(turn, edge, holding, thrown, out var partner, out var target);
            float effort = _rig.GetFloat(PlayerAnimation.ExertionHash);
            Vector3 offset = mutation.Prepare(_body, holding ? 0f : freedom, support, swing, stride, effort, ref goal);
            offset += HatchPose(holding || thrown ? 0f : freedom, speed, ref goal);
            offset += idle.Prepare(_idle > 0f ? rest : 0f, effort,
                partner != null && partner != _focus, target, _body.Gills, Mathf.Max(mutation.Flare, _openGills));
            _focus = partner;
            StopPose(speed, holding || thrown || edge > .1f, rest);
            offset.y -= _sink;
            _rig.bodyPosition += transform.TransformVector(offset + new Vector3(
                hipSway * _sway, -compression * _dip, 0f));
            // Eyes acquire a target first. The neck eases in and takes over the turn.
            _eyes = Vector2.Lerp(_eyes, goal, 1f - Mathf.Exp(-34f * Time.deltaTime));
            _look = Vector2.Lerp(_look, goal, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        // Sweep out only the airborne foot. The original ankle path determines
        // when the toes lift and when the contact should be handed back to IK.
        internal void PoseFoot(AvatarIKGoal foot, ref Vector3 position, ref Quaternion rotation)
        {
            if (_frame != Time.frameCount)
                return;
            if (idle.RockFoot(foot, _rig.humanScale * transform.localScale.y, mutation.CheckHeel, ref position, ref rotation))
                return;
            if (_step <= 0f)
                return;
            float height = transform.InverseTransformPoint(position).y / _rig.humanScale;
            float lift = Mathf.SmoothStep(0f, _step, (height - 0.12f) / 0.115f);
            if (lift <= 0f)
                return;
            float side = foot == AvatarIKGoal.LeftFoot ? -1f : 1f;
            position += transform.TransformVector(new Vector3(side * (stepWidth + mutation.Width),
                0.56f * stepWidth + mutation.Lift, 0f) * lift);
            rotation = Quaternion.AngleAxis(side * 13f * lift, transform.up) * rotation;
        }

        void ClearStop()
        {
            _moving = false;
            _stopTime = float.NegativeInfinity;
            _nose = _sink = 0f;
        }

        void StopPose(float speed, bool occupied, float rest)
        {
            var form = _body.Form;
            if (occupied || !form || (form.stopSink == 0f && form.stopReach == 0f))
            {
                ClearStop();
                return;
            }

            // Require a stride before another stop. Direction changes and stick noise should not retrigger it.
            if (speed > 1.4f) _moving = true;
            if (_moving && speed < .35f)
            {
                _moving = false;
                _stopTime = Time.time;
            }
            float t = Mathf.Clamp01((Time.time - _stopTime) / .42f);
            float settle = 16f * t * t * (1f - t) * (1f - t) * rest;
            _nose = form.stopReach * settle;
            _sink = form.stopSink * settle;
        }

        Vector2 Attention(float turn, float edge, bool holding, Transform thrown, out PlyukhGait partner, out Vector3 target)
        {
            partner = null;
            target = Vector3.zero;
            if (edge > 0.12f)
                return new Vector2(0f, 17f * edge);
            if (thrown)
            {
                Vector3 toProp = transform.InverseTransformDirection(thrown.position - _head.position);
                if (toProp.z > .15f)
                {
                    float yaw = Mathf.Atan2(toProp.x, toProp.z) * Mathf.Rad2Deg;
                    float pitch = Mathf.Atan2(-toProp.y, toProp.z) * Mathf.Rad2Deg;
                    return new Vector2(Mathf.Clamp(yaw, -32f, 32f), Mathf.Clamp(pitch, -14f, 18f));
                }
            }
            if (holding)
                return new Vector2(0f, 5f);
            if (_idle < 0.2f)
                return new Vector2(Mathf.Clamp(turn * 0.043f, -23f, 23f), 0f);

            float nearest = attentionRange;
            foreach (var other in Visible)
            {
                if (other == this || other.gameObject.scene != gameObject.scene)
                    continue;
                Vector3 toHead = transform.InverseTransformDirection(other._head.position - _head.position);
                float distance = toHead.magnitude;
                // Keep watching the same creature when two faces cross at similar distances.
                float score = other == _focus ? distance - 0.4f : distance;
                if (distance > attentionRange || score >= nearest || toHead.z < 0.35f * distance)
                    continue;
                if (Physics.Linecast(_head.position, other._head.position, out var hit,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    !hit.transform.IsChildOf(other.transform.root))
                    continue;
                nearest = score;
                partner = other;
                target = toHead;
            }
            if (target.z > 0f)
            {
                float yaw = Mathf.Atan2(target.x, target.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Asin(target.normalized.y) * Mathf.Rad2Deg;
                return new Vector2(Mathf.Clamp(yaw, -38f, 38f), Mathf.Clamp(pitch, -15f, 15f));
            }

            // Brief side glances between longer pauses, staggered across the party.
            float t = Mathf.Repeat(_idle + Mathf.Repeat(GetInstanceID() * 0.01f, 1.1f), 6.7f);
            if (t > 1.3f && t < 2.15f)
                return new Vector2(18f, 3f);
            if (t > 4.9f && t < 5.5f)
                return new Vector2(-14f, -4f);
            return Vector2.zero;
        }

        // Run once on the current animated pose, before the free limbs simulate.
        internal void FinishPose()
        {
            if (_frame != Time.frameCount)
            {
                ClearPose();
                return;
            }
            Quaternion headPose = _head.rotation;
            float fold = idle.Fold + 95f * _sink;
            _neck.position += transform.forward * (_nose * transform.lossyScale.y);
            Rotate(_spine, 5f * _dip - 5f * idle.Retreat + 0.45f * fold, -0.5f * _twist, 7f * _sway + 4f * idle.Lean);
            Rotate(_chest, -3f * _dip - 3.5f * idle.Breath + 0.35f * fold, 0.9f * _twist + 12f * _pivot, -4f * _sway - 2f * idle.Lean);
            Rotate(_shoulders, 3f * _dip + 2f * idle.Breath + 0.2f * fold, 0.6f * _twist, -8f * _sway - 6f * idle.Lean);
            Rotate(_spine, mutation.Pitch * 0.56f, mutation.Twist * 0.56f, mutation.Roll);
            Rotate(_chest, mutation.Pitch * 0.44f, mutation.Twist * 0.44f, -0.5f * mutation.Roll);
            Rotate(_leftArm, -mutation.Reach - mutation.Swing, 0f, -mutation.Spread);
            Rotate(_rightArm, -mutation.Reach + mutation.Swing, 0f, mutation.Spread);
            Rotate(_leftForearm, -mutation.Elbow, 0f, 0f);
            Rotate(_rightForearm, -mutation.Elbow, 0f, 0f);
            if (fold > 0f)
            {
                // Let the arms hang beneath the shoulders as the back rounds.
                Rotate(_leftArm, -fold, 0f, 0f);
                Rotate(_rightArm, -fold, 0f, 0f);
            }
            Rotate(_neck, headNod * _neckDip + 6f * _brakeNod, _look.x * 0.4f, 4f * _neckRoll);

            // Stabilize the muzzle against the shoulder twist and let it dip late.
            _head.rotation = headPose;
            float lift = 2f * idle.Breath + 6f * idle.Alert - idle.HeadDrop;
            Rotate(_head, _look.y + headNod * (1.6f * _neckDip - 0.6f * _dip) - lift + mutation.Head + 9f * _brakeNod,
                _look.x * 0.8f + 0.16f * _twist + 0.6f * mutation.Twist,
                4.5f * _neckRoll + 3f * idle.Lean - 10f * idle.Tilt + mutation.Roll);
            FinishHatch();
            SetEyes();
        }

        void Rotate(Transform bone, float pitch, float yaw, float roll)
        {
            if (pitch == 0f && yaw == 0f && roll == 0f)
                return;
            Quaternion delta = Quaternion.Euler(pitch, yaw, roll);
            bone.rotation = transform.rotation * delta * Quaternion.Inverse(transform.rotation) * bone.rotation;
        }

        void SetEyes()
        {
            if (_skin == null || _right < 0 || _left < 0 || _up < 0 || _down < 0)
                return;
            Vector2 offset = _eyes - 0.8f * _look;
            // Blink compresses the pupils as well as the lids.
            float open = _blink < 0 ? 100f : 100f - _skin.GetBlendShapeWeight(_blink);
            float x = Mathf.Clamp(offset.x / 13f, -1f, 1f) * open;
            float y = Mathf.Clamp(offset.y / 8f, -1f, 1f) * open;
            _skin.SetBlendShapeWeight(_right, Mathf.Max(0f, x));
            _skin.SetBlendShapeWeight(_left, Mathf.Max(0f, -x));
            _skin.SetBlendShapeWeight(_down, Mathf.Max(0f, y));
            _skin.SetBlendShapeWeight(_up, Mathf.Max(0f, -y));
        }
    }
}
