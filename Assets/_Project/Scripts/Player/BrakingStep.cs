using UnityEngine;

namespace SporeSlop.Player
{
    // One last stride, inferred from the same displayed speed and facing on owner and replicas.
    // The paw already ahead takes the load. Only the free paw steps around on a reversal.
    internal struct BrakingStep
    {
        float _entrySpeed, _entryYaw, _time, _side, _strength, _turn;
        Vector3 _plant;
        public float Weight { get; private set; }
        public float Lean { get; private set; }
        public float Nod { get; private set; }
        public float Shift => _side * Weight;
        public float Twist => _turn * Weight;

        public void Update(Transform root, float size, float speed, float acceleration, float yaw, float stride)
        {
            if (_strength == 0f)
            {
                if (acceleration > -7f)
                {
                    _entrySpeed = 0f;
                    return;
                }
                if (_entrySpeed == 0f)
                {
                    _entrySpeed = speed - acceleration * Time.deltaTime;
                    _entryYaw = yaw;
                }
                if (_entrySpeed < 2.6f || speed > 3.5f || speed > _entrySpeed - .65f)
                    return;

                _strength = Mathf.Lerp(.5f, 1f, Mathf.InverseLerp(2.6f, 6f, _entrySpeed));
                _side = stride >= 0f ? -1f : 1f;
                _plant = root.position + (root.right * (.155f * _side) + root.forward * (.27f + .09f * _strength)) * size;
            }

            _time += Time.deltaTime;
            if (_time >= .32f || speed >= 5f)
            {
                this = default;
                return;
            }

            float yawDelta = Mathf.DeltaAngle(_entryYaw, yaw);
            if (Mathf.Abs(yawDelta) > 65f && Mathf.Abs(_turn) < 1f)
                _turn = Mathf.Sign(yawDelta) * Mathf.Max(Mathf.Abs(_turn), Mathf.InverseLerp(65f, 135f, Mathf.Abs(yawDelta)));
            // Turn the shoulders first, then release the support into the outgoing stride.
            float ease = _strength * (1f - Mathf.InverseLerp(2.4f, 5f, speed));
            Weight = ease * Smooth(0f, .075f) * (1f - Smooth(.135f, .30f));
            Lean = ease * Smooth(.045f, .145f) * (1f - Smooth(.15f, .30f));
            Nod = ease * Smooth(.085f, .18f) * (1f - Smooth(.18f, .32f));
        }

        float Smooth(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, _time));

        public void PoseFoot(Transform root, float size, AvatarIKGoal foot, ref Vector3 position, ref Quaternion rotation)
        {
            if (Weight <= 0f)
                return;

            float side = foot == AvatarIKGoal.LeftFoot ? -1f : 1f;
            if (side == _side)
            {
                // Keep contact in world space while the root finishes braking. Limit reach
                // if the player immediately accelerates away or changes facing.
                Vector3 reach = Vector3.ProjectOnPlane(_plant - root.position, Vector3.up);
                Vector3 target = root.position + Vector3.ClampMagnitude(reach, .4f * size) + Vector3.up * (.09f * size);
                position = Vector3.Lerp(position, target, Weight * (1f - .8f * Mathf.Abs(_turn)));
                float release = Smooth(.165f, .22f) * (1f - Smooth(.22f, .30f));
                position.y += .065f * size * release * _strength * (1f - Mathf.Abs(_turn));
                rotation = Quaternion.Slerp(rotation, root.rotation, Weight);
                return;
            }

            float pivot = Mathf.Abs(_turn);
            float lift = Smooth(.04f, .135f) * (1f - Smooth(.135f, .21f));
            Vector3 step = root.right * (side * (.16f + .1f * pivot))
                         + root.forward * Mathf.Lerp(-.18f, .24f * pivot, Smooth(.065f, .225f))
                         + Vector3.up * (.09f + lift * (.07f + .115f * pivot));
            position = Vector3.Lerp(position, root.position + step * size, Weight);
            rotation = Quaternion.Slerp(rotation, root.rotation, Weight * (1f - lift));
        }
    }
}
