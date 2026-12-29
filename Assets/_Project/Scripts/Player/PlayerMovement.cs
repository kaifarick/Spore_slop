using SporeSlop.NetworkPlay;
using UnityEngine;

namespace SporeSlop.Player
{
    public enum ImpactKind : byte { Wall, Player, Prop, Stumble, Brace, Startle, Toss }

    /// <summary>
    /// CharacterController locomotion: walk / sprint / jump / gravity.
    /// Player root does not yaw — <see cref="rotationTarget"/> (Visual) faces move direction.
    /// Grounding uses Move collision flags, plus a downward ray (ignoring self) to snap out of
    /// floor penetration. Unity 6 requires CharacterController.includeLayers to be set explicitly.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Speed")]
        [SerializeField] float walkSpeed = 4f;
        [SerializeField] float sprintSpeed = 7f;
        [SerializeField, Min(0f)] float acceleration = 21f;
        [SerializeField, Min(0f)] float deceleration = 27f;
        [SerializeField, Min(0f)] float reverseBraking = 35f;
        [SerializeField, Min(0f)] float airAcceleration = 8f;
        [SerializeField, Min(0f)] float airDrag = 1.5f;

        [Header("Wall impact")]
        [Tooltip("Minimum speed into a wall in m/s. A glancing hit keeps its tangent speed.")]
        [SerializeField, Min(0f)] float impactThreshold = 5.2f;
        [SerializeField, Range(0f, 0.75f)] float wallRestitution = 0.56f;

        [Header("Player and prop impacts")]
        [SerializeField, Min(0f)] float bumpThreshold = 2.5f;
        [Tooltip("Speed along the contact normal in m/s. For two players use their closing speed.")]
        [SerializeField, Min(0f)] float stumbleThreshold = 6.25f;
        [SerializeField, Min(0f)] float bumpRecovery = 0.55f;
        [SerializeField, Range(0f, 0.5f)] float maxStaggerDistance = 0.28f;

        [Header("Sprint Stamina")]
        [SerializeField, Min(0f)] float maxStamina = 100f;
        [SerializeField, Min(0f)] float sprintDrainPerSecond = 15f;
        [SerializeField, Min(0f)] float restRecoveryPerSecond = 25f;

        [Header("Jump & Gravity")]
        [SerializeField] float jumpHeight = 1.2f;
        [SerializeField] float gravity = -20f;
        [SerializeField] float groundedStickForce = -2f;
        [SerializeField] float maxFallSpeed = 25f;
        [SerializeField, Min(0f)] float ledgeGraceSeconds = 0.1f;
        [SerializeField, Min(0f)] float jumpBufferSeconds = 0.12f;
        [Tooltip("Maximum ground probe tolerance near the feet.")]
        [SerializeField] float groundSnapDistance = 0.2f;
        [SerializeField] LayerMask groundMask = ~0;

        [Header("Footing")]
        [SerializeField, Range(0.25f, 0.8f)] float edgeReach = 0.48f;
        [SerializeField, Min(0.2f)] float edgeDrop = 0.55f;
        [SerializeField, Range(1f, 3f)] float edgeBraking = 1.65f;
        [SerializeField, Range(0f, 0.7f)] float downhillMomentum = 0.42f;

        [Header("Rotation")]
        [SerializeField] float rotationSpeed = 12f;
        [SerializeField, Min(1f)] float pivotDegreesPerSecond = 900f;
        [Tooltip("Usually the Visual child — not the player root (Cinemachine follows the root).")]
        [SerializeField] Transform rotationTarget;
        internal Quaternion Facing => rotationTarget.rotation;
        internal ShoulderRide Ride { get; private set; }
        internal bool OnShoulders => Ride && Ride.Riding;
        internal bool CarryingPartner => Ride && Ride.Carrying;
        internal bool StableForRide => CanAssist && !HandContact && _staggerTime <= 0f &&
            Time.time > _jumpRequestedUntil;
        internal Vector3 TravelVelocity => _horizontalVelocity + Vector3.up * (_grounded ? 0f : _verticalVelocity);
        internal Vector3 CarryInput => GetCameraRelativeDirection(_moveInput) * Mathf.Clamp01(_moveInput.magnitude);
        SharedLog Log => _grab ? _grab.Log : null;
        public RollingStone Pushing { get; internal set; }
        public RollingStone Bracing { get; internal set; }
        internal RollingStone HandContact => Pushing ? Pushing : Bracing;
        readonly Collider[] _pushCandidates = new Collider[16];

        [Header("References")]
        [SerializeField] Transform cameraTransform;

        static readonly RaycastHit[] GroundHits = new RaycastHit[8];
        static readonly Vector3[] ProbeDirections = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };

        RagdollWaistCarry CarriedBody => _grab != null && _grab.Held != null ? _grab.Held.WaistCarry : null;

        CharacterController _controller;
        Vector2 _moveInput;
        bool _sprintRequested;
        bool _worldSpaceInput;
        PlayerGrab _grab;
        MutationActions _actions;
        LedgeRescue _rescue;
        Vector3 _horizontalVelocity;
        Vector3 _groundNormal = Vector3.up;
        Vector3 _edge;
        Vector3 _wallNormal;
        Vector3 _rimContact;
        Vector3 _slidingOff;
        float _wallSpeed;
        bool _blockedBySide;
        PlayerMovement _partner;
        Vector3 _bumpNormal;
        float _closingSpeed;
        float _nextBump;
        Vector3 _staggerTravel;
        Vector3 _braceNormal;
        float _staggerTime, _staggerDuration;
        bool _pulledOver;
        float _verticalVelocity;
        float _jumpRequestedUntil = float.NegativeInfinity;
        float _ledgeGraceUntil = float.NegativeInfinity;
        float _jumpTransit;
        bool _grounded = true;
        bool _locomotionEnabled = true;
        bool _hasMoveInput;
        float _targetMoveSpeed;

        public float VerticalVelocity => _verticalVelocity;
        public event System.Action<ImpactKind, Vector3, float> Impact;
        public float HorizontalSpeed { get; private set; }
        // A bump displaces the capsule even under a stationary player. Recovery
        // poses supply those steps, while voluntary movement can still resume.
        internal float GaitSpeed => Pushing != null ? Mathf.Min(Pushing.Speed, _targetMoveSpeed) : _staggerTime > 0f
            ? Mathf.Min(HorizontalSpeed, _horizontalVelocity.magnitude) : HorizontalSpeed;
        public bool IsGrounded => _grounded;
        internal ForageRoute Route { get; set; }
        internal float FootSlip
        {
            get
            {
                var clay = Route ? Route.Clay : null;
                if (!clay || !_controller) return 0f;
                return clay.Slip(Sole, StaggerFactor);
            }
        }

        public float WalkSpeed => walkSpeed;
        // Server-side modifiers always start from prefab values, including after a second mutation.
        internal float SprintFactor { get; set; } = 1f;
        internal float JumpFactor { get; set; } = 1f;
        internal float DrainFactor { get; set; } = 1f;
        internal float StaggerFactor { get; set; } = 1f;
        public float SprintSpeed => sprintSpeed * SprintFactor;
        public float JumpHeight => jumpHeight * JumpFactor;
        internal float JumpSpeed => Mathf.Sqrt(JumpHeight * -2f * gravity);
        bool _leafRebound;
        bool _jumpedOff;
        internal float LaunchSpeed { get; private set; }
        public float SprintDrain => sprintDrainPerSecond * DrainFactor;
        public float StaggerDistance => maxStaggerDistance * StaggerFactor;
        public float CurrentStamina { get; private set; }
        public float MaxStamina => maxStamina;
        /// <summary>True while Move stick/keys are pressed (even if velocity is still ramping).</summary>
        public bool HasMoveInput => _hasMoveInput;
        /// <summary>Desired planar speed before acceleration and collision response.</summary>
        public float TargetMoveSpeed => _targetMoveSpeed;

        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            Ride = GetComponent<ShoulderRide>();
            _actions = GetComponent<MutationActions>();
            _grab = GetComponent<PlayerGrab>();
            _rescue = GetComponent<LedgeRescue>();
            CurrentStamina = maxStamina;

            // Prefab should have Include Layers = Everything; enforce here for Unity 6 safety.
            _controller.includeLayers = ~0;
            _controller.excludeLayers = 0;

            if (rotationTarget == null)
                rotationTarget = transform;

            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
        }

        public void SetMoveInput(Vector2 direction, bool sprint)
        {
            _worldSpaceInput = false;
            _moveInput = direction;
            _sprintRequested = sprint;
        }

        public void SetWorldMoveInput(Vector2 direction, bool sprint)
        {
            SetMoveInput(direction, sprint);
            _worldSpaceInput = true;
        }

        void Update()
        {
            if (!_locomotionEnabled || OnShoulders)
                return;
            if (Bracing && !CanBraceStone)
                Bracing = null;

            bool jump = Time.time <= _jumpRequestedUntil &&
                        (_grounded || Time.time <= _ledgeGraceUntil + _jumpTransit);
            if (_rescue != null && _rescue.Phase != LedgePhase.Free &&
                _rescue.Tick(GetCameraRelativeDirection(_moveInput), jump))
            {
                Pushing = null;
                return;
            }
            if (jump)
            {
                Bracing = null;
                if (Log) Log.Release(_grab);
                float boost = _grounded && _actions != null ? _actions.JumpMultiplier() : 1f;
                _verticalVelocity = JumpSpeed * boost;
                if (_grounded && ProbeUnderfoot(out var support, followLeaf: true) &&
                    support.collider.TryGetComponent(out SpringLeaf leaf))
                {
                    float height = leaf.TakeOff(JumpHeight, JumpFactor);
                    _verticalVelocity = Mathf.Max(_verticalVelocity, Mathf.Sqrt(-2f * gravity * height));
                }
                LaunchSpeed = _verticalVelocity;
                _grounded = false;
                if (_braceNormal != Vector3.zero)
                    _staggerTime = 0f;
                ClearJumpTimers();
            }

            Vector3 travel = MoveHorizontal();
            float? stepStartY = _grounded ? transform.position.y : null;
            float approach = _grounded ? 0f : -_verticalVelocity;
            ApplyMovement(travel);
            ResolveGround(stepStartY, travel.sqrMagnitude > 0f);
            if (_grounded && approach > 0f && ProbeUnderfoot(out var landing) &&
                landing.collider.TryGetComponent(out SpringLeaf landedOn))
            {
                // Equivalent drop in this controller's gravity. Sideways speed
                // doesn't arm the leaf on an ordinary running step.
                float down = approach - .5f * gravity * Time.deltaTime;
                landedOn.Land(down * down / (-2f * gravity));
            }
            if (_grounded)
            {
                _leafRebound = _jumpedOff = false;
                LaunchSpeed = 0f;
                _ledgeGraceUntil = Time.time + ledgeGraceSeconds;
            }
        }

        internal void ReboundFromLeaf(SpringLeaf leaf, float height)
        {
            // Revalidate after compression. Walking away, jumping, rescuing
            // or bracing a stone all take precedence over the recoil.
            if (!CanAssist || Bracing || Pushing || !ProbeUnderfoot(out var hit, followLeaf: true) ||
                hit.collider.gameObject != leaf.gameObject) return;

            ClearJumpTimers();
            _leafRebound = true; // Stronger steering while rising.
            _grounded = false;
            LaunchSpeed = _verticalVelocity = Mathf.Sqrt(-2f * gravity * Mathf.Min(3.15f, height));
        }

        public void TryJump() => QueueJump(0f);

        internal void QueueJump(float transitSeconds)
        {
            if (!_locomotionEnabled || (_rescue != null && _rescue.Busy))
                return;
            if (OnShoulders)
            {
                Ride.RequestJumpOff();
                return;
            }
            // Only a recent real support can qualify. Never extend the deadline cumulatively.
            _jumpTransit = Mathf.Clamp(transitSeconds, 0f, ledgeGraceSeconds);
            _jumpRequestedUntil = Time.time + jumpBufferSeconds;
        }

        // The rider has no independent support, jump buffer, leaf contact or push intent.
        internal void BoardShoulders()
        {
            ClearJumpTimers();
            ClearStagger();
            ClearFooting();
            _leafRebound = _jumpedOff = _hasMoveInput = false;
            _grounded = true; // Resting on the carrier. Use the supported animation layer.
            _horizontalVelocity = Vector3.zero;
            _targetMoveSpeed = HorizontalSpeed = LaunchSpeed = _verticalVelocity = 0f;
            _controller.enabled = false;
        }

        internal void FollowShoulders(Vector3 seat, Quaternion facing)
        {
            transform.position = seat;
            rotationTarget.rotation = facing;
        }

        internal void LeaveShoulders(Vector3 position, Vector3 velocity, bool jump, float push)
        {
            transform.position = position;
            _controller.enabled = true;
            _grounded = false;
            ClearJumpTimers();
            _horizontalVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
            _verticalVelocity = velocity.y;
            _jumpedOff = jump;
            if (jump)
            {
                _horizontalVelocity += CarryInput * push;
                // On ascent add the passenger's jump height to the remaining rise.
                // On descent the same push still has to overcome the fall.
                float pushSpeed = JumpSpeed;
                _verticalVelocity = velocity.y > 0f
                    ? Mathf.Sqrt(velocity.y * velocity.y + pushSpeed * pushSpeed)
                    : velocity.y + pushSpeed;
            }
            LaunchSpeed = Mathf.Max(0f, _verticalVelocity);
            HorizontalSpeed = _horizontalVelocity.magnitude;
        }

        void OnDisable()
        {
            if (Ride) Ride.Interrupt();
            Pushing = Bracing = null;
            _rescue?.Interrupt();
        }

        internal bool CanAct => CanStagger && _controller.enabled;
        internal bool CanAssist => CanAct && _grounded;

        internal void Guide(Vector3 goal, Vector3 facing, bool supported)
        {
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = HorizontalSpeed = _targetMoveSpeed = 0f;
            _hasMoveInput = false;
            _grounded = supported;
            ClearJumpTimers();
            ClearStagger();
            ClearFooting();
            _controller.Move(goal - transform.position);
            rotationTarget.rotation = Quaternion.Slerp(rotationTarget.rotation, Quaternion.LookRotation(facing),
                1f - Mathf.Exp(-rotationSpeed * Time.deltaTime));
        }

        internal void LoseFooting(Vector3 travel)
        {
            _grounded = false;
            ClearJumpTimers();
            _staggerTravel = travel;
            _staggerTime = 1f;
            _staggerDuration = .29f;
            _pulledOver = true;
            _nextBump = Time.time + bumpRecovery;
        }

        void ClearJumpTimers()
        {
            _jumpTransit = 0f;
            _jumpRequestedUntil = float.NegativeInfinity;
            _ledgeGraceUntil = float.NegativeInfinity;
        }

        Vector3 MoveHorizontal()
        {
            Vector2 moveInput = _moveInput;
            _hasMoveInput = moveInput.sqrMagnitude >= 0.01f;
            Vector3 moveDirection = GetCameraRelativeDirection(moveInput);
            var log = Log;
            bool sprinting = !log && _sprintRequested && CurrentStamina > 0f;
            float inputAmount = _hasMoveInput ? Mathf.Clamp01(moveInput.magnitude) : 0f;
            _targetMoveSpeed = inputAmount * (log ? log.Speed : sprinting ? SprintSpeed : walkSpeed);
            if (CarryingPartner) _targetMoveSpeed *= Ride.LoadedSpeed;
            Vector3 targetVelocity = moveDirection * _targetMoveSpeed;
            if (log)
            {
                var toward = log.Steer(_grab, ref targetVelocity);
                if (toward.sqrMagnitude > .01f)
                    rotationTarget.rotation = Quaternion.RotateTowards(rotationTarget.rotation, Quaternion.LookRotation(toward),
                        pivotDegreesPerSecond * Time.deltaTime);
            }

            float rate = _hasMoveInput ? acceleration : deceleration;
            if (!_grounded)
            {
                // A partner chooses the launch time. Let the passenger steer
                // on the way up even if the first input arrives after liftoff.
                bool risingFromLeaf = _leafRebound && _verticalVelocity > 0f;
                rate = !_hasMoveInput ? airDrag : risingFromLeaf ? acceleration : airAcceleration;
            }
            else if (Vector3.Dot(_horizontalVelocity, targetVelocity) < 0f)
                rate = reverseBraking;
            else if (!_hasMoveInput)
            {
                Vector3 direction = _horizontalVelocity.normalized;
                float descent = Mathf.Max(0f, Vector3.Dot(direction, _groundNormal));
                float outward = Mathf.Max(0f, Vector3.Dot(direction, _edge));
                rate *= Mathf.Lerp(1f - descent * downhillMomentum, edgeBraking, outward);
            }
            // Short forward steps can keep up with a team push. Cutting across
            // momentum, reversing or braking needs a firm plant and slips more.
            if (_grounded)
            {
                float slip = FootSlip;
                if (slip > 0f)
                {
                    bool buildingSpeed = targetVelocity.sqrMagnitude > _horizontalVelocity.sqrMagnitude;
                    float alignment = _horizontalVelocity.sqrMagnitude < .01f ? 1f :
                        Vector3.Dot(_horizontalVelocity.normalized, moveDirection);
                    float stride = buildingSpeed ? Mathf.InverseLerp(.75f, .98f, alignment) : 0f;
                    rate *= 1f - slip * (1f - .5f * stride);
                }
            }
            if (_grounded && Route && Route.Brook && !Bracing)
                Route.Brook.Wade(Sole, ref targetVelocity, ref rate);
            Vector3 previous = _horizontalVelocity;
            _horizontalVelocity = Vector3.MoveTowards(
                _horizontalVelocity,
                targetVelocity,
                rate * Time.deltaTime);

            // Integrate the ramp only until the target is reached, then coast.
            // Using the end speed for the entire frame shortens stops at low FPS.
            float rampTime = rate > 0f ? Mathf.Min(Time.deltaTime, (targetVelocity - previous).magnitude / rate) : 0f;
            Vector3 travel = _horizontalVelocity * Time.deltaTime + (previous - _horizontalVelocity) * (0.5f * rampTime);

            // While the first foot finds support, ease back into pressure on the other
            // player. A sidestep or retreat gets full acceleration straight away.
            if (_staggerTime > 0f)
            {
                float inward = Mathf.Min(0f, Vector3.Dot(_horizontalVelocity, _braceNormal));
                _horizontalVelocity -= _braceNormal * (inward * _staggerTime);
                travel = _horizontalVelocity * Time.deltaTime;
            }

            if (!log && moveDirection.sqrMagnitude > 0.01f)
                FaceMovement(moveDirection);
            Pushing = FindPushContact(ref travel);
            // The body advances only on physics ticks. A render frame with zero
            // room for the hands must not restart acceleration from a standstill.
            if (Pushing != null)
                _horizontalVelocity = Vector3.ClampMagnitude(_horizontalVelocity, Pushing.Speed + .65f);
            return travel;
        }

        bool FreeToPress => !CarryingPartner && CanAssist && _staggerTime <= 0f &&
            (_grab == null || (_grab.Held == null && !Log && !_grab.ReadyToCatch));

        internal bool CanBraceStone => FreeToPress && _moveInput.sqrMagnitude < .01f && HorizontalSpeed < .55f;

        internal bool TryPushIntent(out Vector3 intent)
        {
            intent = Vector3.zero;
            if (!FreeToPress || _moveInput.sqrMagnitude < .01f)
                return false;
            intent = GetCameraRelativeDirection(_moveInput) * Mathf.Clamp01(_moveInput.magnitude);
            return true;
        }

        RollingStone FindPushContact(ref Vector3 travel)
        {
            if (!TryPushIntent(out var intent)) return null;
            if (Pushing && Pushing.Approach(this, intent, ref travel)) return Pushing;
            int count = Physics.OverlapSphereNonAlloc(transform.position, .8f + travel.magnitude,
                _pushCandidates, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
                if (_pushCandidates[i].TryGetComponent(out RollingStone stone) && stone.Approach(this, intent, ref travel))
                    return stone;
            return null;
        }

        void FaceMovement(Vector3 intent)
        {
            var carry = CarriedBody;
            float turnLimit = pivotDegreesPerSecond;
            Vector3 facing = intent;
            if (carry != null)
                turnLimit = carry.TurnRate;
            else if (_grounded)
            {
                // Lead a sweeping turn, but save the fast half-turn for the plant.
                float backwards = -Vector3.Dot(_horizontalVelocity, intent);
                if (backwards > 0f)
                    turnLimit *= Mathf.Lerp(1f, 0.22f, Mathf.InverseLerp(0f, walkSpeed, backwards));
                else if (_horizontalVelocity.sqrMagnitude > 1f)
                    facing = Vector3.RotateTowards(_horizontalVelocity.normalized, intent, 24f * Mathf.Deg2Rad, 0f);
            }

            Quaternion current = rotationTarget.rotation;
            Quaternion step = Quaternion.Slerp(current, Quaternion.LookRotation(facing),
                1f - Mathf.Exp(-rotationSpeed * Time.deltaTime));
            rotationTarget.rotation = Quaternion.RotateTowards(current, step, turnLimit * Time.deltaTime);
        }

        Vector3 GetCameraRelativeDirection(Vector2 moveInput)
        {
            if (moveInput.sqrMagnitude < 0.01f)
                return Vector3.zero;

            Quaternion yawRotation = _worldSpaceInput ? Quaternion.identity : GetCameraYawRotation();
            Vector3 forward = yawRotation * Vector3.forward;
            Vector3 right = yawRotation * Vector3.right;
            return (forward * moveInput.y + right * moveInput.x).normalized;
        }

        Quaternion GetCameraYawRotation()
        {
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

            if (cameraTransform == null)
                return Quaternion.identity;

            Vector3 forward = cameraTransform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
                return Quaternion.identity;

            return Quaternion.LookRotation(forward.normalized);
        }

        void ApplyMovement(Vector3 motion)
        {
            // A blow starts at peak speed. A failed grip accelerates as support gives way.
            if (_staggerTime > 0f)
            {
                float before = _staggerTime;
                _staggerTime = Mathf.Max(0f, before - Time.deltaTime / _staggerDuration);
                float delta = _pulledOver
                    ? Mathf.SmoothStep(0f, 1f, before) - Mathf.SmoothStep(0f, 1f, _staggerTime)
                    : before * before - _staggerTime * _staggerTime;
                motion += _staggerTravel * delta;
            }
            motion = CarriedBody?.LimitTravel(motion) ?? motion;
            if (_grounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundedStickForce;
                // Follow the downhill plane instead of outrunning gravity each frame.
                float descent = Vector3.Dot(motion, _groundNormal) / Mathf.Max(_groundNormal.y, 0.1f);
                motion.y = groundedStickForce * Time.deltaTime - Mathf.Max(0f, descent);
            }
            else
            {
                float nextVelocity = Mathf.Max(_verticalVelocity + gravity * Time.deltaTime, -maxFallSpeed);
                motion.y = (_verticalVelocity + nextVelocity) * 0.5f * Time.deltaTime;
                _verticalVelocity = nextVelocity;
            }

            // Clear a rounded rim with the next swept move. Preserve tangential
            // travel, faster outward motion and jumps during the normal ledge grace.
            if (_slidingOff != Vector3.zero && motion.y < 0f)
            {
                float outward = Vector3.Dot(motion, _slidingOff);
                motion += _slidingOff * Mathf.Max(0f, -groundedStickForce * Time.deltaTime - outward);
            }
            _rimContact = Vector3.zero;
            _wallSpeed = 0f;
            _blockedBySide = false;
            _partner = null;
            _closingSpeed = 0f;
            CollisionFlags flags = MoveBody(motion);
            if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f)
                _verticalVelocity = 0f;
            _grounded = (flags & CollisionFlags.Below) != 0 && _verticalVelocity <= 0f;
            Vector3 travel = _controller.velocity;
            travel.y = 0f;
            HorizontalSpeed = travel.magnitude;
            // Move also reports Sides on a walkable incline. Feeding its projected travel
            // back into acceleration every frame would almost stop a high-FPS climb.
            if (_blockedBySide && (flags & CollisionFlags.Sides) != 0)
                _horizontalVelocity = Vector3.ClampMagnitude(travel, _horizontalVelocity.magnitude);
            if (_partner != null && _grounded)
            {
                float strength = Mathf.Clamp01(_closingSpeed / Mathf.Max(sprintSpeed * 1.3f, 0.1f));
                var kind = _closingSpeed >= Mathf.Max(stumbleThreshold, _partner.stumbleThreshold)
                    ? ImpactKind.Stumble : ImpactKind.Player;
                Stagger(kind, _bumpNormal, strength);
                _partner.Stagger(kind, -_bumpNormal, strength);
            }
            else if (_wallSpeed > impactThreshold && _grounded)
            {
                float strength = Mathf.InverseLerp(impactThreshold, Mathf.Max(sprintSpeed, impactThreshold + 0.1f), _wallSpeed);
                _horizontalVelocity = Vector3.ProjectOnPlane(_horizontalVelocity, _wallNormal)
                    + _wallNormal * (_wallSpeed * wallRestitution * strength);
                Impact?.Invoke(_wallSpeed >= stumbleThreshold ? ImpactKind.Stumble : ImpactKind.Wall,
                    _wallNormal, strength);
            }
            UpdateSprintStamina(travel);
        }

        CollisionFlags MoveBody(Vector3 motion)
        {
            if (!_jumpedOff) return _controller.Move(motion);

            // A passenger brushing a high lip must not get a free stair
            // step in midair. Keep the authored offset for all other moves.
            float step = _controller.stepOffset;
            try
            {
                _controller.stepOffset = 0f;
                return _controller.Move(motion);
            }
            finally
            {
                _controller.stepOffset = step;
            }
        }

        bool CanStagger => isActiveAndEnabled && !OnShoulders && _locomotionEnabled && CarriedBody == null &&
            (_rescue == null || !_rescue.Busy);

        internal void HitByProp(Vector3 direction, float speed)
        {
            if (CanStagger && speed > bumpThreshold)
                Stagger(ImpactKind.Prop, direction, Mathf.Clamp01(speed / Mathf.Max(0.1f, walkSpeed)));
        }

        internal void MeetStone(Vector3 direction, float strength, bool prepared)
        {
            if (!CanAssist || Time.time < _nextBump) return;
            // On wet ground the hands can catch the stone, but the feet slide back.
            _horizontalVelocity += direction * (strength * FootSlip * (prepared ? 1.8f : 2.6f));
            if (prepared)
            {
                Impact?.Invoke(ImpactKind.Brace, direction, strength);
                return;
            }
            Pushing = Bracing = null;
            Stagger(strength >= .66f ? ImpactKind.Stumble : ImpactKind.Prop, direction, strength);
        }

        // A warning lets the player dodge, jump or take a prop without a movement penalty.
        internal void Startle(Vector3 direction)
        {
            if (CanAssist && Time.time >= _nextBump)
                Impact?.Invoke(ImpactKind.Startle, direction, .86f);
        }

        internal void MeetRam(Vector3 direction, float force, float distance, float lift)
        {
            // Never replace a jump, a fall, rescue or a ragdoll transition with a launch.
            if (!CanAssist) return;
            Pushing = Bracing = null;
            float height = Mathf.Min(.7f, lift * JumpFactor * StaggerFactor * StaggerFactor);
            bool toss = height >= .19f;
            if (toss)
            {
                _actions?.Close();
                ClearJumpTimers();
                _grounded = false;
                _verticalVelocity = Mathf.Sqrt(-2f * gravity * height);
            }
            _horizontalVelocity += direction * (force * FootSlip * 2.4f);
            float reaction = force * Mathf.Lerp(.55f, 1f, StaggerFactor);
            BeginStagger(toss ? ImpactKind.Toss : ImpactKind.Stumble, direction, reaction,
                distance * force * StaggerFactor, toss ? .36f : .23f);
        }

        void Stagger(ImpactKind kind, Vector3 direction, float strength) =>
            BeginStagger(kind, direction, strength, StaggerDistance * strength, .16f);

        void BeginStagger(ImpactKind kind, Vector3 direction, float strength, float distance, float duration)
        {
            _pulledOver = false;
            _nextBump = Time.time + bumpRecovery;
            if (Vector3.Dot(_horizontalVelocity, direction) < 0f)
                _horizontalVelocity = Vector3.ProjectOnPlane(_horizontalVelocity, direction);
            _staggerTravel = direction * distance;
            _staggerDuration = duration;
            _braceNormal = kind is ImpactKind.Stumble or ImpactKind.Toss ? direction : Vector3.zero;
            _staggerTime = 1f;
            if (kind == ImpactKind.Stumble && _edge != Vector3.zero)
                _rescue?.OnBump(_edge, direction, groundMask);
            Impact?.Invoke(kind, direction, strength);
        }

        // Move can report several contacts. Resolve one pair after Move, never move the other
        // controller recursively. Both players share the recovery window for this collision.
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (_rescue != null && _rescue.Busy)
                return;
            if (hit.collider is BoxCollider && Mathf.Abs(hit.normal.y) < .35f &&
                CanAct && hit.collider.TryGetComponent<ReedPocket>(out var reeds))
            {
                reeds.Bump(-Vector3.Dot(_horizontalVelocity, hit.normal));
                if (reeds.Open) return;
            }
            if (hit.collider is MeshCollider or BoxCollider && !hit.rigidbody &&
                hit.point.y <= Sole.y + _controller.radius + _controller.skinWidth)
            {
                // A sharp edge can report an upward normal even when the sole
                // is outside the rock. Use the actual contact point for the exit.
                Vector3 away = Vector3.ProjectOnPlane(transform.position - hit.point, Vector3.up);
                if (away.sqrMagnitude > _rimContact.sqrMagnitude)
                    _rimContact = away;
            }
            if (hit.normal.y < Mathf.Cos(_controller.slopeLimit * Mathf.Deg2Rad) && hit.normal.y > -0.7f)
                _blockedBySide = true;
            if (!_grounded || CarriedBody != null || Mathf.Abs(hit.normal.y) > 0.25f)
                return;

            Vector3 normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            if (hit.collider is CharacterController)
            {
                if (Time.time < _nextBump || !hit.collider.TryGetComponent(out PlayerMovement other)
                    || !other.CanStagger || !other._grounded || Time.time < other._nextBump)
                    return;
                float closing = -Vector3.Dot(_horizontalVelocity - other._horizontalVelocity, normal);
                if (closing > _closingSpeed && closing > Mathf.Max(bumpThreshold, other.bumpThreshold))
                {
                    _partner = other;
                    _closingSpeed = closing;
                    _bumpNormal = normal;
                }
                return;
            }
            if (hit.rigidbody != null)
                return;
            float speed = -Vector3.Dot(_horizontalVelocity, normal);
            if (speed > _wallSpeed)
            {
                _wallSpeed = speed;
                _wallNormal = normal;
            }
        }

        void UpdateSprintStamina(Vector3 velocity)
        {
            // Use the controller's actual travel so pushing into a wall doesn't spend stamina.
            const float restSpeed = 0.05f;
            bool moving = velocity.x * velocity.x + velocity.z * velocity.z > restSpeed * restSpeed;
            float rate = 0f;
            if (moving && _hasMoveInput && _sprintRequested && !Log)
                rate = -SprintDrain;
            else if (!moving && !_hasMoveInput)
                rate = restRecoveryPerSecond;
            CurrentStamina = Mathf.Clamp(CurrentStamina + rate * Time.deltaTime, 0f, maxStamina);
        }

        // Count only walkable static ground within one step of the previous support.
        // Airborne approaches cannot use this allowance to land on the side of a rock.
        bool TryGetTread(Vector3 sole, float? stepStartY, out RaycastHit hit)
        {
            hit = default;
            if (!stepStartY.HasValue) return false;
            float descent = Mathf.Max(0f, stepStartY.Value - transform.position.y);
            float reach = _controller.stepOffset + _controller.skinWidth - descent;
            return reach > 0f && TryGetGroundHit(sole, reach, out hit) &&
                hit.rigidbody == null && hit.collider is not CharacterController;
        }

        void ResolveGround(float? stepStartY, bool moving)
        {
            ClearFooting();
            if (_verticalVelocity > 0f)
                return;

            float bottomOffset = GetBottomOffset();
            float feetY = transform.position.y + bottomOffset;
            if (!ProbeUnderfoot(out RaycastHit hit))
            {
                Vector3 sole = transform.position + Vector3.up * bottomOffset;
                if (_grounded)
                {
                    // The capsule can already be on the riser while the centre ray
                    // still sees the lower tread. Keep that support even at rest.
                    if (_rimContact != Vector3.zero && !TryGetTread(sole, stepStartY, out _))
                    {
                        // Below alone is not a landing. Don't renew jump grace,
                        // reset a fall or plant the paws on the side of a rock.
                        _grounded = false;
                        Vector3 outward = _rimContact.normalized;
                        // The rounded base reaches a lip before the centre.
                        // Let a landing finish while we actually move inland.
                        if (Vector3.Dot(_controller.velocity, outward) >= -.5f)
                            _slidingOff = outward;
                    }
                    else
                        _edge = ProbeEdge(sole);
                    return;
                }

                // Follow a descending tread only when we walked off support this frame.
                // A jump, an ongoing fall or a larger drop keeps the normal air trajectory.
                if (!moving || !TryGetTread(sole, stepStartY, out hit))
                    return;
                CollisionFlags contact = _controller.Move(Vector3.down * hit.distance);
                if ((contact & CollisionFlags.Below) == 0)
                    return;
            }

            _groundNormal = hit.normal;
            _edge = ProbeEdge(hit.point);
            _grounded = true;
            if (_verticalVelocity < 0f)
                _verticalVelocity = groundedStickForce;

            if (feetY >= hit.point.y - 0.001f)
                return;

            TeleportKeepController(new Vector3(
                transform.position.x,
                hit.point.y - bottomOffset,
                transform.position.z));
        }

        bool ProbeUnderfoot(out RaycastHit hit, bool followLeaf = false)
        {
            float feetY = transform.position.y + GetBottomOffset();
            float probeHeight = _controller.skinWidth + groundSnapDistance;
            Vector3 rayOrigin = new Vector3(
                transform.position.x,
                feetY + probeHeight,
                transform.position.z);
            if (!TryGetGroundHit(rayOrigin, probeHeight + groundSnapDistance, out hit))
                return false;

            // The physics step can lower the leaf between a grounded frame
            // and takeoff. Allow this gap for a jump or the replicated grip pose.
            if (followLeaf && hit.rigidbody && hit.collider.TryGetComponent<SpringLeaf>(out _))
                return feetY - hit.point.y <= groundSnapDistance;

            // The rounded capsule touches a slope uphill of its centre. Account for the
            // resulting vertical gap without increasing jump grace over flat ground.
            float radius = _controller.radius + _controller.skinWidth;
            float slopeGap = radius * (1f / Mathf.Max(hit.normal.y, 0.01f) - 1f);
            return feetY - hit.point.y <= Mathf.Min(groundSnapDistance, _controller.skinWidth + 0.005f + slopeGap);
        }

        Vector3 ProbeEdge(Vector3 support)
        {
            Vector3 missing = Vector3.zero;
            foreach (Vector3 direction in ProbeDirections)
            {
                Vector3 start = support + direction * edgeReach + Vector3.up * edgeReach;
                if (TryGetGroundHit(start, edgeReach + edgeDrop, out _))
                    continue;

                // The map also ends behind solid walls. Only brace for an exposed drop.
                Vector3 shin = support + Vector3.up * _controller.radius;
                if (Physics.Raycast(shin, direction, out RaycastHit barrier, edgeReach,
                        groundMask, QueryTriggerInteraction.Ignore) && barrier.rigidbody == null
                    && !(barrier.collider is CharacterController) && !IsOwnCollider(barrier.collider))
                    continue;
                missing += direction;
            }
            return missing.normalized;
        }

        // Replicas have a disabled controller. Sample the shared level at the rendered
        // position for their pose only. All movement and braking still run on the host.
        internal bool HasGripSupport(bool anticipateRecoil)
        {
            if (isActiveAndEnabled) return _grounded;
            if (!ProbeUnderfoot(out var hit, followLeaf: true)) return false;
            // A transform update can lift the character just after IK. Close
            // the paws during the last part of compression on that replica.
            return !anticipateRecoil || !hit.rigidbody ||
                !hit.collider.TryGetComponent<SpringLeaf>(out var leaf) || !leaf.BracingGrip;
        }

        internal void ReadFooting(out Vector3 normal, out Vector3 edge)
        {
            if (isActiveAndEnabled)
            {
                normal = _groundNormal;
                edge = _edge;
                return;
            }
            bool supported = ProbeUnderfoot(out RaycastHit hit);
            normal = supported ? hit.normal : Vector3.up;
            edge = ProbeEdge(supported ? hit.point : Sole);
        }

        void ClearFooting()
        {
            _groundNormal = Vector3.up;
            _edge = _slidingOff = Vector3.zero;
        }

        internal bool TryGetGroundHit(Vector3 origin, float length, out RaycastHit bestHit)
        {
            bestHit = default;
            int hitCount = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                GroundHits,
                length,
                groundMask,
                QueryTriggerInteraction.Ignore);

            float bestDistance = float.MaxValue;
            bool found = false;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = GroundHits[i];
                if (hit.collider == null)
                    continue;
                if (hit.normal.y < Mathf.Cos(_controller.slopeLimit * Mathf.Deg2Rad))
                    continue;

                // CharacterController is a raycast target — ignoring self prevents upward snap loops.
                if (IsOwnCollider(hit.collider))
                    continue;

                // Held props sit near the body — snapping onto them lifts the player onto the object.
                if (IsHeldCollider(hit.collider))
                    continue;

                if (hit.distance >= bestDistance)
                    continue;

                bestDistance = hit.distance;
                bestHit = hit;
                found = true;
            }

            return found;
        }

        bool IsOwnCollider(Collider col)
        {
            return col.transform == transform || col.transform.IsChildOf(transform);
        }

        bool IsHeldCollider(Collider col)
        {
            if (Log && col.transform == Log.transform) return true;
            return _grab != null && _grab.Held != null && BelongsTo(_grab.Held.transform, col);
        }

        static bool BelongsTo(Transform root, Collider col)
        {
            return col.transform == root || col.transform.IsChildOf(root);
        }

        internal Vector3 Sole => transform.position + Vector3.up * GetBottomOffset();

        float GetBottomOffset()
        {
            return _controller.center.y - _controller.height * 0.5f;
        }

        void TeleportKeepController(Vector3 position)
        {
            _controller.enabled = false;
            transform.position = position;
            _controller.enabled = true;
        }

        /// <param name="resetRotationTarget">
        /// When true (respawn), Visual faces root forward.
        /// When false (end of GettingUp), keep current Visual yaw.
        /// </param>
        /// <param name="verticalVelocity">
        /// Initial vertical velocity. Default stick force; use 0 after GettingUp so the first
        /// Move does not embed into the floor and trigger ResolveGround pop-up.
        /// </param>
        public void ResetState(
            Vector3 position,
            Quaternion rotation,
            bool resetRotationTarget = true,
            float? verticalVelocity = null)
        {
            if (Ride) Ride.Interrupt();
            if (Log) Log.Release(_grab);
            _rescue?.Interrupt();
            Pushing = Bracing = null;
            _actions?.Close();
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);

            if (resetRotationTarget && rotationTarget != null && rotationTarget != transform)
                rotationTarget.localRotation = Quaternion.identity;

            _controller.enabled = true;

            _horizontalVelocity = Vector3.zero;
            ClearFooting();
            ClearStagger();
            HorizontalSpeed = 0f;
            ClearJumpTimers();
            _leafRebound = _jumpedOff = false;
            _verticalVelocity = verticalVelocity ?? groundedStickForce;
            LaunchSpeed = 0f;
            _grounded = true;
            _hasMoveInput = false;
            _targetMoveSpeed = 0f;
        }

        public void SetLocomotionEnabled(bool enabled)
        {
            _locomotionEnabled = enabled;
            if (!enabled)
            {
                if (Ride) Ride.Interrupt();
                if (Log) Log.Release(_grab);
                Pushing = Bracing = null;
                _rescue?.Interrupt();
                _actions?.Close();
                ClearJumpTimers();
                ClearStagger();
                ClearFooting();
            }
        }

        void ClearStagger()
        {
            _pulledOver = false;
            _partner = null;
            _braceNormal = Vector3.zero;
            _staggerTime = _nextBump = 0f;
        }

        public void SetCameraTransform(Transform transform)
        {
            cameraTransform = transform;
        }
    }
}
