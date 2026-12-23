using UnityEngine;

namespace SporeSlop.Player
{
    // Local, position-based ragdoll. The pelvis follows the controller. Each joint carries
    // a moving endpoint with a fixed bone length and a cone around the animated direction.
    internal sealed class PartialRagdoll
    {
        sealed class Link
        {
            readonly Transform _joint, _tip;
            readonly float _stiffness, _drag, _limit;
            Vector3 _point, _velocity, _pivot, _axis;
            bool _initialized;

            public Link(Animator rig, HumanBodyBones joint, HumanBodyBones tip, float frequency, float degrees)
            {
                _joint = rig.GetBoneTransform(joint);
                _tip = rig.GetBoneTransform(tip);
                _stiffness = frequency * frequency;
                _drag = 1.3f * frequency;
                _limit = degrees * Mathf.Deg2Rad;
            }

            public void Reset() => _initialized = false;

            public void Solve(Vector3 rootVelocity, float dt, float weight, RaycastHit[] hits)
            {
                if (_joint == null || _tip == null || weight <= 0f)
                {
                    Reset();
                    return;
                }

                Vector3 pivot = _joint.position;
                Vector3 target = _tip.position - pivot;
                float length = target.magnitude;
                if (length < 0.001f)
                    return;
                _axis = target / length;
                if (!_initialized)
                {
                    _point = _tip.position;
                    _pivot = pivot;
                    _velocity = rootVelocity;
                    _initialized = true;
                    return;
                }

                // Interpolate the moving attachment, including its parent's correction.
                int count = Mathf.CeilToInt(dt * 120f);
                float h = dt / count;
                for (int i = 1; i <= count; i++)
                {
                    Vector3 pin = Vector3.Lerp(_pivot, pivot, (float)i / count);
                    Vector3 force = Physics.gravity + (pin + target - _point) * _stiffness;
                    _velocity += (force - (_velocity - rootVelocity) * _drag) * h;
                    Vector3 next = _point + _velocity * h;
                    Vector3 direction = Vector3.RotateTowards(_axis, (next - pin).normalized, _limit, 0f);
                    next = pin + direction * length;
                    _velocity = Vector3.ClampMagnitude((next - _point) / h, 18f);
                    _point = next;
                }
                _pivot = pivot;

                Vector3 swing = Vector3.Slerp(_axis, (_point - pivot).normalized, weight);
                if (hits != null)
                {
                    Vector3 clear = Deflect(swing, length, hits);
                    if (clear != swing)
                    {
                        swing = Vector3.RotateTowards(_axis, clear, _limit, 0f);
                        _point = pivot + swing * length;
                    }
                }
                _joint.rotation = Quaternion.FromToRotation(_axis, swing) * _joint.rotation;
            }

            // An elbow close to a wall may have too little room to clear the wrist
            // within its cone. Rotate the whole arm at the shoulder for the remainder.
            public void ClearWrist(Link forearm, RaycastHit[] hits)
            {
                if (!_initialized || !forearm._initialized)
                    return;
                Vector3 reach = forearm._tip.position - _pivot;
                float length = reach.magnitude;
                if (length < 0.001f)
                    return;
                Vector3 direction = reach / length;
                Vector3 clear = Deflect(direction, length, hits);
                if (clear == direction)
                    return;
                Vector3 arm = (_tip.position - _pivot).normalized;
                var correction = Quaternion.FromToRotation(direction, clear);
                var goal = Vector3.RotateTowards(_axis, correction * arm, _limit, 0f);
                _joint.rotation = Quaternion.FromToRotation(arm, goal) * _joint.rotation;
                _point = _tip.position;
                forearm._pivot = forearm._joint.position;
                forearm._point = forearm._tip.position;
            }

            // Slide a free limb along static scenery. No forces are applied to players or props.
            Vector3 Deflect(Vector3 swing, float length, RaycastHit[] hits)
            {
                int count = Physics.SphereCastNonAlloc(_pivot, 0.055f, swing, hits, length,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float nearest = length;
                Vector3 normal = Vector3.zero;
                for (int i = 0; i < count; i++)
                {
                    var hit = hits[i];
                    if (hit.distance >= nearest || hit.distance <= 0f || hit.rigidbody != null ||
                        hit.collider is CharacterController)
                        continue;
                    nearest = hit.distance;
                    normal = hit.normal;
                }
                if (nearest >= length)
                    return swing;
                Vector3 tangent = Vector3.ProjectOnPlane(swing, normal).normalized;
                float into = Vector3.Dot(swing, normal) * nearest / length;
                if (tangent.sqrMagnitude < 0.001f || into >= 0f)
                    return swing;
                Vector3 clear = tangent * Mathf.Sqrt(Mathf.Max(0f, 1f - into * into)) + normal * into;
                _velocity -= normal * Mathf.Min(0f, Vector3.Dot(_velocity, normal));
                return clear;
            }
        }

        readonly Link _spine, _neck;
        readonly Link _leftArm, _leftForearm, _rightArm, _rightForearm;
        readonly Link _leftShin, _rightShin;
        readonly RaycastHit[] _hits = new RaycastHit[8];
        float _weight, _legs;
        Vector3 _previous;
        bool _tracking;

        public PartialRagdoll(Animator rig)
        {
            // Natural angular frequency (rad/s) and allowed swing (degrees).
            _spine = new Link(rig, HumanBodyBones.Spine, HumanBodyBones.Neck, 14f, 31f);
            _neck = new Link(rig, HumanBodyBones.Neck, HumanBodyBones.Head, 23f, 17f);
            _leftArm = new Link(rig, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, 12f, 57f);
            _leftForearm = new Link(rig, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 9f, 43f);
            _rightArm = new Link(rig, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, 12f, 57f);
            _rightForearm = new Link(rig, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 9f, 43f);
            _leftShin = new Link(rig, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 11f, 32f);
            _rightShin = new Link(rig, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 11f, 32f);
        }

        public void Reset()
        {
            _tracking = false;
            _weight = _legs = 0f;
            _spine.Reset();
            _neck.Reset();
            _leftArm.Reset();
            _leftForearm.Reset();
            _rightArm.Reset();
            _rightForearm.Reset();
            _leftShin.Reset();
            _rightShin.Reset();
        }

        public void Simulate(Vector3 root, float drive, bool airborne, float strength, float dt, float handSupport)
        {
            Vector3 travel = root - _previous;
            _previous = root;
            if (!_tracking || dt <= 0f || dt > 0.1f || travel.sqrMagnitude > 1.5f * 1.5f)
            {
                Reset();
                _tracking = true;
                return;
            }

            _weight = Mathf.MoveTowards(_weight, drive, dt * (drive > _weight ? 7f : 3.8f));
            _legs = airborne ? Mathf.MoveTowards(_legs, _weight, dt * 5f) : 0f;
            Vector3 velocity = Vector3.ClampMagnitude(travel / dt, 14f);
            float upper = _weight * strength;
            float lower = _legs * strength;
            var contacts = upper > 0.2f ? _hits : null;
            // A planted palm closes the chain from shoulder to floor. Keep the
            // supporting side on its IK targets while the free arm can still swing.
            _spine.Solve(velocity, dt, upper * (1f - handSupport), null);
            _neck.Solve(velocity, dt, upper, null);
            _leftArm.Solve(velocity, dt, upper, contacts);
            _leftForearm.Solve(velocity, dt, upper, contacts);
            float freeArm = upper * (1f - handSupport);
            _rightArm.Solve(velocity, dt, freeArm, contacts);
            _rightForearm.Solve(velocity, dt, freeArm, contacts);
            if (contacts != null)
            {
                _leftArm.ClearWrist(_leftForearm, contacts);
                if (freeArm > .2f)
                    _rightArm.ClearWrist(_rightForearm, contacts);
            }
            _leftShin.Solve(velocity, dt, lower, lower > 0.2f ? _hits : null);
            _rightShin.Solve(velocity, dt, lower, lower > 0.2f ? _hits : null);
        }
    }
}
