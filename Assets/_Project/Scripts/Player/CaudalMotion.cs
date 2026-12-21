using UnityEngine;

namespace SporeSlop.Player
{
    // Visual chain only. Sample the pelvis after gait and partial ragdoll have moved it.
    [DefaultExecutionOrder(500)]
    public sealed class CaudalMotion : MonoBehaviour
    {
        public Transform[] joints;
        [SerializeField, Range(0f, 16f)] float sway = 7f;
        [SerializeField, Range(0f, 15f)] float drag = 8f;
        Quaternion[] _rest;
        Vector3 _last;
        Vector2 _bend;
        float _phase;

        void OnEnable()
        {
            _rest ??= System.Array.ConvertAll(joints, joint => joint.localRotation);
            _last = transform.position;
            _bend = Vector2.zero;
            _phase = 0;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            Vector3 delta = transform.position - _last;
            _last = transform.position;
            Vector3 speed = delta.sqrMagnitude > 1f ? Vector3.zero : transform.InverseTransformDirection(delta / dt);
            float run = Mathf.Clamp01(speed.magnitude / 6f);
            var target = Vector2.ClampMagnitude(new Vector2(speed.x, speed.y) * 0.33f, 1f);
            _bend = Vector2.Lerp(_bend, target, 1f - Mathf.Exp(-8f * dt));
            _phase = Mathf.Repeat(_phase + dt * (2f + run * 7f), Mathf.PI * 2f);
            for (int i = 0; i < joints.Length; i++)
            {
                float wave = Mathf.Sin(_phase - i * 0.85f) * sway * (0.45f + run);
                joints[i].localRotation = _rest[i] * Quaternion.Euler(-_bend.y * drag, 0, wave + _bend.x * drag);
            }
        }

        void OnDisable()
        {
            for (int i = 0; i < joints.Length; i++)
                joints[i].localRotation = _rest[i];
        }
    }
}
