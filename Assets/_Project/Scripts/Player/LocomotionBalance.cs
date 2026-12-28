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
        [SerializeField, Range(0f, 1f)] float inertiaWeight = 0.9f;
        [SerializeField, Range(0f, 0.08f)] float weightShift = 0.033f;
        [SerializeField, Range(0f, 0.15f)] float brakingDepth = 0.075f;

        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Grounded = Animator.StringToHash("IsGrounded");
        static readonly int GettingUp = Animator.StringToHash("IsGettingUp");
        static readonly int Holding = Animator.StringToHash("IsHolding");

        Animator _animator;
        PlayerMovement _movement;
        Transform _leftHand, _rightHand;
        PlayerGrab _grab;
        int _upperBody;
        LedgePose _ledgePose;
        PlayerRagdoll _ragdoll;
        PartialRagdoll _inertia;
        PlyukhGait _gait;
        PlyukhSound _sound;
        internal event System.Action<Vector3, Vector3, int> Stepped;
        internal event System.Action<LocomotionBalance, float> Landed;
        int _loadedFoot;
        float _nextStep, _apex;
        int _poseFrame = -1;
        float _inertiaDrive;
        bool _freeLegs;
        float _speed, _skid;
        float _yaw;
        float _airTime;
        float _impact, _fallBrace;
        float _landingTime, _runIn, _handSupport;
        Vector3? _palm;
        BrakingStep _step;
        PushPose _press;
        LogCarryPose _haul;
        Vector3 _branch;
        float _shakeUntil;
        Vector2 _lean;
        Vector2 _leanVelocity;
        ImpactKind _kind;
        Vector3 _push;
        float _strength;
        float _hitTime;
        Vector3 _downhill;
        float _edge;
        Vector3 _rim;
        Vector3 _leftInset, _rightInset;
        float _height, _takeoffHeight, _fallSpeed, _headYaw;
        float _breathOffset;
        float _support, _bracing;
        Vector3 _touchdown;

        void Awake()
        {
            _animator = GetComponent<Animator>();
            _gait = GetComponent<PlyukhGait>();
            _sound = GetComponent<PlyukhSound>();
            _movement = GetComponentInParent<PlayerMovement>();
            _grab = GetComponentInParent<PlayerGrab>();
            _upperBody = _animator.GetLayerIndex("UpperBody");
            _ragdoll = GetComponentInParent<PlayerRagdoll>();
            if (_animator.isHuman)
            {
                _leftHand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
                _rightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
                _inertia = new PartialRagdoll(_animator);
            }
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
            _sound?.Silence();
            _skid = 0f;
            _loadedFoot = 0;
            _nextStep = 0f;
            _shakeUntil = 0f;
            _ledgePose?.Reset();
            _press = default;
            _haul = default;
            _poseFrame = -1;
            _inertia?.Reset();
            _gait?.ClearPose();
            _fallSpeed = 0f;
            _headYaw = _yaw;
            _airTime = _impact = _strength = _fallBrace = _handSupport = 0f;
            _step = default;
            _support = _bracing = 0f;
            _lean = _leanVelocity = Vector2.zero;
            ClearFooting();
        }

        public void ReactToImpact(ImpactKind kind, Vector3 direction, float strength)
        {
            if (!isActiveAndEnabled || !_animator.enabled)
                return;
            _kind = kind;
            _sound?.Impact(kind, strength);
            _push = kind == ImpactKind.Wall ? Vector3.back : transform.InverseTransformDirection(direction);
            _strength = strength;
            if (kind == ImpactKind.Brace) _press.Catch(strength);
            _hitTime = Time.time;
        }

        // Read a fresh post-IK skeleton only. Never feed last frame's rotations back
        // through a culled animator or compete with the full physics/get-up handoff.
        void LateUpdate()
        {
            if (_inertia == null)
                return;
            if (!_animator.isActiveAndEnabled ||
                (_ragdoll != null && (_ragdoll.IsRagdolled || _ragdoll.IsGettingUp)))
            {
                _inertia.Reset();
                _loadedFoot = 0;
                _sound?.Silence();
                _gait?.ClearPose();
                return;
            }
            _gait?.FinishPose();
            _ledgePose?.FinishPose();
            if (_grab && _leftHand && _rightHand) _grab.Pose.FollowPalms(_leftHand, _rightHand);
            if (_poseFrame != Time.frameCount || inertiaWeight <= 0f)
            {
                _inertia.Reset();
                return;
            }
            _inertia.Simulate(transform.position, _inertiaDrive, _freeLegs, inertiaWeight, Time.deltaTime, _handSupport);
        }

        void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || !_animator.isHuman || Time.deltaTime <= 0f)
                return;

            float speed = _animator.GetFloat(Speed) * transform.localScale.y;
            float yaw = transform.eulerAngles.y;
            float turnRate = Mathf.DeltaAngle(_yaw, yaw) / Time.deltaTime;
            float acceleration = (speed - _speed) / Time.deltaTime;
            float vertical = (transform.position.y - _height) / Time.deltaTime;
            // Measure actual height lost since departure. A high jump can descend
            // just as fast as a fall while still returning to the takeoff surface.
            if (_airTime <= 0f)
                _takeoffHeight = _height;
            _height = transform.position.y;
            _yaw = yaw;
            _speed = speed;

            if (_animator.GetBool(GettingUp))
            {
                ResetPose();
                return;
            }

            bool grounded = _animator.GetBool(Grounded);
            // Read the replicated gait on guests too. Lean away from the slide
            // and windmill only free arms, without taking over grip or shove IK.
            float slip = grounded && _movement ? _movement.FootSlip : 0f;
            float drift = Mathf.Clamp01(.46f + Mathf.Abs(turnRate) / 380f - acceleration / 14f);
            float skate = slip * Mathf.InverseLerp(.4f, 2.7f, speed) * drift;
            _skid = Mathf.MoveTowards(_skid, skate, Time.deltaTime * 5f);
            if (!grounded)
            {
                _loadedFoot = 0;
                _apex = _airTime <= 0f ? _height : Mathf.Max(_apex, _height);
            }
            CarryPose prop = _grab != null ? _grab.Pose : null;
            // A replica can rise before its animator receives the takeoff.
            // Anticipate the grip without firing early landing events.
            bool gripGrounded = grounded;
            if (grounded && prop != null && prop.Carrying && _movement && !_movement.isActiveAndEnabled)
                gripGrounded = _movement.HasGripSupport(anticipateRecoil: true);
            prop?.Sample(_animator, turnRate, acceleration, gripGrounded);
            _haul.Sample(_grab, speed, _animator, grounded);
            bool holding = _haul.Weight > 0f || _animator.GetBool(Holding) || (prop != null && prop.Active);
            if (!grounded || holding)
                _press = default;
            _poseFrame = holding ? -1 : Time.frameCount;
            _freeLegs = !grounded;
            _handSupport = 0f;
            if (_ledgePose != null && _ledgePose.Apply(grounded, holding))
            {
                _loadedFoot = 0;
                _press = default;
                _freeLegs &= !_ledgePose.GuidingFeet;
                if (!_ledgePose.Releasing)
                    _poseFrame = -1;
                _inertiaDrive = 1f;
                _headYaw = yaw;
                _strength = _impact = 0f;
                _step = default;
                _support = _bracing = 0f;
                _lean = _leanVelocity = Vector2.zero;
                ClearFooting();
                _airTime = _ledgePose.Releasing && !grounded ? _airTime + Time.deltaTime : 0f;
                _fallSpeed = _ledgePose.Releasing ? Mathf.Max(_fallSpeed, -vertical) : 0f;
                return;
            }
            float scale = holding ? 0.4f : 1f;
            // Keep the hold point within reach as the run leans into the stride.
            float carrying = _upperBody < 0 || (_grab != null && _grab.Held != null && _grab.Held.WaistCarry != null)
                ? 0f : _animator.GetLayerWeight(_upperBody);
            float running = Mathf.InverseLerp(PlayerAnimation.WalkThreshold, PlayerAnimation.RunThreshold,
                _animator.GetFloat(Speed));
            float pitch = accelerationLean * Mathf.Clamp(acceleration / 18f, -1f, 1f);
            float roll = -turnLean * Mathf.Clamp(turnRate / 280f, -1f, 1f) * Mathf.Clamp01(speed / 4f);
            SpringLean(new Vector2(grounded ? pitch : 0f, roll));
            // Let the shoulders turn first. The neck catches up without rotating the capsule.
            _headYaw = Mathf.LerpAngle(_headYaw, yaw, 1f - Mathf.Exp(-11f * Time.deltaTime));
            float lag = Mathf.Clamp(Mathf.DeltaAngle(yaw, _headYaw), -36f, 36f);
            float elapsed = Time.time - _hitTime;
            // A quick flinch, then a smaller protective pose while the animal
            // closes in. Running out of the way gives the arms back to the gait.
            float alarm = 0f;
            if (_kind == ImpactKind.Startle && grounded)
            {
                float guard = .76f * StepArc((elapsed - .19f) / 1.39f)
                    * (1f - Mathf.InverseLerp(.45f, 2.4f, speed));
                alarm = _strength * Mathf.Max(StepArc(elapsed / .76f), guard);
            }
            float attention = Mathf.Clamp01(Mathf.Abs(lag) / 18f + carrying + alarm);
            if (attention > 0.01f)
            {
                Vector3 look = Quaternion.AngleAxis(lag, Vector3.up) * transform.forward;
                _animator.SetLookAtWeight(attention * 0.8f, 0f, 0.9f, 0f, 0.5f);
                Vector3 target = _animator.bodyPosition + Vector3.up * (0.65f - 0.35f * carrying) + look * 3f;
                if (prop != null)
                    target = Vector3.Lerp(target, prop.Center, prop.Reach);
                if (alarm > 0f)
                {
                    // Track the horn with the head only, including a glance over the
                    // nearer shoulder. Camera aim and the held object's direction stay put.
                    float angle = Mathf.Clamp(Mathf.Atan2(-_push.x, -_push.z) * Mathf.Rad2Deg, -68f, 68f);
                    Vector3 toward = Quaternion.AngleAxis(angle, Vector3.up) * transform.forward;
                    target = Vector3.Lerp(target, _animator.bodyPosition + toward * 2f, alarm);
                }
                _animator.SetLookAtPosition(target);
            }

            float recoil = _strength * (Pulse(elapsed / 0.32f) - 0.38f * Pulse((elapsed - 0.25f) / 0.28f));
            float flail = _strength * Pulse(elapsed / 0.55f);
            if (_kind == ImpactKind.Startle)
            {
                recoil *= .62f;
                flail = grounded ? Mathf.Max(flail, alarm) : 0f;
            }
            float turn = Mathf.Clamp01(Mathf.Abs(turnRate) / 300f) * Mathf.Clamp01(speed / 4f);
            float brake = Mathf.Clamp01(Mathf.Abs(acceleration) / 24f);
            _inertiaDrive = Mathf.Max(0.7f * flail, 0.23f * Mathf.Max(turn, brake));
            bool shield = (_kind is ImpactKind.Prop or ImpactKind.Startle) && flail > 0f;
            // Stumble sideways even on a head-on bump, then overcorrect on the way back.
            float wobble = _kind == ImpactKind.Player ? 13f * flail * Mathf.Sin(elapsed * 17f) : 0f;
            float hitPitch = _lean.x + recoilAngle * recoil * _push.z;
            float hitRoll = _lean.y - recoilAngle * recoil * _push.x + wobble;
            // On a replica, the shoulder swing and planted feet can outlast
            // visible takeoff. Use the same hand solve without inventing a
            // second airborne interval for sounds and landing reactions.
            if (grounded && prop != null && prop.AirGrip)
            {
                BraceGrip(prop);
                return;
            }
            if (!grounded)
            {
                ClearFooting();
                _support = _bracing = 0f;
                _step = default;
                // A jump or ledge departure ends the footwork, including on replicas.
                if (_kind == ImpactKind.Stumble)
                {
                    _strength = flail = 0f;
                    hitPitch = _lean.x;
                    hitRoll = _lean.y;
                }
                _airTime += Time.deltaTime;
                _fallSpeed = Mathf.Max(_fallSpeed, -vertical);
                _sound?.Air(_airTime, _fallSpeed);
                _inertiaDrive = Mathf.Max(_inertiaDrive, Mathf.InverseLerp(1.5f, 6f, _fallSpeed));
                float drop = Mathf.SmoothStep(0f, 1f, _fallSpeed / 6f);
                // The authored jump carries the arm swing. Only a hard fall or an impact
                // overrides it. Reach with the lead foot first, then bring in the other.
                _fallBrace = Mathf.InverseLerp(.55f, 1.8f, _takeoffHeight - _height);
                _runIn = running * (1f - _fallBrace);
                // One knee tucks before the other, then give touchdown back to the feet.
                float tossed = _kind == ImpactKind.Toss ? flail : 0f;
                float scramble = tossed * Mathf.Sin(elapsed * 22f);
                float tuck = tossed * (1f - drop);
                ExtendFoot(AvatarIKGoal.LeftFoot, drop, tuck * (.72f + .28f * scramble));
                ExtendFoot(AvatarIKGoal.RightFoot, drop * drop, tuck * (.72f - .28f * scramble));
                hitRoll += 10f * scramble;
                if (!holding)
                    BalanceArms(flail + _fallBrace, shield ? flail : 0f, scramble);
                Tilt((hitPitch - 4f * drop) * scale, hitRoll * scale);
                // Keep the low pickup within arm's reach as the feet leave the
                // ground. The normal lift releases this bend even in mid-air.
                if (prop != null && prop.AirGrip)
                    BraceGrip(prop);
                return;
            }

            if (_airTime > 0f)
                BeginLanding(holding, speed);

            // Compress, spring up, then settle with one softer knee bend.
            _landingTime += Time.deltaTime;
            float phase = _landingTime / (landingDuration * (1f - .29f * _runIn + .38f * _fallBrace));
            float land = _impact * Pulse(phase);
            float bend = land * (1f - .42f * _runIn) + .21f * (1f - _runIn) * _impact * Pulse(phase - .85f);
            if (shield)
                bend += _strength * (Pulse(elapsed / 0.27f) + 0.45f * Pulse((elapsed - 0.25f) / 0.3f));
            // Keep the arm swing through a regular touchdown. Brace only after a long fall.
            float spread = _fallBrace * _impact * Mathf.Clamp01(1f - phase / .82f) * .65f + flail;
            float follow = _impact * (Pulse((phase - 0.1f) / 0.95f) - 0.42f * Pulse((phase - 0.72f) / 0.85f));
            UpdateFooting(speed);
            if (_kind == ImpactKind.Stumble && _strength > 0f && elapsed < 0.84f)
            {
                _support = _bracing = 0f;
                _step = default;
                RecoverBalance(elapsed, speed, holding, hitPitch, hitRoll, flail);
                return;
            }
            if (!holding)
                _press.Sample(_movement ? _movement.HandContact : null, transform, speed, _movement && _movement.Bracing);
            bool pushing = _press.Weight > 0f;
            if (pushing) _poseFrame = -1;
            float slope = Mathf.Clamp01(_downhill.magnitude * 2f);
            float rest = 1f - Mathf.Clamp01(speed / 0.8f + slope + _edge + bend + flail);
            float breath = (Time.time * 2.45f) + _breathOffset;
            // Finish both landing bends on two feet before starting the idle clock.
            if (holding || pushing || (_impact > 0f && phase < 1.85f))
                rest = 0f;
            // Shift towards the loaded leg. Read the actual stride before correcting
            // either foot so this follows the clip through speed and scale changes.
            Vector3 feet = _animator.GetIKPosition(AvatarIKGoal.LeftFoot) - _animator.GetIKPosition(AvatarIKGoal.RightFoot);
            float size = _animator.humanScale * transform.localScale.y;
            if (holding || pushing || flail > 0f || (_impact > 0f && phase < 1f))
                _step = default;
            else
                _step.Update(transform, size, speed, acceleration, yaw, Vector3.Dot(feet, transform.forward));
            float stride = Mathf.Clamp01(speed / PlayerAnimation.WalkThreshold) * (1f - Mathf.Clamp01(flail + bend));
            float support = Mathf.Clamp(feet.y / (0.13f * size), -1f, 1f);
            support = Mathf.Lerp(support, _haul.Pivot.Support, _haul.Pivot.Weight);
            _support = Mathf.Lerp(_support, stride * support, 1f - Mathf.Exp(-24f * Time.deltaTime));
            float braking = Mathf.InverseLerp(6f, 26f, -acceleration) * (1f - Mathf.Clamp01(flail + bend));
            _bracing = Mathf.Lerp(_bracing, braking, 1f - Mathf.Exp(-17f * Time.deltaTime));

            // Keep the feet planted and lean into the grade. A drop beside the path is
            // a gaze and sound cue. The walking cycle continues.
            float pace = Mathf.Clamp01(speed / 5f);
            float grade = slope * (0.45f + 0.55f * pace);
            Vector3 tilt = -transform.InverseTransformDirection(_downhill.normalized) * (slopeLean * grade);
            float swing = Mathf.Clamp(Vector3.Dot(feet, transform.forward) / (0.72f * size), -1f, 1f);
            int step = 0;
            if (_gait != null && _gait.isActiveAndEnabled)
            {
                float free = 1f - Mathf.Clamp01(spread + bend + _bracing + _step.Weight + _press.Weight);
                _gait.PrepareStep(_support, swing, stride * free, turnRate, _edge, holding || pushing,
                    rest * free, free, prop?.FollowThrough, _step);
                _inertiaDrive = Mathf.Max(_inertiaDrive, _gait.GrowthInertia);
                if (_haul.Pivot.Weight > 0f)
                {
                    step = _haul.Pivot.Landed;
                    _loadedFoot = step;
                }
                else step = FootTransfer(speed, support);
                _sound?.Ground(speed, step, _edge, _gait.Idle);
                rest = 0f; // This rig supplies its own breathing and weight transfer.
            }
            float sway = _skid * Mathf.Sin(Time.time * 12f + _breathOffset);
            hitPitch -= _skid * 15f;
            hitRoll += sway * 11f;
            if (!holding)
                BalanceArms(pushing ? spread : Mathf.Max(spread, _skid), shield ? flail : 0f, pushing ? 0f : sway);
            float plant = _impact * (1f - Mathf.SmoothStep(0f, 1f, (_landingTime - 0.055f) / 0.105f));
            AnchorFoot(AvatarIKGoal.LeftFoot, _press.Step(transform, -1f), plant, step < 0);
            AnchorFoot(AvatarIKGoal.RightFoot, _press.Step(transform, 1f), plant, step > 0);
            float shift = weightShift * (_support + 1.3f * _step.Shift - _runIn * land) * size;
            float crouch = 0.08f * slope + .085f * _skid
                + rest * (0.006f + 0.006f * Mathf.Cos(breath)) + brakingDepth * (_bracing + .85f * _step.Lean);
            // Reach down on a real drop, never on a level jump or while either hand is busy.
            float catchFall = holding ? 0f : _fallBrace * land;
            float absorb = holding ? 0f : .52f * land * (1f - _runIn);
            crouch += .365f * catchFall * size;
            _animator.bodyPosition -= Vector3.up * (((bend + absorb + 0.65f * flail) * landingDepth + crouch) * scale);
            _animator.bodyPosition += transform.right * (scale * (-0.004f * _lean.y + rest * 0.018f * Mathf.Sin(breath * 0.5f)));
            _animator.bodyPosition += transform.right * (shift * scale);
            _animator.bodyPosition -= transform.forward * ((0.055f * bend + 0.04f * _bracing) * scale + 0.065f * carrying);
            float posture = (12f + 12f * running) * carrying * (1f - plant);
            hitPitch += 10f * _step.Lean + 41f * catchFall;
            if (catchFall > 0f && _palm.HasValue)
                hitRoll -= 13f * SupportHand(_palm.Value, size, catchFall);
            Tilt((hitPitch + 7f * bend + 8f * follow + tilt.z + rest * Mathf.Sin(breath)) * scale - posture,
                (hitRoll - tilt.x + 3f * follow + 75f * shift) * scale);
            if (prop != null && prop.Active)
                prop.ApplyBody(_animator);
            if (_haul.Weight > 0f)
                _haul.Apply(_animator);
            else if (pushing)
                _press.Apply(_animator);
            else if (!holding && Time.time < _shakeUntil)
                PullBranch();
        }

        void BraceGrip(CarryPose prop)
        {
            if (prop.Reach > 0f) prop.ApplyBody(_animator);
            // The grip can arrive ahead of the replicated upper layer.
            CarryHandIK.Grip(_animator, prop, 1f);
        }

        internal void ShakeBranch(Vector3 grip)
        {
            _branch = grip;
            _shakeUntil = Time.time + .48f;
        }

        void PullBranch()
        {
            float t = 1f - (_shakeUntil - Time.time) / .48f;
            float weight = Mathf.Sin(Mathf.PI * t);
            float tug = Mathf.Sin(4f * Mathf.PI * t);
            var toward = _branch - transform.position;
            if (Vector3.Dot(toward, transform.forward) < 0f || toward.sqrMagnitude > 1.65f) return;
            var palm = transform.position + Vector3.ClampMagnitude(toward, .73f)
                + transform.forward * (.105f * tug);
            _animator.bodyRotation = Quaternion.AngleAxis(weight * (8f + 9f * tug), transform.right)
                * _animator.bodyRotation;
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, weight);
            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
            _animator.SetIKPosition(AvatarIKGoal.LeftHand, palm - transform.right * .16f);
            _animator.SetIKPosition(AvatarIKGoal.RightHand, palm + transform.right * .16f);
            _animator.SetLookAtWeight(.65f * weight);
            _animator.SetLookAtPosition(_branch + Vector3.up);
        }

        // Use the uncorrected ankle heights for timing, then emit the corrected
        // sole target below. Muting the voice or feet never stops the stride.
        int FootTransfer(float speed, float support)
        {
            if (speed < .28f)
            {
                _loadedFoot = 0;
                return 0;
            }
            if (Mathf.Abs(support) <= .06f) return 0;
            int loaded = support > 0f ? 1 : -1;
            bool changed = _loadedFoot != 0 && loaded != _loadedFoot;
            _loadedFoot = loaded;
            if (!changed || Time.time < _nextStep) return 0;
            _nextStep = Time.time + .095f;
            return loaded;
        }

        void BeginLanding(bool holding, float speed)
        {
            _impact = Mathf.Max(Mathf.InverseLerp(.12f, .65f, _airTime), Mathf.InverseLerp(2f, 8f, _fallSpeed));
            _sound?.Land(_impact);
            if (_impact >= .12f) _nextStep = Time.time + .18f;
            if (_airTime > .18f) Landed?.Invoke(this, _apex - _height);
            _airTime = _landingTime = _fallSpeed = 0f;
            _touchdown = transform.position;
            _palm = null;
            if (holding || _fallBrace <= .1f || _movement == null)
                return;

            // Probe once where the supporting shoulder will be at maximum compression.
            float size = _animator.humanScale * transform.localScale.y;
            Vector3 ahead = transform.right * (.34f * size)
                          + transform.forward * (.51f * size + Mathf.Min(speed * .12f, .55f));
            if (_movement.TryGetGroundHit(_touchdown + ahead + Vector3.up * .45f, .85f, out var hit)
                && hit.rigidbody == null)
                _palm = hit.point + hit.normal * (.17f * size);
        }

        float SupportHand(Vector3 palm, float size, float compression)
        {
            Vector3 reach = Vector3.ProjectOnPlane(palm - transform.position, Vector3.up) / size;
            float weight = Mathf.SmoothStep(0f, 1f, compression * 1.25f)
                         * (1f - Mathf.InverseLerp(.78f, 1.12f, reach.magnitude));
            // Release early when the player has already run past the contact.
            _handSupport = weight * Mathf.InverseLerp(-.25f, .1f, Vector3.Dot(reach, transform.forward));
            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, _handSupport);
            _animator.SetIKPosition(AvatarIKGoal.RightHand, palm);
            return _handSupport;
        }

        internal static Vector3 LandingFoot(Animator rig, AvatarIKGoal foot)
        {
            // The model origin follows the soles, including the controller's contact clearance.
            Vector3 offset = foot == AvatarIKGoal.LeftFoot
                ? new Vector3(-0.16f, 0.1f, 0.18f) : new Vector3(0.16f, 0.1f, -0.1f);
            return rig.transform.position + rig.transform.rotation * offset * (rig.humanScale * rig.transform.localScale.y);
        }

        internal Vector3 FirstContact(AvatarIKGoal foot)
        {
            Vector3 point = LandingFoot(_animator, foot);
            float size = _animator.humanScale * transform.localScale.y;
            // Bring the left paw forward. The other heel is still swinging when the first paw lands.
            Vector3 offset = foot == AvatarIKGoal.LeftFoot ? new Vector3(0f, 0f, .115f)
                : new Vector3(0f, .155f, -.21f);
            return point + transform.rotation * offset * (size * _runIn);
        }

        void ExtendFoot(AvatarIKGoal foot, float drop, float tuck = 0f)
        {
            float weight = .85f * drop + tuck;
            if (weight <= 0f) return;
            Vector3 target = FirstContact(foot);
            if (tuck > 0f)
            {
                Vector3 offset = (Vector3.up * .19f + transform.forward * .12f) * _animator.humanScale;
                target = Vector3.Lerp(target, _animator.GetIKPosition(foot) + offset, tuck / weight);
            }
            _animator.SetIKPositionWeight(foot, weight);
            _animator.SetIKPosition(foot, target);
        }

        void ClearFooting()
        {
            _downhill = Vector3.zero;
            _edge = 0f;
            _rim = _leftInset = _rightInset = Vector3.zero;
        }

        void UpdateFooting(float speed)
        {
            if (_movement == null)
                return;
            _movement.ReadFooting(out Vector3 normal, out Vector3 edge);
            Vector3 gradient = Vector3.ProjectOnPlane(normal, Vector3.up) / Mathf.Max(normal.y, 0.1f);
            float blend = 1f - Mathf.Exp(-15f * Time.deltaTime);
            _downhill = Vector3.Lerp(_downhill, gradient, blend);
            _edge = Mathf.Lerp(_edge, edge.magnitude, blend);
            _rim = speed < .8f ? edge : Vector3.zero;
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
            // The authored paws trail the elbows. Only override them for balance or protection.
            float weight = Mathf.Clamp01(spread) * armBalance;
            if (weight <= 0f)
                return;
            Vector3 center = _animator.bodyPosition + transform.up * (0.4f + 0.24f * shield)
                            + transform.forward * (0.15f + 0.14f * shield);
            Vector3 reach = (transform.right * Mathf.Lerp(0.78f, 0.14f, shield)
                           - transform.up * (0.48f * sway) + transform.forward * (0.22f * sway)) * _animator.humanScale;
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, weight);
            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
            _animator.SetIKPosition(AvatarIKGoal.LeftHand, center - reach);
            _animator.SetIKPosition(AvatarIKGoal.RightHand, center + reach);
        }

        // At rest on a narrow lip, draw only the unsupported paw back
        // towards solid ground. Leave the walking stride and the body alone.
        Vector3 RimInset(AvatarIKGoal foot, Vector3 ankle)
        {
            ref Vector3 inset = ref (foot == AvatarIKGoal.LeftFoot ? ref _leftInset : ref _rightInset);
            Vector3 target = Vector3.zero;
            if (_rim != Vector3.zero)
            {
                Vector3 origin = ankle;
                origin.y = _movement.Sole.y + .15f;
                if (!_movement.TryGetGroundHit(origin, .32f, out _))
                {
                    Vector3 inward = Vector3.ProjectOnPlane(_movement.Sole - ankle, Vector3.up);
                    Vector3 shift = Vector3.ClampMagnitude(inward - _rim * .03f, .18f);
                    if (_movement.TryGetGroundHit(origin + shift, .32f, out _))
                        target = shift;
                }
            }
            inset = Vector3.MoveTowards(inset, target, 1.5f * Time.deltaTime);
            return inset;
        }

        void AnchorFoot(AvatarIKGoal foot, Vector3 offset, float plant = 0f, bool stepped = false)
        {
            Vector3 position = _animator.GetIKPosition(foot);
            // The air clip still has raised knees during the transition. Keep the
            // leading foot at first contact until the running stride takes over.
            Quaternion orientation = _animator.GetIKRotation(foot);
            _gait?.PoseFoot(foot, ref position, ref orientation);
            _haul.Step(transform, foot, ref position, ref orientation);
            _step.PoseFoot(transform, _animator.humanScale * transform.localScale.y, foot, ref position, ref orientation);
            if (plant > 0f)
            {
                Vector3 contact = FirstContact(foot);
                if (foot == AvatarIKGoal.LeftFoot)
                {
                    Vector3 travel = Vector3.ProjectOnPlane(transform.position - _touchdown, Vector3.up);
                    contact -= Vector3.ClampMagnitude(travel, (.48f + .18f * _runIn) * _animator.humanScale * transform.localScale.y);
                }
                else
                {
                    float swing = Mathf.SmoothStep(0f, 1f, (_landingTime - .03f) / .12f);
                    contact += transform.forward * (.77f * swing * _runIn * _animator.humanScale * transform.localScale.y);
                }
                position = Vector3.Lerp(position, contact, plant);
                orientation = Quaternion.Slerp(orientation, transform.rotation, plant);
            }
            if (_downhill.sqrMagnitude > 0.0001f)
            {
                // Project the whole stance, including the rear foot set back to brace.
                float drop = Vector3.Dot(_downhill, position + offset - transform.position);
                position.y -= Mathf.Clamp(drop, -0.18f, 0.18f);
                Quaternion rotation = Quaternion.FromToRotation(Vector3.up, Vector3.up + _downhill);
                orientation = rotation * orientation;
            }
            // Preserve the clip's sole angle on flat ground too. Otherwise the knee bend
            // from a heavy belly rotates the toes through the floor around the pinned ankle.
            _animator.SetIKRotationWeight(foot, 1f);
            _animator.SetIKRotation(foot, orientation);
            _animator.SetIKPositionWeight(foot, 1f);
            offset += RimInset(foot, position + offset);
            _animator.SetIKPosition(foot, position + offset);
            if (stepped) Stepped?.Invoke(position + offset, transform.forward, _loadedFoot);
        }
    }
}
