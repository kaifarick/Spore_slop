using UnityEngine;

namespace SporeSlop.Player
{
    // Corrections in the carry frame, in metres relative to the standard grip.
    [System.Serializable]
    internal struct GripOffsets
    {
        public Vector3 left, right;
    }

    // Sample once in the base IK pass. Both wrists and the visible prop use this pose.
    [System.Serializable]
    sealed class CarryPose
    {
        [SerializeField, Min(0.05f)] float reachSeconds = 0.16f;
        [SerializeField, Min(0.05f)] float liftSeconds = 0.25f;
        [SerializeField, Range(0f, 0.45f)] float squatDepth = 0.375f;
        [SerializeField, Range(0f, 0.12f)] float carrySway = 0.055f;

        Transform _anchor, _thrownVisual;
        public Transform FollowThrough => _throwing && Time.time - _time < .42f ? _thrownVisual : null;
        Vector3 _start, _localStart, _localCenter, _release, _approachOffset;
        Quaternion _startRotation, _localRotation, _localHands;
        float _time, _load, _low, _sway, _lag, _bounce;
        float _reach, _lift, _settle, _push, _drive, _releaseSide;
        bool _carrying, _throwing, _airborne;
        GripOffsets _grip, _targetGrip;
        float _targetLoad;

        // NGO interpolates the actor between Animator IK and LateUpdate.
        // Keep the solved pose in the hold frame so the mesh and both wrists
        // get the same translation and rotation, including on remote players.
        public Vector3 Center => _anchor ? _anchor.TransformPoint(_localCenter) : _start;
        public Quaternion Rotation => _anchor ? _anchor.rotation * _localRotation : _startRotation;
        public float ThrowWeight => _throwing ? 1f - Ease(Time.time - _time, .115f, .415f) : 0f;
        public bool Carrying => _carrying;
        public bool Active => _carrying || ThrowWeight > 0f;
        public bool AirGrip => _carrying && _airborne;
        public float Reach => Active ? _reach * (1f - _push) : 0f;
        public int SampleFrame { get; private set; } = -1;

        static float Ease(float time, float start, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));

        public void Refit(GripOffsets grip, float mass)
        {
            _targetGrip = grip;
            _targetLoad = Mathf.Clamp01(Mathf.Sqrt(mass) * .55f);
        }

        public void Take(Transform anchor, Vector3 start, Quaternion rotation, float mass, bool settled, GripOffsets grip,
            Vector3 approachOffset)
        {
            _anchor = anchor;
            _carrying = true;
            _throwing = false;
            _thrownVisual = null;
            _time = Time.time - (settled ? reachSeconds + liftSeconds + 1f : 0f);
            _airborne = false;
            _start = start;
            // A catch grant can beat the last interpolated flight samples to a client.
            // Bridge that short gap during the reach, never a teleport or a late join.
            _approachOffset = !settled && approachOffset.sqrMagnitude < 1.5f * 1.5f
                ? approachOffset : Vector3.zero;
            _localStart = _localCenter = anchor.InverseTransformPoint(start);
            _startRotation = rotation;
            _localRotation = Quaternion.Inverse(anchor.rotation) * rotation;
            _localHands = Quaternion.identity;
            Refit(grip, mass);
            _grip = grip;
            _load = _targetLoad;
            _low = Mathf.InverseLerp(0.32f, 1.04f, anchor.position.y - start.y);
            _sway = _lag = _bounce = _reach = _settle = _push = _drive = 0f;
            _lift = settled ? 1f : 0f;
        }

        public void Release(bool thrown, Transform visual = null)
        {
            _throwing = thrown && _carrying && _anchor != null;
            _thrownVisual = _throwing ? visual : null;
            if (_throwing)
                _release = _localCenter;
            _carrying = false;
            _push = _drive = 0f;
            _releaseSide = _sway > 0f ? 1f : -1f;
            _time = Time.time;
        }

        public void Sample(Animator rig, float turnRate, float acceleration, bool grounded)
        {
            float t = Time.time - _time;
            if (!_carrying)
            {
                if (ThrowWeight > 0f)
                {
                    // Release physics is immediate. The palms lead, then the shoulders and
                    // pelvis follow. A heavier load carries the body farther over the step.
                    _push = Ease(t, 0f, .085f);
                    _drive = Ease(t, .01f, .135f) * (1f - Ease(t, .15f, .405f)) * (.6f + .4f * _load);
                    Vector3 push = new Vector3(0f, -.015f, .34f);
                    _localCenter = Vector3.Lerp(_release, push, _push);
                    _localHands = Quaternion.identity;
                }
                return;
            }

            // The object can change shape while held. Keep the current lift
            // and sway, and close the palms on the new shape over a few frames.
            float fit = 1f - Mathf.Exp(-28f * Time.deltaTime);
            _load = Mathf.Lerp(_load, _targetLoad, fit);
            _grip.left = Vector3.Lerp(_grip.left, _targetGrip.left, fit);
            _grip.right = Vector3.Lerp(_grip.right, _targetGrip.right, fit);
            SampleFrame = Time.frameCount;
            float size = rig.transform.localScale.y;
            Vector3 feet = rig.GetIKPosition(AvatarIKGoal.LeftFoot) - rig.GetIKPosition(AvatarIKGoal.RightFoot);
            float stride = grounded ? Mathf.Clamp(Vector3.Dot(feet, _anchor.forward) / (0.85f * size), -1f, 1f) : 0f;
            float response = 1f - Mathf.Exp(-Time.deltaTime * Mathf.Lerp(17f, 10f, _load));
            _sway = Mathf.Lerp(_sway, stride * 0.55f - Mathf.Clamp(turnRate / 350f, -1f, 1f), response);
            _lag = Mathf.Lerp(_lag, Mathf.Clamp(acceleration / 18f, -1f, 1f), response);
            _bounce = Mathf.Lerp(_bounce, stride * stride, response);

            // Catch a high pass close to the chest. Let the fingers reach a low prop first.
            float contact = reachSeconds * _low;
            float end = contact + liftSeconds * Mathf.Lerp(0.46f, 1f, _low) * (0.8f + 0.4f * _load);
            // Even a grab on the last compression tick needs contact before
            // we leave the leaf. Advance only an unfinished low reach, once.
            _airborne = !grounded;
            float secure = contact + (end - contact) * .18f;
            if (_airborne && _low > 0f && t < secure)
            {
                _time = Time.time - secure;
                t = secure;
            }
            _lift = Ease(t, contact, end);
            _reach = _low * Ease(t, 0f, reachSeconds) * (1f - Ease(t, contact, end + 0.025f));
            _settle = Ease(t, end - 0.055f, end + 0.025f) * (1f - Ease(t, end + 0.025f, end + 0.21f));
            float heave = Mathf.Sin(_lift * Mathf.PI);
            float breath = Mathf.Sin(3.2f * t) * 0.012f;
            float height = -0.17f - 0.1f * _load + (size - 1f) * 0.86f + breath;
            height += 0.06f * heave - (0.045f + 0.045f * _load) * _settle - 0.06f * _bounce;
            float forward = 0.08f * (size - 1f) - 0.055f * _lag + 0.05f * heave + 0.035f * _bounce;
            Vector3 rest = new Vector3(_sway * carrySway, height, forward);
            // Let the player take a step toward the prop, then pull it along before passing it.
            Vector3 from = _localStart;
            // A takeoff carries the prop with the hands. Do not pin it to
            // the old floor height while the reaching pose is unfolding.
            Vector3 lag = _start - _anchor.TransformPoint(from);
            if (!grounded) lag.y = 0f;
            from += _anchor.InverseTransformVector(Vector3.ClampMagnitude(lag, 0.16f)) * (1f - _lift);
            if (grounded && t < reachSeconds && _approachOffset != Vector3.zero)
            {
                float remaining = Mathf.Clamp01(1f - (t + Time.deltaTime) / reachSeconds);
                from += _anchor.InverseTransformVector(_approachOffset) * (remaining * remaining);
            }
            _localCenter = Vector3.Lerp(from, rest, _lift);
            // Approach from the creature's left and right even if the prop landed on its side.
            _localHands = Quaternion.Euler(6f * _lag - 5f * heave, 0f, -7f * _sway);
            _localRotation = Quaternion.Slerp(Quaternion.Inverse(_anchor.rotation) * _startRotation, _localHands, _lift);
        }

        // Ground sway can move both shoulders after IK. Follow the common
        // motion of the two solved wrists once, before Grabbable.LateUpdate.
        // Sample rebuilds the next target independently of this correction.
        public void FollowPalms(Transform left, Transform right)
        {
            if (!_carrying || SampleFrame != Time.frameCount || (!_airborne && _lift < .95f)) return;
            Vector3 a = left.position - Wrist(-1f);
            Vector3 b = right.position - Wrist(1f);
            if (Vector3.Dot(a, b) <= 0f) return;
            Vector3 offset = Vector3.ClampMagnitude((a + b) * .5f, .10f);
            _localCenter += _anchor.InverseTransformVector(offset);
        }

        public void ApplyBody(Animator rig)
        {
            float brace = (1f - _push) * _lift * _load;
            float reach = Reach;
            float settle = _settle * (1f - _push);
            float down = squatDepth * reach + 0.055f * brace + 0.069f * settle + 0.07f * _drive;
            float back = -0.02f * reach + 0.025f * brace - .155f * _drive;
            var root = rig.transform;
            rig.bodyPosition -= root.TransformVector(new Vector3(0.038f * _sway * brace - .04f * _releaseSide * _drive, down, back));
            float pitch = 55f * reach + 7f * settle + 34f * _drive;
            rig.bodyRotation = Quaternion.AngleAxis(pitch, root.right) *
                Quaternion.AngleAxis(-10f * _releaseSide * _drive, root.up) *
                Quaternion.AngleAxis(5f * _sway * brace - 4f * _releaseSide * _drive, root.forward) * rig.bodyRotation;
        }

        public Vector3 Wrist(float side)
        {
            float reach = Reach;
            float spread = 0.335f + 0.095f * reach * (1f - reach) + 0.095f * _push * ThrowWeight;
            Vector3 grip = new Vector3(side * spread, -0.06f + 0.18f * reach, -0.13f);
            grip += (side < 0f ? _grip.left : _grip.right) * (1f - _push);
            if (_throwing)
            {
                // One paw opens and comes back first. Blend both into the live arm swing.
                float lead = side * _releaseSide;
                float recover = Ease(Time.time - _time, .135f + .035f * lead, .345f + .035f * lead);
                grip.y -= .35f * recover;
                grip.z += .06f * lead * _drive - .46f * recover;
            }
            return Center + _anchor.rotation * (_localHands * grip);
        }
    }
}
