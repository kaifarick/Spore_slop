using UnityEngine;

namespace SporeSlop.Player
{
    // Sample once in the base IK pass. Both wrists and the visible prop use this pose.
    [System.Serializable]
    sealed class CarryPose
    {
        [SerializeField, Min(0.05f)] float reachSeconds = 0.16f;
        [SerializeField, Min(0.05f)] float liftSeconds = 0.25f;
        [SerializeField, Range(0f, 0.45f)] float squatDepth = 0.375f;
        [SerializeField, Range(0f, 0.12f)] float carrySway = 0.055f;

        Transform _anchor;
        Vector3 _start, _localStart, _release;
        Quaternion _startRotation, _handFrame;
        float _time, _load, _low, _sway, _lag, _bounce;
        float _reach, _lift, _settle, _push;
        bool _carrying, _throwing;

        public Vector3 Center { get; private set; }
        public Quaternion Rotation { get; private set; }
        public float ThrowWeight => _throwing ? 1f - Ease(Time.time - _time, 0.14f, 0.35f) : 0f;
        public bool Active => _carrying || ThrowWeight > 0f;
        public float Reach => Active ? _reach * (1f - _push) : 0f;
        public int SampleFrame { get; private set; } = -1;

        static float Ease(float time, float start, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));

        public void Take(Transform anchor, Vector3 start, Quaternion rotation, float mass, bool settled)
        {
            _anchor = anchor;
            _carrying = true;
            _throwing = false;
            _time = Time.time - (settled ? reachSeconds + liftSeconds + 1f : 0f);
            _start = Center = start;
            _localStart = anchor.InverseTransformPoint(start);
            _startRotation = Rotation = rotation;
            _handFrame = anchor.rotation;
            _load = Mathf.Clamp01(Mathf.Sqrt(mass) * 0.55f);
            _low = Mathf.InverseLerp(0.32f, 1.04f, anchor.position.y - start.y);
            _sway = _lag = _bounce = _reach = _settle = _push = 0f;
            _lift = settled ? 1f : 0f;
        }

        public void Release(bool thrown)
        {
            _throwing = thrown && _carrying && _anchor != null;
            if (_throwing)
                _release = _anchor.InverseTransformPoint(Center);
            _carrying = false;
            _push = 0f;
            _time = Time.time;
        }

        public void Sample(Animator rig, float turnRate, float acceleration, bool grounded)
        {
            float t = Time.time - _time;
            if (!_carrying)
            {
                if (ThrowWeight > 0f)
                {
                    _push = Ease(t, 0f, 0.11f);
                    Vector3 push = new Vector3(0f, -0.015f, 0.34f);
                    Center = _anchor.TransformPoint(Vector3.Lerp(_release, push, _push));
                    _handFrame = _anchor.rotation;
                }
                return;
            }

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
            _lift = Ease(t, contact, end);
            _reach = _low * Ease(t, 0f, reachSeconds) * (1f - Ease(t, contact, end + 0.025f));
            _settle = Ease(t, end - 0.055f, end + 0.025f) * (1f - Ease(t, end + 0.025f, end + 0.21f));
            float heave = Mathf.Sin(_lift * Mathf.PI);
            float breath = Mathf.Sin(3.2f * t) * 0.012f;
            float height = -0.17f - 0.1f * _load + (size - 1f) * 0.86f + breath;
            height += 0.06f * heave - (0.045f + 0.045f * _load) * _settle - 0.06f * _bounce;
            float forward = 0.08f * (size - 1f) - 0.055f * _lag + 0.05f * heave + 0.035f * _bounce;
            Vector3 rest = _anchor.TransformPoint(_sway * carrySway, height, forward);
            // Let the player take a step toward the prop, then pull it along before passing it.
            Vector3 from = _anchor.TransformPoint(_localStart);
            from += Vector3.ClampMagnitude(_start - from, 0.16f) * (1f - _lift);
            Center = Vector3.Lerp(from, rest, _lift);
            // Approach from the creature's left and right even if the prop landed on its side.
            _handFrame = _anchor.rotation * Quaternion.Euler(6f * _lag - 5f * heave, 0f, -7f * _sway);
            Rotation = Quaternion.Slerp(_startRotation, _handFrame, _lift);
        }

        public void ApplyBody(Animator rig)
        {
            float push = ThrowWeight * _push;
            float brace = (1f - _push) * _lift * _load;
            float reach = Reach;
            float settle = _settle * (1f - _push);
            float down = squatDepth * reach + 0.055f * brace + 0.069f * settle + 0.045f * push;
            float back = -0.02f * reach + 0.025f * brace - 0.11f * push;
            var root = rig.transform;
            rig.bodyPosition -= root.TransformVector(new Vector3(0.038f * _sway * brace, down, back));
            float pitch = 55f * reach + 7f * settle + 23f * push;
            rig.bodyRotation = Quaternion.AngleAxis(pitch, root.right) *
                Quaternion.AngleAxis(5f * _sway * brace, root.forward) * rig.bodyRotation;
        }

        public Vector3 Wrist(float side)
        {
            float reach = Reach;
            float spread = 0.335f + 0.095f * reach * (1f - reach) + 0.095f * _push * ThrowWeight;
            Vector3 grip = new Vector3(side * spread, -0.06f + 0.18f * reach, -0.13f);
            return Center + _handFrame * grip;
        }
    }
}
