using UnityEngine;

namespace SporeSlop.Player
{
    // Layer zero blends the clip, the two-handed grip and the planted turn.
    internal struct LogCarryPose
    {
        Vector3 _tip, _outward, _last, _velocity;
        float _phase, _strain, _reach, _size;
        bool _tracking;
        public LogPivotStance Pivot;
        public float Weight { get; private set; }

        public void Sample(PlayerGrab grab, float speed, Animator animator, bool grounded)
        {
            var log = grab ? grab.Log : null;
            if (!log && Weight == 0f) return;
            Weight = Mathf.MoveTowards(Weight, log ? 1f : 0f, Time.deltaTime * (log ? 6f : 8f));
            if (Weight <= 0f)
            {
                this = default;
                return;
            }
            _size = animator.humanScale * animator.transform.localScale.y;
            if (!log)
            {
                _tracking = false;
                _velocity = Vector3.zero;
                Pivot.Advance(animator.transform, _size, _velocity, false);
                return;
            }
            Vector3 position = grab.transform.position;
            if (_tracking)
            {
                var velocity = Vector3.ProjectOnPlane(position - _last, Vector3.up) / Time.deltaTime;
                _velocity = Vector3.Lerp(_velocity, Vector3.ClampMagnitude(velocity, 3f),
                    1f - Mathf.Exp(-15f * Time.deltaTime));
            }
            _last = position;
            _tracking = true;
            Pivot.Advance(animator.transform, _size, _velocity, grounded && !log.Together);
            _tip = log.WristCenter(grab, out _outward);
            _reach = Mathf.InverseLerp(-.06f, -.77f, _tip.y - grab.transform.position.y);
            _strain = Mathf.MoveTowards(_strain, log.Together ? .35f : 1f, Time.deltaTime * 4f);
            _phase += Time.deltaTime * (2.1f + 2.4f * speed);
        }

        // The two-person carry still follows the walk clip. Blend that gait
        // back in as soon as the other player lifts the grounded end.
        public void Step(Transform rig, AvatarIKGoal foot, ref Vector3 position, ref Quaternion rotation)
        {
            if (Weight <= 0f) return;
            int paw = foot == AvatarIKGoal.LeftFoot ? -1 : 1;
            if (Pivot.Weight >= 1f || _velocity.sqrMagnitude < .01f)
            {
                Pivot.PoseFoot(rig, _size, paw, ref position, ref rotation);
                return;
            }
            float w = Weight * Mathf.Clamp01(_velocity.magnitude / .85f);
            float swing = Mathf.Clamp(Vector3.Dot(position - rig.position, rig.forward), -.33f, .33f);
            var toward = _velocity.normalized;
            float forward = Vector3.Dot(toward, rig.forward);
            float across = Vector3.Dot(toward, rig.right);
            float slide = across * Mathf.Clamp(swing * .65f, -.115f, .115f);
            position += w * (rig.forward * (swing * (forward - 1f))
                + rig.right * (slide + paw * Mathf.Abs(across) * .063f));
            rotation = Quaternion.AngleAxis(17f * across * w, Vector3.up) * rotation;
            Pivot.PoseFoot(rig, _size, paw, ref position, ref rotation);
        }

        public void Apply(Animator animator)
        {
            var rig = animator.transform;
            float w = Mathf.SmoothStep(0f, 1f, Weight);
            float sway = Mathf.Sin(_phase);
            float lift = Mathf.Cos(_phase * 2f);
            float effort = Pivot.Weight * Pivot.Direction;
            float support = Pivot.Weight * Pivot.Support;
            animator.bodyPosition += w * (Vector3.down * (.065f + .035f * _strain + .26f * _reach + .014f * lift)
                + rig.forward * (.058f + .048f * _reach + .015f * _strain) + rig.right * (.018f * sway + .03f * effort + .024f * support));
            animator.bodyRotation = Quaternion.AngleAxis(w * (11f + 28f * _reach - 2f * _strain + 1.6f * lift), rig.right)
                * Quaternion.AngleAxis(w * (2.5f * sway - 4.5f * effort + 2f * support), rig.forward)
                * Quaternion.AngleAxis(w * 8f * effort, Vector3.up) * animator.bodyRotation;
            animator.SetLookAtWeight(.65f * w, 0f, .8f, 0f, .5f);
            animator.SetLookAtPosition(_tip - _outward * (1f - _reach) + Vector3.up * (.3f - .22f * _reach) + rig.right * (.47f * effort));
            var right = Vector3.Cross(_outward, Vector3.up).normalized;
            var center = _tip - _outward * .025f - Vector3.up * .018f;
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, w);
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, w);
            animator.SetIKPosition(AvatarIKGoal.LeftHand, center - right * .265f);
            animator.SetIKPosition(AvatarIKGoal.RightHand, center + right * .265f);
        }
    }

    // One grounded end forces a side step. Keep the planted ankle in world
    // space while the other one catches up with the arc of the moving cut.
    internal struct LogPivotStance
    {
        const float HalfWidth = .234f;
        Vector3 _left, _right, _from;
        float _phase, _lead, _lift, _rest;
        int _swing, _lastPlant;
        public float Weight { get; private set; }
        public float Support => -_swing * _lift;
        public float Direction => _lead;
        public int Landed { get; private set; }

        public void Advance(Transform rig, float size, Vector3 velocity, bool solo)
        {
            Landed = 0;
            if (!solo && Weight == 0f) return;
            Vector3 right = rig.right;
            Vector3 spread = (right * HalfWidth - rig.forward * .042f) * size;
            Vector3 leftHome = rig.position - spread;
            Vector3 rightHome = rig.position + spread;
            float dt = Time.deltaTime;
            if (Weight == 0f || (_left - leftHome).sqrMagnitude > size * size ||
                (_right - rightHome).sqrMagnitude > size * size)
            {
                _left = leftHome;
                _right = rightHome;
                _swing = _lastPlant = 0;
                _phase = _lift = _lead = _rest = 0f;
            }
            Weight = Mathf.MoveTowards(Weight, solo ? 1f : 0f, dt * 7f);
            if (!solo) return;

            float lateral = Vector3.Dot(velocity, right) / size;
            _lead = Mathf.Lerp(_lead, Mathf.Clamp(lateral / 1.4f, -1f, 1f), 1f - Mathf.Exp(-10f * dt));
            if (_swing == 0)
            {
                // An off-centre pickup also brings the carrier closer to the cut.
                float leftError = Vector3.ProjectOnPlane(leftHome - _left, Vector3.up).magnitude / size;
                float rightError = Vector3.ProjectOnPlane(rightHome - _right, Vector3.up).magnitude / size;
                // The paw that just landed supports the next step. At low speed
                // wait for the free paw to need a step instead of tapping in place.
                float error = _lastPlant switch
                {
                    -1 => rightError,
                    1 => leftError,
                    _ => Mathf.Max(leftError, rightError)
                };
                if (error < .062f && Mathf.Abs(lateral) < .26f)
                {
                    _phase = 0f;
                    if (velocity.sqrMagnitude < .05f * .05f * size * size) _rest += dt;
                    return;
                }
                // A short hesitation or reversal is still part of the same turn.
                if (_lastPlant != 0 && _rest < .16f)
                    _swing = -_lastPlant;
                else if (Mathf.Abs(lateral) > .26f && Mathf.Abs(leftError - rightError) < .09f)
                    _swing = lateral > 0f ? 1 : -1;
                else _swing = leftError > rightError ? -1 : 1;
                _rest = 0f;
                _from = _swing < 0 ? _left : _right;
            }

            // Carry fractional progress between steps at low render rates.
            float rate = Mathf.Clamp(Mathf.Abs(lateral) / .25f, 4.3f, 6f);
            _phase += dt * rate;
            float t = Mathf.Min(1f, _phase);
            float arc = Mathf.Sin(Mathf.PI * t);
            _lift = arc * arc;
            // Aim ahead along the tangent. Leave space between the ankles
            // even when the owner changes direction during a step.
            float lead = Mathf.Clamp(lateral / rate, -.26f, .26f) * (1.5f - t);
            var home = _swing < 0 ? leftHome : rightHome;
            Vector3 landing = home + right * (lead * size);
            var planted = _swing < 0 ? _right : _left;
            float width = Vector3.Dot(landing - planted, right) * _swing;
            landing += right * (_swing * (Mathf.Clamp(width, .193f * size, .85f * size) - width));
            var foot = Vector3.Lerp(_from, landing, Mathf.SmoothStep(0f, 1f, t));
            if (_swing < 0) _left = foot;
            else _right = foot;
            if (_phase < 1f) return;
            _phase = Mathf.Min(_phase - 1f, .35f);
            _lastPlant = Landed = _swing;
            _swing = 0;
            _lift = 0f;
        }

        public void PoseFoot(Transform rig, float size, int side, ref Vector3 position, ref Quaternion rotation)
        {
            if (Weight <= 0f) return;
            float lift = _swing == side ? _lift : 0f;
            var target = side < 0 ? _left : _right;
            target.y = rig.position.y + size * (.073f + lift * .080f);
            target += rig.forward * (size * .054f * lift);
            position = Vector3.Lerp(position, target, Weight);
            var toe = Quaternion.Euler(9f * lift, side * 12f + _lead * 8f, 0f);
            rotation = Quaternion.Slerp(rotation, rig.rotation * toe, Weight);
        }
    }
}
