using UnityEngine;

namespace SporeSlop.Player
{
    /// <summary>
    /// Bone ragdoll (humanoid): Normal ↔ Ragdoll ↔ GettingUp ↔ Normal.
    ///
    /// GettingUp (linear): Playing → Exiting → Finish (seat CC, restore input once).
    ///
    /// Mixamo Getting Up stores stand-up rise in Root Transform Position (Y). We bake that
    /// into pose (SporeSlop → Setup Player Animation) and keep applyRootMotion false.
    /// Root Y during get-up tracks the floor via <see cref="StickLowestBoneToGround"/>.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerRagdollBody))]
    public class PlayerRagdoll : MonoBehaviour
    {
        enum GetUpPhase
        {
            None,
            Playing,
            Exiting
        }

        string _riseState = "GettingUp";
        const float ExitBlendSeconds = 0.35f;
        const float StickDeadzone = 0.003f;
        const float StickSpeed = 1.6f;

        [Header("References")]
        [Tooltip("Usually Visual — used for facing / tip direction.")]
        [SerializeField] Transform bodyVisual;
        [Tooltip("Kept world-upright while the body tumbles so Cinemachine does not roll.")]
        [SerializeField] Transform cameraTarget;
        [SerializeField] Animator animator;
        [SerializeField] PlayerRagdollBody ragdollBody;

        [Header("Enter Impulse")]
        [SerializeField] float enterTipImpulse = 3.5f;
        [SerializeField] float enterTipTorque = 8f;

        [Header("Fall Trigger")]
        [SerializeField] bool enterOnHardLanding = true;
        [Tooltip("Peak downward speed (m/s) on landing that triggers ragdoll. ~12 ≈ 3.6 m drop at gravity -20.")]
        [SerializeField] float hardLandingSpeed = 12f;

        [Header("Recover")]
        [Tooltip("Seconds after enter before automatic get-up starts.")]
        [SerializeField] float autoRecoverDelay = 2.5f;
        [Tooltip("Contact tolerance for a ragdoll collider on a walkable surface when beginning a get-up.")]
        [SerializeField, Min(0f)] float recoveryGroundClearance = 0.025f;
        [Tooltip("Fallback if Animator never reports GettingUp finished.")]
        [SerializeField] float gettingUpTimeout = 3.5f;
        [Tooltip("Blend from ragdoll bone pose into GettingUp (avoids snap to clip frame 0).")]
        [SerializeField] float getUpPoseBlendDuration = 0.35f;

        [Header("Debug")]
        [SerializeField] bool logEvents;
        [Tooltip("Log root/hips/stick every frame for the last 15% of GettingUp.")]
        [SerializeField] bool logGetUpTail;

        static readonly RaycastHit[] StandHits = new RaycastHit[32];
        static readonly Collider[] HeadContacts = new Collider[16];
        static readonly int IsRagdolledHash = Animator.StringToHash("IsRagdolled");
        static readonly int IsGettingUpHash = Animator.StringToHash("IsGettingUp");

        CharacterController _controller;
        PlayerMovement _movement;
        PlayerInteraction _interaction;
        PlayerGrab _grab;

        Vector3 _cameraTargetLocalPosition;

        float _peakFallSpeed;
        float _recoverAt = -1f;
        Transform _getUpSupport;
        Vector3 _supportPoint;
        Vector3 _supportNormal;
        float _getUpClipEndsAt = -1f;
        float _exitEndsAt = -1f;
        float _gettingUpStartedAt = -1f;
        float _gettingUpClipLength = 2f;
        bool _isRagdolled;
        bool _getUpStateReached;
        GetUpPhase _getUpPhase;

        public bool IsRagdolled => _isRagdolled;

        /// <summary>Control lock for the whole get-up including the exit blend.</summary>
        public bool IsGettingUp => _getUpPhase != GetUpPhase.None;

        /// <summary>
        /// Animator <c>IsGettingUp</c> only. False during exit blend so Locomotion can start.
        /// </summary>
        public bool IsGettingUpForAnimator => _getUpPhase == GetUpPhase.Playing;

        public void ResetFallTracking()
        {
            _peakFallSpeed = 0f;
        }

        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _movement = GetComponent<PlayerMovement>();
            _interaction = GetComponent<PlayerInteraction>();
            _grab = GetComponent<PlayerGrab>();

            if (ragdollBody == null)
                ragdollBody = GetComponent<PlayerRagdollBody>();

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            if (bodyVisual == null)
            {
                Transform visual = transform.Find("Visual");
                bodyVisual = visual != null ? visual : transform;
            }

            if (cameraTarget == null)
            {
                Transform found = transform.Find("CameraTarget");
                if (found != null)
                    cameraTarget = found;
            }

            if (cameraTarget != null)
                _cameraTargetLocalPosition = cameraTarget.localPosition;

            if (ragdollBody != null)
                ragdollBody.EnsureBuilt(animator);

            if (animator != null)
                animator.applyRootMotion = false;
        }

        void Update()
        {
            UpdateFallTracking();
            UpdateAutoRecover();
            UpdateGettingUp();
        }

        public void ToggleRagdoll()
        {
            if (_isRagdolled)
            {
                BeginGettingUp();
                return;
            }

            if (_getUpPhase == GetUpPhase.Playing)
            {
                StartGettingUpExit("debug R");
                return;
            }

            if (_getUpPhase == GetUpPhase.Exiting)
            {
                FinishGettingUp("debug R");
                return;
            }

            EnterRagdoll();
        }

        void LateUpdate()
        {
            if (_getUpPhase == GetUpPhase.Playing)
            {
                // Sample the clip before blending. A swinging fingertip in the transition
                // must never push the whole body up off the ground.
                float stickDy = StickLowestBoneToGround();
                AlignRiseToSlope();
                ragdollBody.TickPoseBlend(Time.deltaTime);
                ClearRisingLimbs();
                if (_riseState == "GettingUp") LiftChinFromFloor();
                float nt = GetGettingUpNormalizedTime();
                if (logGetUpTail && nt >= 0.85f)
                    LogGetUpTail(nt, stickDy);

                UpdateCameraFollowHips();
                return;
            }

            if (_getUpPhase == GetUpPhase.Exiting)
            {
                StickLowestBoneToGround();
                UpdateCameraFollowHips();
                return;
            }

            if (_isRagdolled)
                UpdateCameraFollowHips();
        }

        float GetGettingUpNormalizedTime()
        {
            if (animator == null || !animator.enabled)
                return 0f;

            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            if (!info.IsName(_riseState))
                return 0f;

            return Mathf.Clamp01(info.normalizedTime);
        }

        void LogGetUpTail(float normalized, float stickDy)
        {
            float hipsY = float.NaN;
            Transform hips = animator != null ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            if (hips != null)
                hipsY = hips.position.y;

            Debug.Log(
                $"[PlayerRagdoll] tail nt={normalized:F3} rootY={transform.position.y:F3} hipsY={hipsY:F3} dStick={stickDy:F4}",
                this);
        }

        void UpdateCameraFollowHips()
        {
            if (cameraTarget == null)
                return;

            Vector3 follow = transform.position;
            if (animator != null && animator.enabled)
            {
                Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                if (hips != null)
                    follow = hips.position;
            }
            else if (ragdollBody != null && ragdollBody.Hips != null)
            {
                follow = ragdollBody.Hips.position;
            }

            cameraTarget.position = follow + Vector3.up * _cameraTargetLocalPosition.y;
            // Yaw stays look-driven (CameraTargetLookYaw) so Pan and TPF stay aligned while tumbling.
        }

        void UpdateAutoRecover()
        {
            if (!_isRagdolled || _recoverAt < 0f || Time.time < _recoverAt)
                return;

            BeginGettingUp();
        }

        void UpdateGettingUp()
        {
            if (_getUpPhase == GetUpPhase.None || animator == null || !animator.enabled)
                return;

            if (_getUpPhase == GetUpPhase.Exiting)
            {
                if (Time.time >= _exitEndsAt || IsExitBlendDone())
                    FinishGettingUp("exit blend done");
                return;
            }

            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);

            if (!_getUpStateReached)
            {
                if (info.IsName(_riseState))
                {
                    _getUpStateReached = true;
                    CacheGettingUpClipLength();
                }
                else if (Time.time >= _getUpClipEndsAt)
                {
                    StartGettingUpExit("never entered GettingUp state");
                }

                return;
            }

            if (Time.time >= _getUpClipEndsAt)
            {
                StartGettingUpExit("clip timeout");
                return;
            }

            if (!info.IsName(_riseState))
            {
                StartGettingUpExit("left GettingUp state");
                return;
            }

            // Ignore early normalizedTime glitches right after Play().
            if (Time.time - _gettingUpStartedAt < _gettingUpClipLength * 0.5f)
                return;

            if (!animator.IsInTransition(0) && info.normalizedTime >= 0.995f)
                StartGettingUpExit("clip end");
        }

        bool IsExitBlendDone()
        {
            if (animator == null)
                return true;

            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            return !animator.IsInTransition(0) && !info.IsName(_riseState);
        }

        void CacheGettingUpClipLength()
        {
            if (animator == null)
                return;

            AnimatorClipInfo[] clips = animator.GetCurrentAnimatorClipInfo(0);
            if (clips.Length > 0 && clips[0].clip != null)
            {
                float speed = Mathf.Abs(animator.GetCurrentAnimatorStateInfo(0).speed);
                if (speed < 0.01f)
                    speed = 1f;
                _gettingUpClipLength = Mathf.Max(0.5f, clips[0].clip.length / speed);
            }

            _getUpClipEndsAt = _gettingUpStartedAt + _gettingUpClipLength + getUpPoseBlendDuration + 0.35f;
        }

        void UpdateFallTracking()
        {
            if (_isRagdolled || _getUpPhase != GetUpPhase.None || !enterOnHardLanding)
            {
                if (_isRagdolled || _getUpPhase != GetUpPhase.None)
                    _peakFallSpeed = 0f;
                return;
            }

            if (!_movement.IsGrounded)
            {
                _peakFallSpeed = Mathf.Max(_peakFallSpeed, -_movement.VerticalVelocity);
                return;
            }

            float impactSpeed = _peakFallSpeed;
            _peakFallSpeed = 0f;

            if (impactSpeed < hardLandingSpeed)
                return;

            if (logEvents)
                Debug.Log($"[PlayerRagdoll] Hard landing: {impactSpeed:F1} m/s", this);

            EnterRagdoll();
        }

        [ContextMenu("Enter Ragdoll (Play Mode)")]
        void EnterRagdollFromInspector()
        {
            if (Application.IsPlaying(gameObject) && isActiveAndEnabled)
                EnterRagdoll();
        }

        public void EnterRagdoll(Vector3? extraVelocity = null)
        {
            if (_isRagdolled || _getUpPhase != GetUpPhase.None)
                return;

            if (ragdollBody == null)
            {
                Debug.LogWarning($"{nameof(PlayerRagdoll)} on {name}: missing {nameof(PlayerRagdollBody)}.", this);
                return;
            }

            ragdollBody.EnsureBuilt(animator);
            if (!ragdollBody.IsBuilt)
            {
                Debug.LogWarning($"{nameof(PlayerRagdoll)} on {name}: ragdoll body failed to build (need humanoid Animator).", this);
                return;
            }

            ForceReleaseInteractions();
            SetGameplayInput(false);

            Vector3 tipDir = GetFlatForward();
            float verticalVelocity = _movement.VerticalVelocity;

            _controller.enabled = false;

            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.SetBool(IsGettingUpHash, false);
                animator.SetBool(IsRagdolledHash, true);
                animator.enabled = false;
            }

            Vector3 velocity = tipDir * enterTipImpulse + Vector3.up * Mathf.Max(0f, verticalVelocity);
            if (extraVelocity.HasValue)
                velocity += extraVelocity.Value;

            Vector3 angular = Vector3.Cross(Vector3.up, tipDir) * enterTipTorque;
            ragdollBody.SetRagdollActive(true, velocity, angular);

            _isRagdolled = true;
            ClearGetUpRuntimeState();
            _recoverAt = Time.time + Mathf.Max(0.1f, autoRecoverDelay);

            if (logEvents)
                Debug.Log($"[PlayerRagdoll] Enter (get-up in {autoRecoverDelay:F1}s)", this);
        }

        public void BeginGettingUp()
        {
            if (!_isRagdolled || _getUpPhase != GetUpPhase.None)
                return;

            if (ragdollBody != null && ragdollBody.IsHeld)
                return;

            if (ragdollBody == null || ragdollBody.Hips == null || animator == null)
            {
                RecoverImmediate();
                return;
            }

            if (!TryGetRecoverySupport(out RaycastHit support))
            {
                // A manual request made after release remains eligible on landing.
                _recoverAt = Time.time;
                return;
            }

            _getUpSupport = support.transform;
            _supportPoint = _getUpSupport.InverseTransformPoint(support.point);
            Transform hips = ragdollBody.Hips.transform;
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            Vector3 hipsWorld = hips.position;
            Vector3 lyingAxis = head != null ? head.position - hipsWorld : Vector3.zero;
            _supportNormal = _getUpSupport.InverseTransformDirection(RiseNormal(support, lyingAxis));
            // Decide once while physics still owns the torso. Compare with the actual slope normal.
            Transform chest = animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? hips;
            _riseState = Vector3.Dot(chest.forward, support.normal) > 0f ? "GettingUpBack" : "GettingUp";
            ragdollBody.CapturePose(animator);
            ragdollBody.SetRagdollActive(false, Vector3.zero, Vector3.zero);

            _controller.enabled = false;
            SetGameplayInput(false);

            _isRagdolled = false;
            _getUpPhase = GetUpPhase.Playing;
            _getUpStateReached = false;
            _recoverAt = -1f;
            _gettingUpStartedAt = Time.time;
            _gettingUpClipLength = Mathf.Max(1f, gettingUpTimeout);
            _getUpClipEndsAt = _gettingUpStartedAt + _gettingUpClipLength + 1f;
            _exitEndsAt = -1f;

            // Seat the root once. The captured hips preserve the actual height of the fallen body.
            SetPosition(ClearRiser(FindStandingPosition(hipsWorld), support));

            animator.applyRootMotion = false;
            animator.enabled = true;
            animator.SetBool(IsRagdolledHash, false);
            animator.SetBool(IsGettingUpHash, true);
            animator.Play(_riseState, 0, 0f);
            animator.Update(0f);
            CacheGettingUpClipLength();
            if (animator.GetCurrentAnimatorStateInfo(0).IsName(_riseState))
                _getUpStateReached = true;

            // Match the projected spine of this particular clip, including side and back falls.
            if (bodyVisual != null && head != null)
            {
                Vector3 clipAxis = Vector3.ProjectOnPlane(head.position - hips.position, Vector3.up);
                lyingAxis.y = 0f;
                if (lyingAxis.sqrMagnitude > 0.04f && clipAxis.sqrMagnitude > 0.04f)
                    bodyVisual.Rotate(Vector3.up, Vector3.SignedAngle(clipAxis, lyingAxis, Vector3.up), Space.World);
            }
            ragdollBody.BeginPoseBlend(getUpPoseBlendDuration);

            RestoreCameraTargetLocal();
            UpdateCameraFollowHips();

            if (logEvents)
                Debug.Log("[PlayerRagdoll] GettingUp", this);
        }

        /// <summary>Skip get-up (respawn / fail-safe).</summary>
        public void RecoverImmediate()
        {
            if (!_isRagdolled && _getUpPhase == GetUpPhase.None)
                return;

            Vector3 from = transform.position;
            if (_isRagdolled && ragdollBody != null && ragdollBody.Hips != null)
                from = ragdollBody.Hips.position;
            else if (_getUpPhase != GetUpPhase.None && animator != null)
            {
                Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                if (hips != null)
                    from = hips.position;
            }

            if (ragdollBody != null)
            {
                ragdollBody.SetRagdollActive(false, Vector3.zero, Vector3.zero);
                ragdollBody.ClearPoseBlend();
            }

            SetPosition(FindStandingPosition(from));
            RestoreCameraTargetLocal();

            _controller.enabled = true;
            _movement.ResetState(transform.position, transform.rotation);

            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.enabled = true;
                animator.SetBool(IsRagdolledHash, false);
                animator.SetBool(IsGettingUpHash, false);
            }

            _isRagdolled = false;
            ClearGetUpRuntimeState();
            SetGameplayInput(true);

            if (logEvents)
                Debug.Log("[PlayerRagdoll] RecoverImmediate", this);
        }

        public void Recover() => RecoverImmediate();

        void StartGettingUpExit(string reason)
        {
            if (_getUpPhase != GetUpPhase.Playing)
                return;

            _getUpPhase = GetUpPhase.Exiting;

            if (animator != null)
                animator.SetBool(IsGettingUpHash, false);

            if (ragdollBody != null)
                ragdollBody.ClearPoseBlend();

            _exitEndsAt = Time.time + ExitBlendSeconds;

            if (logEvents || logGetUpTail)
            {
                float hipsY = float.NaN;
                Transform hips = animator != null ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
                if (hips != null)
                    hipsY = hips.position.y;

                Debug.Log(
                    $"[PlayerRagdoll] exit start ({reason}) rootY={transform.position.y:F3} hipsY={hipsY:F3}",
                    this);
            }
        }

        void FinishGettingUp(string reason)
        {
            if (_getUpPhase == GetUpPhase.None)
                return;

            Vector3 beforeSeat = transform.position;
            SetPosition(FindStandingPosition(transform.position));

            if (logEvents || logGetUpTail)
            {
                float lowY = float.NaN;
                float groundY = float.NaN;
                if (ragdollBody != null && animator != null)
                    ragdollBody.TryGetLowestBoneY(animator, out lowY);
                TryGetGroundY(transform.position, out groundY);

                Debug.Log(
                    $"[PlayerRagdoll] finish ({reason}) beforeY={beforeSeat.y:F3} afterY={transform.position.y:F3} groundY={groundY:F3} lowestBoneY={lowY:F3}",
                    this);
            }

            _controller.enabled = true;
            _movement.ResetState(
                transform.position,
                transform.rotation,
                resetRotationTarget: false,
                verticalVelocity: 0f);

            RestoreCameraTargetLocal();
            ClearGetUpRuntimeState();
            SetGameplayInput(true);
        }

        void ClearGetUpRuntimeState()
        {
            _getUpPhase = GetUpPhase.None;
            _getUpSupport = null;
            _getUpStateReached = false;
            _getUpClipEndsAt = -1f;
            _exitEndsAt = -1f;
            _gettingUpStartedAt = -1f;
            _recoverAt = -1f;
        }

        void SetGameplayInput(bool enabled)
        {
            _movement.SetLocomotionEnabled(enabled);
            if (_interaction != null)
                _interaction.enabled = enabled;
            if (_grab != null)
                _grab.enabled = enabled;
        }

        /// <summary>
        /// Keep lowest probe bone on the floor (up and down). Lift-only stacked float height.
        /// </summary>
        float StickLowestBoneToGround()
        {
            if (animator == null || ragdollBody == null)
                return 0f;
            if (!ragdollBody.TryGetLowestBoneY(animator, out float lowY))
                return 0f;
            if (!TryGetGroundY(transform.position, out float groundY))
                return 0f;

            float error = groundY - lowY;
            if (Mathf.Abs(error) <= StickDeadzone)
                return 0f;

            float step = StickSpeed * Time.deltaTime;
            error = Mathf.Clamp(error, -step, step);
            SetPosition(transform.position + Vector3.up * error);
            return error;
        }

        // The small humanoid skull collider leaves the much wider muzzle below the support.
        // Lead the push with the neck, leaving the planted hands and physics bodies in place.
        void LiftChinFromFloor()
        {
            if (_getUpSupport == null) return;
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            var chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            if (head == null || neck == null || chest == null) return;

            Vector3 up = _getUpSupport.TransformDirection(_supportNormal);
            float clearance = Vector3.Dot(head.position - _getUpSupport.TransformPoint(_supportPoint), up);
            float lift = Mathf.InverseLerp(.52f, .23f, clearance / animator.transform.lossyScale.y);
            if (lift <= 0f) return;
            float effort = Mathf.SmoothStep(0f, 1f, (Time.time - _gettingUpStartedAt) / .23f);
            var axis = Vector3.Cross(head.position - chest.position, up);
            var pitch = Quaternion.AngleAxis(38f * lift * effort, axis);
            neck.SetPositionAndRotation(chest.position + pitch * (neck.position - chest.position), pitch * neck.rotation);
        }

        // Two adjacent treads can support the shoulders and feet at different heights.
        // Follow their grade along the lying body, ignoring drops larger than a walkable step.
        Vector3 RiseNormal(RaycastHit support, Vector3 spine)
        {
            spine.y = 0f;
            if (support.normal.y < .999f || spine.sqrMagnitude < .04f) return support.normal;
            Vector3 axis = spine.normalized;
            float reach = .75f * animator.transform.lossyScale.y;
            float step = _controller.stepOffset + .01f;
            Vector3 origin = support.point + Vector3.up * step;
            if (!TryFindWalkableGround(origin + axis * reach, 2f * step, out var front) ||
                !TryFindWalkableGround(origin - axis * reach, 2f * step, out var back))
                return support.normal;
            float grade = (front.point.y - back.point.y) / (2f * reach);
            return (Vector3.up - axis * grade).normalized;
        }

        // Tilt the authored pose around the contact plane, easing upright as the hips rise.
        void AlignRiseToSlope()
        {
            if (_getUpSupport == null) return;
            Vector3 normal = _getUpSupport.TransformDirection(_supportNormal);
            if (normal.y > .9999f) return;
            Transform hips = ragdollBody.Hips.transform;
            float groundY = _getUpSupport.TransformPoint(_supportPoint).y;
            float height = (hips.position.y - groundY) / animator.transform.lossyScale.y;
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.97f, .3f, height));
            var rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normal), weight);
            Vector3 pivot = transform.position;
            pivot.y = groundY;
            hips.SetPositionAndRotation(pivot + rotation * (hips.position - pivot), rotation * hips.rotation);
        }

        // Let each limb clear the surface underneath it while rolling onto hands or feet.
        // Rotate about the shoulder or hip, keeping the limb lengths and the elbow/knee bend.
        void ClearFloor(HumanBodyBones joint, HumanBodyBones end, float clearance)
        {
            Transform root = animator.GetBoneTransform(joint);
            Transform tip = animator.GetBoneTransform(end);
            if (!root || !tip) return;
            Vector3 offset = tip.position - root.position;
            float reach = offset.magnitude;
            clearance *= animator.transform.lossyScale.y;
            float margin = _controller.stepOffset + .2f;
            if (reach < .01f || !TryFindWalkableGround(tip.position + Vector3.up * margin, margin + clearance, out var hit))
                return;
            Vector3 up = hit.normal;
            float current = Vector3.Dot(offset, up);
            float target = Vector3.Dot(hit.point - root.position, up) + clearance;
            if (current >= target) return;
            Vector3 axis = Vector3.Cross(offset, up);
            if (axis.sqrMagnitude < .001f) return;
            float angle = Mathf.Asin(Mathf.Clamp(target / reach, -1f, 1f)) - Mathf.Asin(Mathf.Clamp(current / reach, -1f, 1f));
            root.rotation = Quaternion.AngleAxis(Mathf.Min(55f, angle * Mathf.Rad2Deg), axis) * root.rotation;
        }

        void ClearRisingLimbs()
        {
            foreach (var probe in PlayerRagdollBody.GroundProbeBones)
                if (probe.pivot != HumanBodyBones.LastBone)
                    ClearFloor(probe.pivot, probe.bone, probe.clearance);
        }

        // A pelvis can rest closer to a riser than the standing capsule fits. Seat
        // the clip clear of the edge before blending from the captured world pose.
        Vector3 ClearRiser(Vector3 position, RaycastHit support)
        {
            if (support.normal.y < .999f) return position;
            float radius = _controller.radius;
            Vector3 origin = position + _controller.center + Vector3.up * (radius - _controller.height * .5f);
            float rise = _controller.stepOffset;
            int count = Physics.SphereCastNonAlloc(origin + Vector3.up * rise, radius, Vector3.down,
                StandHits, rise, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Vector3 push = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                var hit = StandHits[i];
                float height = hit.point.y - support.point.y;
                if (hit.distance <= 0f || height <= .01f || height > rise || hit.rigidbody ||
                    hit.collider.GetComponentInParent<PlayerRagdoll>() != null) continue;
                Vector3 away = Vector3.ProjectOnPlane(origin - hit.point, Vector3.up);
                float gap = radius + _controller.skinWidth - away.magnitude;
                if (away.sqrMagnitude > .0001f && gap > push.magnitude)
                    push = away.normalized * gap;
            }
            if (push == Vector3.zero || !TryFindWalkableGround(position + push, _controller.height, out var floor) ||
                Mathf.Abs(floor.point.y - support.point.y) > .01f)
                return position;
            return position + push;
        }

        void SetPosition(Vector3 position)
        {
            bool wasEnabled = _controller != null && _controller.enabled;
            if (wasEnabled)
                _controller.enabled = false;

            transform.position = position;

            if (wasEnabled)
                _controller.enabled = true;
        }

        bool TryGetRecoverySupport(out RaycastHit support)
        {
            // A lying torso can be propped up by an elbow or thigh. Require a floor
            // under the pelvis and a supporting surface at the body before handing off to animation.
            if (!TryFindWalkableGround(ragdollBody.Hips.worldCenterOfMass, _controller.height * 0.22f, out support))
                return false;

            Vector3 floorVelocity = support.rigidbody != null ? support.rigidbody.GetPointVelocity(support.point) : Vector3.zero;
            if (Mathf.Abs(Vector3.Dot(ragdollBody.Hips.linearVelocity - floorVelocity, support.normal)) > 1f)
                return false;

            foreach (Collider part in ragdollBody.PartColliders)
            {
                if (part == null || !part.enabled)
                    continue;
                Bounds bounds = part.bounds;
                if (TryFindWalkableGround(bounds.center, bounds.extents.y + recoveryGroundClearance, out _))
                    return true;
            }
            return false;
        }

        // Keep the shared collision body independent of genes. Correct the displayed skull and muzzle
        // against the local support normal even when the head lies on another step than the hips.
        internal float HeadLift(CreatureForm form, float size)
        {
            if (!_isRagdolled && !IsGettingUp) return 0f;
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head == null) return 0f;
            Vector3 center = head.TransformPoint(form.headCenter * size);
            float scale = size * head.lossyScale.y;
            // Most frames have no contact, or one continuous floor under the head.
            int overlaps = Physics.OverlapBoxNonAlloc(center, form.headHalfSize * scale, HeadContacts,
                head.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Collider surface = null;
            bool multiple = overlaps == HeadContacts.Length;
            for (int i = 0; i < overlaps; i++)
            {
                var other = HeadContacts[i];
                if (other.GetComponentInParent<PlayerRagdoll>() != null) continue;
                if (surface != null) { multiple = true; break; }
                surface = other;
            }
            if (!multiple && surface == null) return 0f;
            float margin = _controller.stepOffset + form.headHalfSize.magnitude * scale;
            if (!multiple && surface is BoxCollider &&
                surface.Raycast(new Ray(center + Vector3.up * margin, Vector3.down), out var plane, 2f * margin)
                && plane.normal.y >= Mathf.Cos(_controller.slopeLimit * Mathf.Deg2Rad))
            {
                float extent = form.HeadExtent(head.InverseTransformDirection(plane.normal)) * scale;
                return Mathf.Max(0f, (extent - Vector3.Dot(center - plane.point, plane.normal)) / plane.normal.y);
            }

            // The muzzle can span two treads. Sweep the rounded corners down to
            // the local floor instead of changing floors when the centre crosses an edge.
            float rounding = Mathf.Min(form.headRounding, Mathf.Min(form.headHalfSize.x,
                Mathf.Min(form.headHalfSize.y, form.headHalfSize.z)));
            Vector3 inset = (form.headHalfSize - rounding * Vector3.one) * scale;
            float radius = rounding * scale;
            float lift = 0f;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 local = new Vector3((corner & 1) == 0 ? inset.x : -inset.x,
                    (corner & 2) == 0 ? inset.y : -inset.y, (corner & 4) == 0 ? inset.z : -inset.z);
                Vector3 origin = center + head.rotation * local + Vector3.up * margin;
                int count = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, StandHits,
                    margin, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    var hit = StandHits[i];
                    if (hit.distance <= 0f || hit.normal.y < .1f || hit.collider.GetComponentInParent<PlayerRagdoll>() != null)
                        continue;
                    lift = Mathf.Max(lift, margin - hit.distance);
                }
            }
            return lift;
        }

        bool TryGetGroundY(Vector3 from, out float groundY)
        {
            if (_getUpSupport != null)
            {
                groundY = _getUpSupport.TransformPoint(_supportPoint).y;
                return true;
            }

            float castHeight = Mathf.Max(_controller != null ? _controller.height : 2f, 2f);
            Vector3 origin = from + Vector3.up * castHeight;

            bool found = TryFindWalkableGround(origin, castHeight * 2f, out RaycastHit hit);
            groundY = found ? hit.point.y : from.y;
            return found;
        }

        bool TryFindWalkableGround(Vector3 origin, float distance, out RaycastHit support)
        {
            support = default;
            float minNormalY = Mathf.Cos(_controller.slopeLimit * Mathf.Deg2Rad);
            int hitCount = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                StandHits,
                distance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            float bestDistance = float.MaxValue;
            bool found = false;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = StandHits[i];
                if (hit.collider == null)
                    continue;
                if (hit.normal.y < minNormalY || hit.collider.GetComponentInParent<PlayerRagdoll>() != null)
                    continue;
                if (hit.distance >= bestDistance)
                    continue;

                bestDistance = hit.distance;
                support = hit;
                found = true;
            }

            return found;
        }

        void RestoreCameraTargetLocal()
        {
            if (cameraTarget == null)
                return;

            cameraTarget.localPosition = _cameraTargetLocalPosition;
            cameraTarget.localRotation = Quaternion.identity;
        }

        Vector3 FindStandingPosition(Vector3 from)
        {
            if (!TryGetGroundY(from, out float groundY))
                return from;

            float bottomOffset = _controller.center.y - _controller.height * 0.5f;
            from.y = groundY - bottomOffset + _controller.skinWidth;
            return from;
        }

        void ForceReleaseInteractions()
        {
            if (_grab != null)
                _grab.ForceRelease();
        }

        Vector3 GetFlatForward()
        {
            Transform source = bodyVisual != null ? bodyVisual : transform;
            Vector3 forward = source.forward;
            forward.y = 0f;
            return forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
        }
    }
}
