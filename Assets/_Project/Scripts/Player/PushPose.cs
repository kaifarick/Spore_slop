using SporeSlop.NetworkPlay;
using UnityEngine;

namespace SporeSlop.Player
{
    // A palm follows the surface facing the player, never a rotating point on the mesh.
    internal struct PushPose
    {
        float _phase, _strain, _guard;
        float _catch, _elapsed;
        Vector3 _center, _outward;
        float _radius;
        public float Weight { get; private set; }

        public void Catch(float strength)
        {
            _elapsed = 0f;
            _catch = strength;
        }

        public void Sample(RollingStone stone, Transform rig, float speed, bool guarding)
        {
            bool pressing = stone != null;
            _elapsed += Time.deltaTime;
            if (pressing)
            {
                _center = stone.transform.position;
                _radius = stone.Radius;
                _outward = Vector3.ProjectOnPlane(rig.position - _center, Vector3.up).normalized;
            }
            _guard = Mathf.MoveTowards(_guard, guarding ? 1f : 0f, Time.deltaTime * 9f);
            Weight = Mathf.MoveTowards(Weight, pressing ? 1f : 0f, Time.deltaTime * (guarding ? 13f : pressing ? 6f : 5f));
            _strain = Mathf.Lerp(_strain, 1f - Mathf.InverseLerp(.2f, 2.5f, speed), 1f - Mathf.Exp(-8f * Time.deltaTime));
            _phase += Time.deltaTime * (6.8f + 1.4f * speed);
        }

        public Vector3 Step(Transform rig, float side)
        {
            if (Weight <= 0f) return Vector3.zero;
            float lift = Mathf.Max(0f, side * Mathf.Sin(_phase));
            var step = _strain * (Vector3.up * (.052f * lift * lift) - rig.forward * (.065f + side * .09f * Mathf.Cos(_phase)));
            var plant = rig.right * (side * .035f) - rig.forward * (.08f + side * .145f);
            return Weight * (rig.right * (.065f * side) + Vector3.Lerp(step, plant, _guard));
        }

        public void Apply(Animator animator)
        {
            var rig = animator.transform;
            float thrust = Mathf.Sin(2f * _phase - .5f) * (1f - .72f * _guard);
            float roll = Mathf.Lerp(Mathf.Sin(_phase), -.55f, _guard);
            float give = _catch * Mathf.Sin(Mathf.PI * Mathf.Clamp01(_elapsed / .35f));
            // When the stone is uphill the widest part is level with the face.
            float uphill = Mathf.InverseLerp(.93f, 1.4f, _center.y - rig.position.y);
            animator.bodyPosition += Weight * (Vector3.down * (.07f + _strain * .04f + .016f * thrust + .05f * _guard + .06f * give)
                - rig.forward * (.095f - .023f * thrust + .045f * give + .045f * uphill) + rig.right * (.025f * roll));
            animator.bodyRotation = Quaternion.AngleAxis(Weight * (13f + _strain * 5f + 2.8f * thrust - 5f * _guard - 4f * uphill), rig.right)
                * Quaternion.AngleAxis(Weight * roll * 3f, rig.forward) * animator.bodyRotation;
            animator.SetLookAtWeight(Weight * .68f, 0f, .8f, 0f, .6f);
            animator.SetLookAtPosition(_center + Vector3.up * .32f);
            Press(animator, AvatarIKGoal.LeftHand, -1f);
            Press(animator, AvatarIKGoal.RightHand, 1f);
        }

        void Press(Animator animator, AvatarIKGoal hand, float side)
        {
            var right = Vector3.Cross(_outward, Vector3.up);
            float chest = animator.transform.position.y + .09f - _center.y;
            var offset = right * (.305f * side) + Vector3.up * (Mathf.Clamp(chest, -.18f, .52f) + side * .045f);
            float radius = _radius + .055f;
            Vector3 palm = _center + offset + _outward * Mathf.Sqrt(Mathf.Max(0f, radius * radius - offset.sqrMagnitude));
            animator.SetIKPositionWeight(hand, Mathf.SmoothStep(0f, 1f, Weight));
            animator.SetIKPosition(hand, palm);
        }
    }
}
