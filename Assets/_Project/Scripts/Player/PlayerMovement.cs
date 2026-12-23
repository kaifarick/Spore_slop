using UnityEngine;

namespace SporeSlop.Player
{
    public enum ImpactKind : byte { Wall, Player, Prop, Stumble }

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
        float _wallSpeed;
        bool _blockedBySide;
        PlayerMovement _partner;
        Vector3 _bumpNormal;
        float _closingSpeed;
        float _nextBump;
        Vector3 _staggerTravel;
        Vector3 _braceNormal;
        float _staggerTime;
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
        internal float GaitSpeed => _staggerTime > 0f
            ? Mathf.Min(HorizontalSpeed, _horizontalVelocity.magnitude) : HorizontalSpeed;
        public bool IsGrounded => _grounded;
        public float WalkSpeed => walkSpeed;
        // Server-side modifiers always start from prefab values, including after a second mutation.
        internal float SprintFactor { get; set; } = 1f;
        internal float JumpFactor { get; set; } = 1f;
        internal float DrainFactor { get; set; } = 1f;
        internal float StaggerFactor { get; set; } = 1f;
        public float SprintSpeed => sprintSpeed * SprintFactor;
        public float JumpHeight => jumpHeight * JumpFactor;
        internal float JumpSpeed => Mathf.Sqrt(JumpHeight * -2f * gravity);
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
            if (!_locomotionEnabled)
                return;

            bool jump = Time.time <= _jumpRequestedUntil &&
                        (_grounded || Time.time <= _ledgeGraceUntil + _jumpTransit);
            if (_rescue != null && _rescue.Phase != LedgePhase.Free &&
                _rescue.Tick(GetCameraRelativeDirection(_moveInput), jump))
                return;
            if (jump)
            {
                float boost = _grounded && _actions != null ? _actions.JumpMultiplier() : 1f;
                _verticalVelocity = JumpSpeed * boost;
                _grounded = false;
                if (_braceNormal != Vector3.zero)
                    _staggerTime = 0f;
                ClearJumpTimers();
            }

            Vector3 travel = MoveHorizontal();
            float startY = transform.position.y;
            bool followStep = _grounded && travel.sqrMagnitude > 0f;
            ApplyMovement(travel);
            ResolveGround(followStep ? startY : null);
            if (_grounded)
                _ledgeGraceUntil = Time.time + ledgeGraceSeconds;
        }

        public void TryJump() => QueueJump(0f);

        internal void QueueJump(float transitSeconds)
        {
            if (!_locomotionEnabled || (_rescue != null && _rescue.Busy))
                return;
            // Only a recent real support can qualify. Never extend the deadline cumulatively.
            _jumpTransit = Mathf.Clamp(transitSeconds, 0f, ledgeGraceSeconds);
            _jumpRequestedUntil = Time.time + jumpBufferSeconds;
        }

        void OnDisable() => _rescue?.Interrupt();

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
            bool sprinting = _sprintRequested && CurrentStamina > 0f;
            float inputAmount = _hasMoveInput ? Mathf.Clamp01(moveInput.magnitude) : 0f;
            _targetMoveSpeed = inputAmount * (sprinting ? SprintSpeed : walkSpeed);
            Vector3 targetVelocity = moveDirection * _targetMoveSpeed;

            float rate = _hasMoveInput ? acceleration : deceleration;
            if (!_grounded)
                rate = _hasMoveInput ? airAcceleration : airDrag;
            else if (Vector3.Dot(_horizontalVelocity, targetVelocity) < 0f)
                rate = reverseBraking;
            else if (!_hasMoveInput)
            {
                Vector3 direction = _horizontalVelocity.normalized;
                float descent = Mathf.Max(0f, Vector3.Dot(direction, _groundNormal));
                float outward = Mathf.Max(0f, Vector3.Dot(direction, _edge));
                rate *= Mathf.Lerp(1f - descent * downhillMomentum, edgeBraking, outward);
            }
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

            if (moveDirection.sqrMagnitude > 0.01f)
                FaceMovement(moveDirection);
            return travel;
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
                float duration = _pulledOver ? 0.29f : 0.16f;
                float before = _staggerTime;
                _staggerTime = Mathf.Max(0f, before - Time.deltaTime / duration);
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

            _wallSpeed = 0f;
            _blockedBySide = false;
            _partner = null;
            _closingSpeed = 0f;
            CollisionFlags flags = _controller.Move(motion);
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

        bool CanStagger => isActiveAndEnabled && _locomotionEnabled && CarriedBody == null &&
            (_rescue == null || !_rescue.Busy);

        internal void HitByProp(Vector3 direction, float speed)
        {
            if (CanStagger && speed > bumpThreshold)
                Stagger(ImpactKind.Prop, direction, Mathf.Clamp01(speed / Mathf.Max(0.1f, walkSpeed)));
        }

        void Stagger(ImpactKind kind, Vector3 direction, float strength)
        {
            _pulledOver = false;
            _nextBump = Time.time + bumpRecovery;
            if (Vector3.Dot(_horizontalVelocity, direction) < 0f)
                _horizontalVelocity = Vector3.ProjectOnPlane(_horizontalVelocity, direction);
            _staggerTravel = direction * (StaggerDistance * strength);
            _braceNormal = kind == ImpactKind.Stumble ? direction : Vector3.zero;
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
            if (moving && _hasMoveInput && _sprintRequested)
                rate = -SprintDrain;
            else if (!moving && !_hasMoveInput)
                rate = restRecoveryPerSecond;
            CurrentStamina = Mathf.Clamp(CurrentStamina + rate * Time.deltaTime, 0f, maxStamina);
        }

        void ResolveGround(float? stepStartY)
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
                    _edge = ProbeEdge(sole);
                    return;
                }

                // Follow a descending tread only when we walked off support this frame.
                // A jump, an ongoing fall or a larger drop keeps the normal air trajectory.
                if (!stepStartY.HasValue)
                    return;
                float descent = Mathf.Max(0f, stepStartY.Value - transform.position.y);
                float reach = _controller.stepOffset + _controller.skinWidth - descent;
                if (reach <= 0f || !TryGetGroundHit(sole, reach, out hit) ||
                    hit.rigidbody != null || hit.collider is CharacterController)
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

        bool ProbeUnderfoot(out RaycastHit hit)
        {
            float feetY = transform.position.y + GetBottomOffset();
            float probeHeight = _controller.skinWidth + groundSnapDistance;
            Vector3 rayOrigin = new Vector3(
                transform.position.x,
                feetY + probeHeight,
                transform.position.z);
            if (!TryGetGroundHit(rayOrigin, probeHeight + groundSnapDistance, out hit))
                return false;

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
            edge = ProbeEdge(supported ? hit.point : transform.position + Vector3.up * GetBottomOffset());
        }

        void ClearFooting()
        {
            _groundNormal = Vector3.up;
            _edge = Vector3.zero;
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
            return _grab != null && _grab.Held != null && BelongsTo(_grab.Held.transform, col);
        }

        static bool BelongsTo(Transform root, Collider col)
        {
            return col.transform == root || col.transform.IsChildOf(root);
        }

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
            _rescue?.Interrupt();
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
            _verticalVelocity = verticalVelocity ?? groundedStickForce;
            _grounded = true;
            _hasMoveInput = false;
            _targetMoveSpeed = 0f;
        }

        public void SetLocomotionEnabled(bool enabled)
        {
            _locomotionEnabled = enabled;
            if (!enabled)
            {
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
