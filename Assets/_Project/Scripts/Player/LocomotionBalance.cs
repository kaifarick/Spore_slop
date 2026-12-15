using UnityEngine;

namespace SporeSlop.Player
{
    /// <summary>Visual weight transfer on the shared humanoid rig, including network replicas.</summary>
    [RequireComponent(typeof(Animator))]
    [DisallowMultipleComponent]
    public sealed class LocomotionBalance : MonoBehaviour
    {
        [SerializeField, Range(0f, 20f)] float turnLean = 9f;
        [SerializeField, Range(0f, 15f)] float accelerationLean = 6f;
        [SerializeField, Range(0f, 0.25f)] float landingDepth = 0.105f;
        [SerializeField, Min(0.05f)] float landingDuration = 0.26f;
        [SerializeField, Range(0f, 30f)] float recoilAngle = 19f;
        [SerializeField, Range(0f, 1f)] float armBalance = 0.85f;
        [SerializeField, Range(0f, 0.22f)] float recoveryStepHeight = 0.16f;
        [SerializeField, Range(0f, 0.25f)] float recoveryDepth = 0.17f;
        [SerializeField, Range(0f, 25f)] float slopeLean = 13f;
        [SerializeField, Range(0f, 30f)] float edgeLean = 18f;
        [SerializeField, Range(0f, 1f)] float inertiaWeight = 0.9f;

        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Grounded = Animator.StringToHash("IsGrounded");
        static readonly int GettingUp = Animator.StringToHash("IsGettingUp");
        static readonly int Holding = Animator.StringToHash("IsHolding");

        Animator _animator;
        PlayerMovement _movement;
        LedgePose _ledgePose;
        PlayerRagdoll _ragdoll;
        PartialRagdoll _inertia;
        int _poseFrame = -1;
        float _inertiaDrive;
        bool _freeLegs;
        float _speed;
        float _yaw;
        float _airTime;
        float _impact;
        float _landingTime;
        Vector2 _lean;
        Vector2 _leanVelocity;
        ImpactKind _kind;
        Vector3 _push;
        float _strength;
        float _hitTime;
        Vector3 _downhill;
        Vector3 _edge;
        float _edgeTime;
        float _height, _fallSpeed, _headYaw;
        float _breathOffset;

        void Awake()
        {
            _animator = GetComponent<Animator>();
            _movement = GetComponentInParent<PlayerMovement>();
            _ragdoll = GetComponentInParent<PlayerRagdoll>();
            if (_animator.isHuman)
                _inertia = new PartialRagdoll(_animator);
            _breathOffset = Mathf.Repeat(transform.position.x + transform.position.z, 6.28f);
            var rescue = GetComponentInParent<LedgeRescue>();
            if (rescue != null)
                _ledgePose = new LedgePose(_animator, rescue);
        }

        void OnEnable()
        {
            _headYaw = _yaw = transform.eulerAngles.y;
            _height = transform.position.y;
            if (_movement != null)
                _movement.Impact += ReactToImpact;
        }

        void OnDisable()
        {
            if (_movement != null)
                _movement.Impact -= ReactToImpact;
            ResetPose();
        }

        void ResetPose()
        {
            _ledgePose?.Reset();
            _poseFrame = -1;
            _inertia?.Reset();
            _fallSpeed = 0f;
            _headYaw = _yaw;
            _airTime = _impact = _strength = 0f;
            _lean = _leanVelocity = Vector2.zero;
            ClearFooting();
        }

        public void ReactToImpact(ImpactKind kind, Vector3 direction, float strength)
        {
            if (!isActiveAndEnabled || !_animator.enabled)
                return;
            _kind = kind;
            _push = kind == ImpactKind.Wall ? Vector3.back : transform.InverseTransformDirection(direction);
            _strength = strength;
            _hitTime = Time.time;
        }

        // Read a fresh post-IK skeleton only. Never feed last frame's rotations back
        // through a culled animator or compete with the full physics/get-up handoff.
        void LateUpdate()
        {
            if (_inertia == null)
                return;
            if (_poseFrame != Time.frameCount || !_animator.isActiveAndEnabled || inertiaWeight <= 0f ||
                (_ragdoll != null && (_ragdoll.IsRagdolled || _ragdoll.IsGettingUp)))
            {
                _inertia.Reset();
                return;
            }
            _inertia.Simulate(transform.position, _inertiaDrive, _freeLegs, inertiaWeight, Time.deltaTime);
        }

        void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || !_animator.isHuman || Time.deltaTime <= 0f)
                return;

            float speed = _animator.GetFloat(Speed);
            float yaw = transform.eulerAngles.y;
            float turnRate = Mathf.DeltaAngle(_yaw, yaw) / Time.deltaTime;
            float acceleration = (speed - _speed) / Time.deltaTime;
            float vertical = (transform.position.y - _height) / Time.deltaTime;
            _height = transform.position.y;
            _yaw = yaw;
            _speed = speed;

            if (_animator.GetBool(GettingUp))
            {
                ResetPose();
                return;
            }

            bool holding = _animator.GetBool(Holding);
            bool grounded = _animator.GetBool(Grounded);
            _poseFrame = holding ? -1 : Time.frameCount;
            _freeLegs = !grounded;
            if (_ledgePose != null && _ledgePose.Apply(grounded, holding))
            {
                _freeLegs &= !_ledgePose.GuidingFeet;
                if (!_ledgePose.Releasing)
                    _poseFrame = -1;
                _inertiaDrive = 1f;
                _headYaw = yaw;
                _strength = _impact = 0f;
                _lean = _leanVelocity = Vector2.zero;
                ClearFooting();
                _airTime = _ledgePose.Releasing && !grounded ? _airTime + Time.deltaTime : 0f;
                _fallSpeed = _ledgePose.Releasing ? Mathf.Max(_fallSpeed, -vertical) : 0f;
                return;
            }
            float scale = holding ? 0.4f : 1f;
            float pitch = accelerationLean * Mathf.Clamp(acceleration / 18f, -1f, 1f);
            float roll = -turnLean * Mathf.Clamp(turnRate / 280f, -1f, 1f) * Mathf.Clamp01(speed / 4f);
            SpringLean(new Vector2(grounded ? pitch : 0f, roll));
            // Let the shoulders turn first. The neck catches up without rotating the capsule.
            _headYaw = Mathf.LerpAngle(_headYaw, yaw, 1f - Mathf.Exp(-11f * Time.deltaTime));
            float lag = Mathf.Clamp(Mathf.DeltaAngle(yaw, _headYaw), -36f, 36f);
            float attention = Mathf.Clamp01(Mathf.Abs(lag) / 18f);
            if (attention > 0.01f)
            {
                Vector3 look = Quaternion.AngleAxis(lag, Vector3.up) * transform.forward;
                _animator.SetLookAtWeight(attention * 0.8f, 0f, 0.9f, 0f, 0.5f);
                _animator.SetLookAtPosition(_animator.bodyPosition + Vector3.up * 0.65f + look * 3f);
            }

            float elapsed = Time.time - _hitTime;
            float recoil = _strength * (Pulse(elapsed / 0.32f) - 0.38f * Pulse((elapsed - 0.25f) / 0.28f));
            float flail = _strength * Pulse(elapsed / 0.55f);
            float turn = Mathf.Clamp01(Mathf.Abs(turnRate) / 300f) * Mathf.Clamp01(speed / 4f);
            float brake = Mathf.Clamp01(Mathf.Abs(acceleration) / 24f);
            _inertiaDrive = Mathf.Max(0.7f * flail, 0.23f * Mathf.Max(turn, brake));
            bool shield = _kind == ImpactKind.Prop && flail > 0f;
            // Stumble sideways even on a head-on bump, then overcorrect on the way back.
            float wobble = _kind == ImpactKind.Player ? 13f * flail * Mathf.Sin(elapsed * 17f) : 0f;
            float hitPitch = _lean.x + recoilAngle * recoil * _push.z;
            float hitRoll = _lean.y - recoilAngle * recoil * _push.x + wobble;
            if (!grounded)
            {
                ClearFooting();
                // A jump or ledge departure ends the footwork, including on replicas.
                if (_kind == ImpactKind.Stumble)
                {
                    _strength = flail = 0f;
                    hitPitch = _lean.x;
                    hitRoll = _lean.y;
                }
                _airTime += Time.deltaTime;
                _fallSpeed = Mathf.Max(_fallSpeed, -vertical);
                _inertiaDrive = Mathf.Max(_inertiaDrive, Mathf.InverseLerp(1.5f, 6f, _fallSpeed));
                float drop = Mathf.SmoothStep(0f, 1f, _fallSpeed / 6f);
                float tuck = StepArc(_airTime / 0.46f) * (1f - drop);
                float spreadAir = Mathf.SmoothStep(0f, 0.65f, _airTime / 0.45f);
                // Unfold the legs as the trajectory turns downward, before the landing blend.
                ExtendFoot(AvatarIKGoal.LeftFoot, drop);
                ExtendFoot(AvatarIKGoal.RightFoot, drop);
                if (!holding)
                    BalanceArms(spreadAir + flail, shield ? flail : 0f, 0.46f * tuck - 0.23f * drop);
                Tilt((hitPitch + 9f * tuck - 8f * drop) * scale, (hitRoll - 6f * tuck) * scale);
                return;
            }

            if (_airTime > 0f)
            {
                _impact = Mathf.Max(Mathf.InverseLerp(0.12f, 0.65f, _airTime), Mathf.InverseLerp(2f, 8f, _fallSpeed));
                _airTime = _landingTime = _fallSpeed = 0f;
            }

            // Compress, spring up, then settle with one softer knee bend.
            _landingTime += Time.deltaTime;
            float phase = _landingTime / landingDuration;
            float bend = _impact * (Pulse(phase) + 0.21f * Pulse(phase - 0.85f));
            if (shield)
                bend += _strength * (Pulse(elapsed / 0.27f) + 0.45f * Pulse((elapsed - 0.25f) / 0.3f));
            float spread = _impact * Mathf.Clamp01(1f - phase / 1.45f) * 0.65f + flail;
            float follow = _impact * (Pulse((phase - 0.1f) / 0.95f) - 0.42f * Pulse((phase - 0.72f) / 0.85f));
            UpdateFooting();
            if (_kind == ImpactKind.Stumble && _strength > 0f && elapsed < 0.84f)
            {
                RecoverBalance(elapsed, speed, holding, hitPitch, hitRoll, flail);
                return;
            }
            float slope = Mathf.Clamp01(_downhill.magnitude * 2f);
            float edge = _edge.magnitude;
            float rest = 1f - Mathf.Clamp01(speed / 0.8f + slope + edge + bend + flail);
            float breath = (Time.time * 2.45f) + _breathOffset;
            if (holding)
                rest = 0f;
            if (rest <= 0f && bend <= 0f && spread <= 0f && _lean.sqrMagnitude < 0.001f && slope + edge < 0.001f)
                return;

            // Tip over the lip, rock back onto the heels, then keep reaching for balance.
            float reach = Pulse(_edgeTime / 0.36f);
            float pull = Pulse((_edgeTime - 0.24f) / 0.42f);
            float rock = reach - 0.75f * pull - 0.22f + 0.11f * Mathf.Sin(_edgeTime * 7f);
            float pace = Mathf.Clamp01(speed / 5f);
            Vector3 localSlope = transform.InverseTransformDirection(_downhill.normalized);
            Vector3 localEdge = transform.InverseTransformDirection(_edge);
            float grade = slope * (0.45f + 0.55f * pace);
            Vector3 tilt = localEdge * (edgeLean * rock) - localSlope * (slopeLean * grade);
            float sway = edge * (reach - pull + 0.22f * Mathf.Sin(_edgeTime * 9f))
                       + grade * pace * 0.3f * Mathf.Sin(Time.time * 10f);
            float brace = Mathf.Max(edge * (0.77f + 0.23f * reach), grade * 0.85f);
            if (!holding)
                BalanceArms(Mathf.Max(brace, spread + Mathf.Abs(_lean.y) * 0.04f),
                    shield ? flail : 0f, shield ? 0f : sway);
            AnchorFoot(AvatarIKGoal.LeftFoot);
            AnchorFoot(AvatarIKGoal.RightFoot);
            float crouch = edge * (0.045f + 0.08f * pull) + 0.08f * slope
                + rest * (0.006f + 0.006f * Mathf.Cos(breath));
            _animator.bodyPosition -= Vector3.up * (((bend + 0.65f * flail) * landingDepth + crouch) * scale);
            _animator.bodyPosition -= _edge * ((0.055f + 0.05f * pull) * scale);
            _animator.bodyPosition += transform.right * (scale * (-0.004f * _lean.y + rest * 0.018f * Mathf.Sin(breath * 0.5f)));
            _animator.bodyPosition -= transform.forward * (0.055f * bend * scale);
            Tilt((hitPitch + 7f * bend + 8f * follow + tilt.z + rest * Mathf.Sin(breath)) * scale,
                (hitRoll - tilt.x + 3f * follow) * scale);
        }

        internal static Vector3 LandingFoot(Animator rig, AvatarIKGoal foot)
        {
            // The humanoid origin is at the soles, one metre below the capsule centre.
            Vector3 offset = foot == AvatarIKGoal.LeftFoot
                ? new Vector3(-0.16f, 0.1f, 0.18f) : new Vector3(0.16f, 0.1f, -0.1f);
            return rig.transform.position + rig.transform.rotation * offset * rig.humanScale;
        }

        void ExtendFoot(AvatarIKGoal foot, float drop)
        {
            if (drop <= 0f)
                return;
            _animator.SetIKPositionWeight(foot, 0.85f * drop);
            _animator.SetIKPosition(foot, LandingFoot(_animator, foot));
        }

        void ClearFooting()
        {
            _downhill = _edge = Vector3.zero;
            _edgeTime = 0f;
        }

        void UpdateFooting()
        {
            if (_movement == null)
                return;
            _movement.ReadFooting(out Vector3 normal, out Vector3 edge);
            Vector3 gradient = Vector3.ProjectOnPlane(normal, Vector3.up) / Mathf.Max(normal.y, 0.1f);
            float blend = 1f - Mathf.Exp(-15f * Time.deltaTime);
            _downhill = Vector3.Lerp(_downhill, gradient, blend);
            if (edge != Vector3.zero && _edge.sqrMagnitude < 0.01f)
                _edgeTime = 0f;
            _edge = Vector3.Lerp(_edge, edge, blend);
            _edgeTime += Time.deltaTime;
        }

        void RecoverBalance(float time, float speed, bool holding, float pitch, float roll, float flail)
        {
            // Catch the fall on the outside foot, tip past centre, then plant the other foot.
            float side = _push.x > 0.15f ? 1f : -1f;
            float first = StepArc((time - 0.04f) / 0.26f);
            float second = StepArc((time - 0.30f) / 0.24f);
            float plant = Pulse((time - 0.19f) / 0.36f);
            float settle = Pulse((time - 0.46f) / 0.38f);
            float weight = _strength * (holding ? 0.65f : 1f);
            float sway = side * (0.85f * first + 0.55f * plant - second - 0.3f * settle);
            float crouch = 0.3f * flail + weight * (0.85f * plant + 0.55f * settle);

            // Let the running clip take over the feet if the player steers out early.
            float steps = weight * (1f - Mathf.InverseLerp(1.5f, 4f, speed));
            RecoveryFoot(AvatarIKGoal.LeftFoot, -1f, steps * (side < 0f ? first : 0.8f * second));
            RecoveryFoot(AvatarIKGoal.RightFoot, 1f, steps * (side > 0f ? first : 0.8f * second));
            _animator.bodyPosition += _animator.humanScale * (
                transform.right * (0.09f * sway * weight) - Vector3.up * (recoveryDepth * crouch));
            Tilt(pitch * (holding ? 0.4f : 1f) + weight * (23f * plant - 8f * settle),
                roll * (holding ? 0.4f : 1f) - 18f * sway * weight);
            if (holding)
                return;

            // One hand sweeps high while the other reaches out to counter the roll.
            float reach = Mathf.Max(flail, _strength * (0.9f * plant + 0.85f * second + 0.65f * settle));
            BalanceArms(reach + Mathf.Abs(_lean.y) * 0.04f, 0f, sway);
        }

        static float StepArc(float phase)
        {
            float t = Mathf.Clamp01(phase);
            return 16f * t * t * (1f - t) * (1f - t);
        }

        void RecoveryFoot(AvatarIKGoal foot, float side, float lift)
        {
            Vector3 offset = Vector3.up * recoveryStepHeight + transform.right * (side * 0.13f)
                           + transform.forward * (_push.z * 0.14f);
            AnchorFoot(foot, offset * (lift * _animator.humanScale));
        }

        // Closed-form damped spring keeps the same overshoot across frame rates.
        void SpringLean(Vector2 target)
        {
            const float damping = 12f;
            const float frequency = 19f;
            float dt = Time.deltaTime;
            float decay = Mathf.Exp(-damping * dt);
            float cosine = Mathf.Cos(frequency * dt);
            float sine = Mathf.Sin(frequency * dt) / frequency;
            Vector2 offset = _lean - target;
            Vector2 rate = _leanVelocity + damping * offset;
            _lean = target + decay * (offset * cosine + rate * sine);
            _leanVelocity = decay * (_leanVelocity * cosine - (frequency * frequency * offset + damping * rate) * sine);
        }

        static float Pulse(float phase)
        {
            float t = Mathf.Clamp01(phase);
            return 6.75f * t * (1f - t) * (1f - t);
        }

        void Tilt(float pitch, float roll)
        {
            Quaternion tilt = Quaternion.AngleAxis(pitch, transform.right)
                            * Quaternion.AngleAxis(roll, transform.forward);
            _animator.bodyRotation = tilt * _animator.bodyRotation;
        }

        void BalanceArms(float spread, float shield, float sway = 0f)
        {
            float weight = Mathf.Clamp01(spread) * armBalance;
            Vector3 center = _animator.bodyPosition + transform.up * (0.4f + 0.24f * shield)
                            + transform.forward * (0.15f + 0.14f * shield);
            Vector3 reach = (transform.right * Mathf.Lerp(0.78f, 0.14f, shield)
                           - transform.up * (0.48f * sway) + transform.forward * (0.22f * sway)) * _animator.humanScale;
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, weight);
            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
            _animator.SetIKPosition(AvatarIKGoal.LeftHand, center - reach);
            _animator.SetIKPosition(AvatarIKGoal.RightHand, center + reach);
        }

        void AnchorFoot(AvatarIKGoal foot, Vector3 offset = default)
        {
            Vector3 position = _animator.GetIKPosition(foot);
            if (_downhill.sqrMagnitude > 0.0001f)
            {
                float drop = Vector3.Dot(_downhill, position - transform.position);
                position.y -= Mathf.Clamp(drop, -0.18f, 0.18f);
                Quaternion rotation = Quaternion.FromToRotation(Vector3.up, Vector3.up + _downhill);
                _animator.SetIKRotationWeight(foot, 1f);
                _animator.SetIKRotation(foot, rotation * _animator.GetIKRotation(foot));
            }
            _animator.SetIKPositionWeight(foot, 1f);
            _animator.SetIKPosition(foot, position + offset);
        }
    }
}
