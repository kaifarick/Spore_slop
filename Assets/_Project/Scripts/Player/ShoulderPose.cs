using UnityEngine;

namespace SporeSlop.Player
{
    // One solver reads both post-IK skeletons in the same frame. NetworkTransform
    // interpolation differences must not pull hands away from their contact points.
    internal sealed class ShoulderPose
    {
        readonly struct Limb
        {
            readonly Transform _top, _mid;
            public readonly Transform End;

            public Limb(Animator a, HumanBodyBones top, HumanBodyBones middle, HumanBodyBones end)
            {
                _top = a.GetBoneTransform(top);
                _mid = a.GetBoneTransform(middle);
                End = a.GetBoneTransform(end);
            }

            public void Reach(Vector3 target, Vector3 hint, float weight)
            {
                Vector3 root = _top.position;
                Vector3 d = Vector3.Lerp(End.position, target, weight) - root;
                float a = Vector3.Distance(root, _mid.position), b = Vector3.Distance(_mid.position, End.position);
                float r = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + .001f, a + b - .001f);
                float along = (r*r + a*a - b*b) / (2f*r);
                var axis = d.normalized;
                var pole = Vector3.Lerp(_mid.position - root, hint, weight);
                var joint = axis * along + Vector3.ProjectOnPlane(pole, axis).normalized *
                    Mathf.Sqrt(Mathf.Max(0f, a*a - along*along));
                var wrist = End.rotation;
                _top.rotation = Quaternion.FromToRotation(_mid.position - root, joint) * _top.rotation;
                _mid.rotation = Quaternion.FromToRotation(End.position - _mid.position,
                    root + axis * r - _mid.position) * _mid.rotation;
                End.rotation = wrist;
            }
        }

        readonly Animator _anim;
        readonly Transform _hips, _chest, _head;
        readonly Limb[] _arms, _legs;
        readonly PlyukhAppearance _body;
        float _mountYaw, _offer, _load, _mount, _release, _sway, _dip, _lastYaw, _lastSpeed;
        Vector3 _lastHips, _entry, _exit;
        Vector2 _lean;
        bool _seated, _tracked;

        public ShoulderPose(Animator a)
        {
            _anim = a;
            _body = a.GetComponent<PlyukhAppearance>();
            _hips = a.GetBoneTransform(HumanBodyBones.Hips);
            _chest = a.GetBoneTransform(HumanBodyBones.Chest);
            _head = a.GetBoneTransform(HumanBodyBones.Head);
            _arms = new[]
            {
                new Limb(a, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand),
                new Limb(a, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand)
            };
            _legs = new[]
            {
                new Limb(a, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
                new Limb(a, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot)
            };
        }

        public void Apply(bool offer, ShoulderPose passenger, Vector2 input)
        {
            if (!_anim.isActiveAndEnabled || Time.deltaTime <= 0f) return;
            float dt = Time.deltaTime;
            if (_seated)
            {
                _exit = Vector3.ClampMagnitude(_lastHips - _hips.position, .78f);
                _mount = 0f;
                _release = 1f;
                _seated = false;
            }
            if (_release > 0f)
            {
                _release = Mathf.Max(0f, _release - dt / .16f);
                _hips.position += _exit * Mathf.SmoothStep(0f, 1f, _release);
            }
            _lastHips = _hips.position;
            _tracked = true;
            _mountYaw = _anim.transform.eulerAngles.y;
            _offer = Mathf.MoveTowards(_offer, offer ? 1f : 0f, dt * 5f);
            _load = Mathf.MoveTowards(_load, passenger != null ? 1f : 0f, dt * 5f);
            if (_load + _offer <= 0f) return;

            var rig = _anim.transform;
            float yaw = rig.eulerAngles.y;
            float speed = _anim.GetFloat("Speed");
            float turn = Mathf.Clamp(Mathf.DeltaAngle(_lastYaw, yaw) / (dt * 320f), -1f, 1f);
            float brake = Mathf.Clamp((_lastSpeed - speed) / (dt * 18f), -1f, 1f);
            _sway = Mathf.Lerp(_sway, turn, 1f - Mathf.Exp(-8f * dt));
            _dip = Mathf.Lerp(_dip, brake, 1f - Mathf.Exp(-10f * dt));
            _lastSpeed = speed;
            _lastYaw = yaw;
            float ask = _offer * (1f - _load);
            var left = _legs[0].End.position;
            var right = _legs[1].End.position;
            float weight = Mathf.Clamp01(_load + ask);
            _hips.position -= Vector3.up * (.16f * ask + (.067f + .062f * Mathf.Max(0, _dip)) * _load);
            _chest.rotation = Quaternion.AngleAxis(20f * ask + (22f + 6f * _dip) * _load, rig.right) * _chest.rotation;
            _head.rotation = Quaternion.AngleAxis(39f * ask, Vector3.up) *
                Quaternion.AngleAxis(-13f * weight, rig.right) * _head.rotation;

            var back = _chest.position + Vector3.up * (.4f + .63f * _body.SizeDelta.y)
                - rig.forward * (.32f + .16f * _body.SizeDelta.z);
            if (passenger != null)
                passenger.Sit(rig, back, input, _sway, _dip, speed);

            for (int i = 0; i < 2; i++)
            {
                var outwards = rig.right * (i == 0 ? -1f : 1f);
                _legs[i].Reach(i == 0 ? left : right, rig.forward + outwards * .22f, weight);
                var ready = _hips.position + outwards * .39f - rig.forward * .31f + Vector3.up * .05f;
                var grip = passenger != null ? passenger._legs[i].End.position + Vector3.up * .115f + outwards * .038f :
                    _hips.position + outwards * .38f + rig.forward * .2f;
                _arms[i].Reach(Vector3.Lerp(ready, grip, _load), outwards * .6f - rig.forward, weight);
            }
        }

        void Sit(Transform baseRig, Vector3 seat, Vector2 input, float turn, float brake, float speed)
        {
            if (!_anim.isActiveAndEnabled) return;
            var right = baseRig.right;
            var forward = baseRig.forward;
            if (!_seated)
            {
                _entry = _tracked && Vector3.Distance(_lastHips, seat) < 2.4f ? _lastHips : seat;
                _seated = true;
                _release = 0f;
            }
            _mount = Mathf.Min(1f, _mount + Time.deltaTime / .34f);
            float t = Mathf.SmoothStep(0f, 1f, _mount);
            float arc = Mathf.Sin(t * Mathf.PI);
            var intent = baseRig.InverseTransformDirection(new Vector3(input.x, 0, input.y));
            _lean = Vector2.Lerp(_lean, new Vector2(intent.x, intent.z), 1f - Mathf.Exp(-9f * Time.deltaTime));
            float roll = _lean.x + .7f * turn;
            float swing = Mathf.Sin(Time.time * 6.8f) * (.025f + .014f * speed);
            _hips.position = Vector3.Lerp(_entry, seat + right * (.046f * roll), t)
                + (right * .61f + Vector3.up * .38f) * arc;
            _lastHips = _hips.position;
            float heading = _tracked ? Mathf.LerpAngle(_mountYaw, baseRig.eulerAngles.y, t) : baseRig.eulerAngles.y;
            _hips.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(_anim.transform.eulerAngles.y, heading),
                Vector3.up) * _hips.rotation;
            _chest.rotation = Quaternion.AngleAxis(-16f * roll, forward) *
                Quaternion.AngleAxis(7f + 12f * _lean.y + 8f * brake, right) * _chest.rotation;
            _head.rotation = Quaternion.AngleAxis(33f * _lean.x, Vector3.up) * _head.rotation;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Vector3 lateral = right * side;
                var foot = seat + lateral * .37f - Vector3.up * .53f +
                    forward * (.34f + side * swing + brake * .12f);
                _legs[i].Reach(foot, forward + lateral * .62f, t);
                _arms[i].Reach(seat + lateral * .315f + forward * .3f - Vector3.up * .065f,
                    lateral * .9f - forward * .1f, t);
            }
        }
    }
}
