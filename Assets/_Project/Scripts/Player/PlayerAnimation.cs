using UnityEngine;

namespace SporeSlop.Player
{
    /// <summary>
    /// One-way visual bridge: gameplay state → Animator parameters.
    /// Does not drive movement, grab, or ragdoll (Input → State → Visual).
    ///
    /// Locomotion: <c>Speed</c> follows measured travel in model metres per second.
    /// <c>CycleSpeed</c> adjusts cadence for the blended clip's stride.
    /// <c>IsHolding</c> signals the interaction immediately. UpperBody blends the arms.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    [DefaultExecutionOrder(100)]
    public class PlayerAnimation : MonoBehaviour
    {
        // Full walking stride, then leave some upright posture in the 4 m/s jog.
        public const float WalkThreshold = 1.7f;
        public const float RunThreshold = 5.5f;
        // Imported clips are 250, 31 and 19 frames at 30 Hz. Match the first
        // two cycle lengths in the tree and restore the original idle tempo at rest.
        public const float IdleTimeScale = 250f / 31f;
        const float RunToWalkDuration = 19f / 31f;
        [SerializeField] Animator animator;
        [SerializeField] float speedDampTime = 0.045f;
        [SerializeField] float cycleSpeedDampTime = 0.12f;
        [SerializeField, Min(0.01f)] float handBlendTime = 0.105f;

        [Header("Foot sync (in-place clips)")]
        [Tooltip("Approximate forward speed baked into the Walk clip (m/s). Mixamo walk is often ~1.3–2.")]
        [SerializeField] float walkClipSpeed = 1.7f;
        [Tooltip("Approximate forward speed baked into the Run clip (m/s). Mixamo run is often ~4–6.")]
        [SerializeField] float runClipSpeed = 4.03f;
        [SerializeField] float minCycleSpeed = 0.5f;
        [SerializeField] float maxCycleSpeed = 2.5f;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int CycleSpeedHash = Animator.StringToHash("CycleSpeed");
        static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        static readonly int IsHoldingHash = Animator.StringToHash("IsHolding");
        static readonly int IsRagdolledHash = Animator.StringToHash("IsRagdolled");
        static readonly int IsGettingUpHash = Animator.StringToHash("IsGettingUp");
        internal static readonly int ExertionHash = Animator.StringToHash("Exertion");

        PlayerMovement _movement;
        PlayerRagdoll _ragdoll;
        PlayerGrab _grab;
        int _upperBodyLayer = -1;

        void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _ragdoll = GetComponent<PlayerRagdoll>();
            _grab = GetComponent<PlayerGrab>();

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            if (animator != null)
                _upperBodyLayer = animator.GetLayerIndex("UpperBody");
        }

        void Update()
        {
            if (animator == null)
                return;

            bool ragdolled = _ragdoll != null && _ragdoll.IsRagdolled;
            bool gettingUpControl = _ragdoll != null && _ragdoll.IsGettingUp;
            bool gettingUpAnim = _ragdoll != null && _ragdoll.IsGettingUpForAnimator;

            if (ragdolled)
            {
                if (animator.enabled)
                    animator.enabled = false;
                return;
            }

            if (!animator.enabled)
                animator.enabled = true;

            bool armsRaised = _grab != null && (_grab.Held != null || _grab.ShowCatchPose);

            animator.SetBool(IsRagdolledHash, false);
            animator.SetBool(IsGettingUpHash, gettingUpAnim);
            animator.SetBool(IsGroundedHash, _movement.IsGrounded);
            animator.SetBool(IsHoldingHash, armsRaised);

            // NetworkAnimator shares only the visible effort band. Exact reserves stay owner-only.
            float spent = _movement.MaxStamina > 0f ? 1f - _movement.CurrentStamina / _movement.MaxStamina : 0f;
            float effort = Mathf.InverseLerp(0.04f, 0.87f, spent);
            animator.SetFloat(ExertionHash, Mathf.Round(effort * 8f) / 8f);

            if (_upperBodyLayer >= 0)
            {
                float current = animator.GetLayerWeight(_upperBodyLayer);
                float weight = Mathf.MoveTowards(current, armsRaised ? 1f : 0f, Time.deltaTime / handBlendTime);
                if (_grab != null)
                    weight = Mathf.Max(weight, _grab.Pose.ThrowWeight);
                animator.SetLayerWeight(_upperBodyLayer, gettingUpControl ? 0f : weight);
            }

            float stature = Mathf.Max(0.1f, animator.transform.localScale.y);
            float speed = gettingUpControl ? 0f : _movement.HorizontalSpeed / stature;
            animator.SetFloat(SpeedHash, speed, speedDampTime, Time.deltaTime);

            float gait = animator.GetFloat(SpeedHash);
            float cycleSpeed = ComputeCycleSpeed(gait);
            if (gait < 0.15f)
                animator.SetFloat(CycleSpeedHash, cycleSpeed, cycleSpeedDampTime, Time.deltaTime);
            else
                animator.SetFloat(CycleSpeedHash, cycleSpeed);
        }

        float ComputeCycleSpeed(float horizontalSpeed)
        {
            if (horizontalSpeed < 0.15f)
                return 1f / IdleTimeScale;

            float walk = Mathf.Max(0.05f, walkClipSpeed);
            float run = Mathf.Max(walk, runClipSpeed);
            // The tree blends distance per cycle and duration separately.
            float blend = Mathf.InverseLerp(WalkThreshold, RunThreshold, horizontalSpeed);
            float duration = Mathf.Lerp(1f, RunToWalkDuration, blend);
            float stride = Mathf.Lerp(walk, run * RunToWalkDuration, blend);
            float cadence = Mathf.Max(WalkThreshold, horizontalSpeed) * duration / stride;
            return Mathf.Clamp(cadence, minCycleSpeed, maxCycleSpeed);
        }
    }
}
