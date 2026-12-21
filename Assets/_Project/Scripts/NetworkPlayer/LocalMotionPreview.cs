using SporeSlop.Player;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One opening step for the owning guest. The capsule, reach and all decisions stay on the host.
    internal sealed class LocalMotionPreview
    {
        const float Step = 0.24f;
        const float Lift = 0.31f;
        const float Timeout = 0.38f;
        static readonly int Speed = Animator.StringToHash("Speed");

        readonly CharacterController _capsule;
        readonly Transform _root, _visual, _camera;
        readonly Vector3 _visualRest, _cameraRest;
        readonly Animator _animator;
        Vector3 _stepStart, _jumpStart, _direction;
        float _strideTime, _releaseTime, _jumpTime, _speedBefore;
        bool _stepping, _lifting, _moving, _changedGait;

        internal LocalMotionPreview(PlayerMovement player, Transform camera)
        {
            _root = player.transform;
            _capsule = player.GetComponent<CharacterController>();
            _visual = _root.Find("Visual");
            _animator = _visual.GetComponentInChildren<Animator>();
            _camera = camera;
            _visualRest = _visual.localPosition;
            _cameraRest = _camera.localPosition;
        }

        internal void Begin(Vector2 input, bool jump)
        {
            bool moving = input.sqrMagnitude >= 0.01f;
            bool start = moving && !_moving;
            if (_stepping && moving && Vector2.Dot(input, new Vector2(_direction.x, _direction.z)) <= 0f)
            {
                _stepping = false;
                if (!_lifting)
                    Apply(Vector3.zero);
            }
            _moving = moving;
            if ((!start && !jump) || !Supported(_root.position))
                return;

            if (start)
            {
                _direction = Vector3.ClampMagnitude(new Vector3(input.x, 0, input.y), 1f);
                _stepStart = _root.position;
                _stepping = true;
                _strideTime = _releaseTime = 0;
            }
            if (jump && !_lifting)
            {
                _jumpStart = _root.position;
                _lifting = true;
                _jumpTime = 0;
            }
        }

        internal void Tick()
        {
            if (!_stepping && !_lifting)
                return;

            // The input can arrive just after a long frame. It did not last that whole frame.
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            Vector3 offset = Vector3.zero;
            if (_stepping)
            {
                if (_moving)
                    _strideTime += dt;
                else
                    _releaseTime += dt;
                float distance = Vector3.Distance(_stepStart, _root.position);
                float blend = Weight(_strideTime, distance, 0.85f) * Mathf.SmoothStep(1, 0, _releaseTime / 0.14f);
                _stepping = blend > 0;
                float reach = Step * Mathf.SmoothStep(0, 1, _strideTime / 0.24f) * blend;
                if (_stepping && Clear(_direction, reach) && Supported(_root.position + _direction * reach))
                {
                    offset += _direction * reach;
                    // Let the first stride start before NetworkAnimator receives the host's speed.
                    _speedBefore = _animator.GetFloat(Speed);
                    float speed = Mathf.Min(_strideTime * 15f, PlayerAnimation.WalkThreshold) * blend * _direction.magnitude;
                    if (speed > _speedBefore)
                    {
                        _animator.SetFloat(Speed, speed);
                        _changedGait = true;
                    }
                }
                else
                    _stepping = false;
            }
            if (_lifting)
            {
                _jumpTime += dt;
                float rise = _root.position.y - _jumpStart.y;
                float blend = Weight(_jumpTime, rise, 0.87f);
                float height = Lift * (1f - Mathf.Exp(-_jumpTime / 0.09f)) * blend;
                Vector3 shift = _root.position - _jumpStart;
                _lifting = shift.sqrMagnitude < 16f && rise >= -0.1f && blend > 0 && Clear(Vector3.up, height);
                if (_lifting)
                    offset += Vector3.up * height;
            }
            Apply(offset);
        }

        // Replicated progress consumes the lead. A refused or lost request must also settle.
        static float Weight(float age, float progress, float end) =>
            Mathf.SmoothStep(1, 0, progress / end) * Mathf.SmoothStep(1, 0, (age - Timeout) / 0.2f);

        bool Supported(Vector3 position) =>
            Physics.Raycast(position, Vector3.down, out var hit, _capsule.height * 0.5f + 0.14f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.7f;

        bool Clear(Vector3 direction, float distance)
        {
            Vector3 end = Vector3.up * (_capsule.height * 0.5f - _capsule.radius);
            Vector3 center = _root.TransformPoint(_capsule.center);
            return !Physics.CapsuleCast(center + end, center - end, _capsule.radius, direction, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        void Apply(Vector3 worldOffset)
        {
            Vector3 local = _root.InverseTransformVector(worldOffset);
            _visual.localPosition = _visualRest + local;
            _camera.localPosition = _cameraRest + local;
        }

        // Only override for animation evaluation. Never leave a speculative value in the network animator.
        internal void RestoreGait()
        {
            if (_changedGait)
                _animator.SetFloat(Speed, _speedBefore);
            _changedGait = false;
        }

        internal void Reset()
        {
            _moving = _stepping = _lifting = false;
            RestoreGait();
            Apply(Vector3.zero);
        }
    }
}
