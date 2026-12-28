using UnityEngine;

namespace SporeSlop.Player
{
    public enum LedgePhase : byte { Free, Teetering, Slipping, Hanging, Climbing, Helping, Bracing, Straining }
    public enum RescueOffer : byte { None, Pull, Brace }

    /// <summary>One ledge attempt, advanced by the authoritative PlayerMovement.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerGrab))]
    public sealed class LedgeRescue : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float reactionTime = 0.32f;
        [SerializeField, Min(0.5f)] float gripSeconds = 2.5f;
        [SerializeField, Range(0.7f, 2f)] float rescueReach = 1.55f;
        [SerializeField, Min(0.4f)] float pullDuration = 0.8f;
        [SerializeField, Min(0.5f)] float braceWindow = 1.15f;
        [SerializeField, Range(0.1f, 0.45f)] float braceHold = 0.32f;

        const float SlipDuration = 0.44f;
        const float ReachTime = 0.22f;
        PlayerMovement _movement;
        PlayerGrab _grab;
        CharacterController _body;
        LedgeRescue _partner;
        Vector3 _outward, _start, _hang, _stand, _reach;
        float _phaseStart;
        float _braced;

        public LedgePhase Phase { get; private set; }
        public RescueOffer Offer { get; internal set; }
        public bool IsHeavy { get; internal set; }
        internal bool NeedsBrace(LedgeRescue target) => target.IsHeavy && !IsHeavy;
        internal Vector3 Lip { get; set; }
        internal float Elapsed => Time.time - _phaseStart;
        internal float BraceProgress => Mathf.Clamp01((Elapsed - ReachTime) / braceWindow);
        internal float SlipProgress => Mathf.Clamp01(Elapsed / SlipDuration);
        internal float PullProgress => Phase == LedgePhase.Bracing
            ? 0.25f * Mathf.Clamp01(Elapsed / ReachTime)
            : Mathf.Clamp01(Elapsed / pullDuration);
        internal bool Busy => Phase != LedgePhase.Free && Phase != LedgePhase.Teetering;
        internal bool CanHelp => Phase == LedgePhase.Free && isActiveAndEnabled &&
            _movement.CanAssist && _grab.isActiveAndEnabled && _grab.Held == null && !_grab.Log;

        void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _grab = GetComponent<PlayerGrab>();
            _body = GetComponent<CharacterController>();
        }

        void OnDisable()
        {
            Offer = RescueOffer.None;
            Interrupt();
        }

        internal void SetPhase(LedgePhase phase)
        {
            if (Phase == phase)
                return;
            // Both hands are already in contact when the struggle turns into a lift.
            bool gripped = (Phase == LedgePhase.Bracing && phase == LedgePhase.Helping) ||
                (Phase == LedgePhase.Straining && phase == LedgePhase.Climbing);
            Phase = phase;
            _phaseStart = Time.time - (gripped ? 0.25f * pullDuration : 0f);
        }

        internal void Interrupt()
        {
            var other = _partner;
            _partner = null;
            SetPhase(LedgePhase.Free);
            if (other != null && other._partner == this)
            {
                other._partner = null;
                other.SetPhase(LedgePhase.Free);
            }
        }

        internal void OnBump(Vector3 edge, Vector3 push, LayerMask ground)
        {
            if (!isActiveAndEnabled || Phase != LedgePhase.Free || Vector3.Dot(edge, push) < 0.55f)
                return;

            // Confirm a solid vertical face below the lip and space for the hanging capsule.
            Vector3 feet = transform.position + _body.center - Vector3.up * (_body.height * 0.5f);
            if (!Physics.Raycast(feet + Vector3.up * 0.15f, Vector3.down, out var top, 0.42f, ground,
                    QueryTriggerInteraction.Ignore) || top.normal.y < 0.95f || top.rigidbody != null)
                return;
            Vector3 outside = top.point + edge * 0.85f - Vector3.up * 0.2f;
            if (!Physics.Raycast(outside, -edge, out var face, 0.85f, ground, QueryTriggerInteraction.Ignore)
                || Mathf.Abs(face.normal.y) > 0.15f || face.rigidbody != null || face.collider is CharacterController)
                return;
            _outward = Vector3.ProjectOnPlane(face.normal, Vector3.up).normalized;
            if (Vector3.Dot(_outward, push) < 0.55f)
                return;
            Lip = face.point + Vector3.up * 0.2f;
            float clearance = _body.radius + _body.skinWidth + 0.06f;
            _hang = Lip + _outward * clearance - Vector3.up * 0.53f;
            _stand = Lip - _outward * clearance + Vector3.up * (_body.height * 0.5f + _body.skinWidth);
            if (Physics.Raycast(_hang + Vector3.up * 0.65f, Vector3.down, 1.8f, ground, QueryTriggerInteraction.Ignore))
                return;
            SetPhase(LedgePhase.Teetering);
        }

        internal bool InReach(LedgeRescue target, Vector3 facing, out float distance)
        {
            Vector3 toward = target.Lip - transform.position;
            toward.y = 0f;
            distance = toward.magnitude;
            if (target.Phase != LedgePhase.Hanging || !target.isActiveAndEnabled || target.Elapsed >= target.gripSeconds ||
                distance > rescueReach || Vector3.Dot(facing, toward) < 0.3f * distance ||
                Vector3.Dot(toward, target._outward) <= 0f ||
                Mathf.Abs(transform.position.y - target._stand.y) > 0.4f)
                return false;
            Vector3 end = target.Lip + Vector3.up * 0.65f;
            return !Physics.Linecast(transform.position, end, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
        }

        internal void Help(LedgeRescue target)
        {
            _partner = target;
            target._partner = this;
            _start = transform.position;
            _outward = target._outward;
            Lip = target.Lip;
            _reach = Lip - _outward * (_body.radius + _body.skinWidth + 0.07f);
            _reach.y = _start.y;
            // Leave room for both capsules. Do not retreat off the far side of a narrow ledge.
            float gap = Vector3.Dot(target._stand - _start, _outward);
            float step = Mathf.Clamp(_body.radius + target._body.radius + _body.skinWidth +
                target._body.skinWidth + 0.08f - gap, 0.12f, 0.85f);
            _stand = _start - _outward * step;
            if (!Physics.Raycast(_stand, Vector3.down, out var floor, _body.height * 0.5f + 0.19f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.95f)
                _stand = _start;
            _braced = 0f;
            bool heavy = NeedsBrace(target);
            SetPhase(heavy ? LedgePhase.Bracing : LedgePhase.Helping);
            target.SetPhase(heavy ? LedgePhase.Straining : LedgePhase.Climbing);
        }

        void Brace(Vector3 input)
        {
            float time = Elapsed - ReachTime;
            float grip = Mathf.SmoothStep(0f, 1f, Elapsed / ReachTime);
            Vector3 position = Vector3.Lerp(_start, _reach, grip);
            if (time > 0f)
            {
                bool inland = Vector3.Dot(input, _outward) < -0.5f;
                float step = Mathf.Min(time, braceWindow) - Mathf.Max(0f, time - Time.deltaTime);
                _braced = inland ? _braced + Mathf.Max(0f, step) : 0f;
                // The soles skid toward the drop, then dig in as the player leans back.
                // Two short tugs with a moment of purchase between them.
                float slide = BraceProgress;
                float skid = 0.11f * Mathf.SmoothStep(0f, 1f, slide / 0.23f)
                    + 0.07f * Mathf.SmoothStep(0f, 1f, (slide - 0.42f) / 0.24f)
                    + 0.06f * Mathf.SmoothStep(0f, 1f, (slide - 0.8f) / 0.2f)
                    - 0.13f * Mathf.SmoothStep(0f, 1f, _braced / braceHold);
                position += _outward * skid;
            }
            _movement.Guide(position, _outward, true);
            if (_braced >= braceHold)
            {
                _reach = _start = transform.position;
                SetPhase(LedgePhase.Helping);
                _partner.SetPhase(LedgePhase.Climbing);
            }
            else if (time >= braceWindow)
            {
                // Release the pair together, leaving both capsules to gravity and collision.
                _partner._movement.LoseFooting(_outward * 1.05f);
                _movement.LoseFooting(_outward * 0.78f);
                Interrupt();
            }
        }

        internal bool Tick(Vector3 input, bool jumped)
        {
            if (Phase == LedgePhase.Free)
                return false;
            if (Phase == LedgePhase.Teetering)
            {
                Vector3 offset = transform.position - Lip;
                if (jumped || Vector3.Dot(input, _outward) < -0.3f ||
                    Vector3.ProjectOnPlane(offset, Vector3.up).sqrMagnitude > 0.85f * 0.85f)
                {
                    Interrupt();
                    return false;
                }
                if (Elapsed < reactionTime)
                    return false;
                _grab.ForceRelease();
                _start = transform.position;
                SetPhase(LedgePhase.Slipping);
            }

            switch (Phase)
            {
                case LedgePhase.Slipping:
                    float t = SlipProgress;
                    Vector3 over = new Vector3(_hang.x, _start.y, _hang.z);
                    Vector3 goal = Vector3.Lerp(_start, over, Mathf.SmoothStep(0f, 1f, t / 0.36f));
                    float drop = Mathf.Clamp01((t - 0.27f) / 0.73f);
                    goal.y = Mathf.Lerp(_start.y, _hang.y, drop * drop * (2.6f - 1.6f * drop));
                    _movement.Guide(goal, -_outward, false);
                    if (t >= 1f)
                    {
                        if (Vector3.Distance(transform.position, _hang) > 0.14f)
                            Interrupt();
                        else
                            SetPhase(LedgePhase.Hanging);
                    }
                    break;
                case LedgePhase.Hanging:
                    if (Elapsed >= gripSeconds)
                        Interrupt();
                    break;
                case LedgePhase.Bracing:
                    Brace(input);
                    break;
                case LedgePhase.Straining:
                    // The rescuer owns the deadline while both hands are locked.
                    break;
                case LedgePhase.Helping:
                    float pull = _partner.PullProgress;
                    Vector3 lean = Vector3.Lerp(_start, _reach, Mathf.SmoothStep(0f, 1f, pull / 0.26f));
                    float back = Mathf.SmoothStep(0f, 1f, (pull - 0.29f) / 0.55f);
                    _movement.Guide(Vector3.Lerp(lean, _stand, back), _outward, true);
                    break;
                case LedgePhase.Climbing:
                    float phase = PullProgress;
                    Vector3 raised = new Vector3(_hang.x, _stand.y + 0.08f, _hang.z);
                    Vector3 lift = Vector3.Lerp(_hang, raised, Mathf.SmoothStep(0f, 1f, (phase - 0.25f) / 0.42f));
                    _movement.Guide(Vector3.Lerp(lift, _stand, Mathf.SmoothStep(0f, 1f, (phase - 0.67f) / 0.33f)),
                        -_outward, false);
                    if (phase >= 1f)
                        Interrupt();
                    break;
            }
            return true;
        }
    }
}
