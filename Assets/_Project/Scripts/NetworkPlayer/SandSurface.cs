using SporeSlop.Player;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // Cosmetic contacts on this peer. The player supplies the animated sole and
    // the stone supplies its displayed centre, even on a kinematic replica.
    [DisallowMultipleComponent]
    public sealed class SandSurface : MonoBehaviour
    {
        [SerializeField] MeshCollider ground;
        [SerializeField] Shader impressions;
        [SerializeField] Vector2 sandSwatch = new(.5625f, .3125f);
        [SerializeField, Range(3f, 15f)] float lifetime = 8f;
        [SerializeField, Range(.18f, .55f)] float pawWidth = .36f;
        [SerializeField, Range(.25f, 1f)] float grooveWidth = .66f;
        [SerializeField, Range(.3f, 2f)] float dustDrop = .85f;

        SandMarks _marks;
        ParticleSystem _dust;
        Material _material;
        RollingStone _stone;
        ForageRoute _route;
        Vector3 _last, _side;
        bool _contact;
        float _rolledAt;

        void OnEnable()
        {
            _route = GetComponent<ForageRoute>();
            if (!ground || !impressions) return;
            _material = new Material(impressions);
            _marks = new SandMarks(ground, sandSwatch, _material);
            _dust = CreateDust();
        }

        void OnDisable()
        {
            Clear();
            _marks?.Release();
            _marks = null;
            if (_dust) Destroy(_dust.gameObject);
            if (_material) Destroy(_material);
        }

        internal void Clear()
        {
            _contact = false;
            _marks?.Clear();
            if (_dust) _dust.Clear();
        }

        internal void Track(RollingStone stone)
        {
            _stone = stone;
            _contact = false;
        }

        internal void Forget(RollingStone stone)
        {
            if (stone == _stone) Track(null);
        }

        bool SandBelow(Vector3 point, float reach, out RaycastHit hit) =>
            ground.Raycast(new Ray(point + Vector3.up * .22f, Vector3.down), out hit, reach + .22f)
            && hit.normal.y > .7f && (hit.textureCoord2 - sandSwatch).sqrMagnitude < .00001f
            && (!_route || !_route.Clay || _route.Clay.Coverage(hit.point) <= 0f);

        internal void Step(Vector3 ankle, Vector3 forward, int foot)
        {
            if (_marks == null || !ground) return;
            var heading = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            heading = Quaternion.AngleAxis(foot * 9f, Vector3.up) * heading;
            if (!SandBelow(ankle + heading * .075f, .46f, out var hit)) return;
            var half = Vector3.Cross(Vector3.up, heading) * (.5f * pawWidth);
            var extent = heading * (.63f * pawWidth);
            _marks.Stamp(hit.point - extent, hit.point + extent, half, half, foot, Time.time + lifetime);
        }

        void LateUpdate()
        {
            if (_marks == null || !ground) return;
            TraceStone();
            _marks.Flush();
        }

        void Cap(Vector3 side)
        {
            _marks.Stamp(_last, _last + Vector3.Cross(side, Vector3.up), side, side, 3, Time.time + lifetime);
        }

        void EndContact()
        {
            if (_contact && _side != Vector3.zero) Cap(_side);
            _contact = false;
        }

        void TraceStone()
        {
            if (!_stone || !_stone.isActiveAndEnabled || _stone.Returning ||
                !SandBelow(_stone.transform.position, _stone.Radius * 1.17f, out var hit))
            {
                EndContact();
                return;
            }
            Vector3 center = _stone.transform.position;
            float depth = Vector3.Dot(center - hit.point, hit.normal);
            if (Mathf.Abs(depth - _stone.Radius) > .085f)
            {
                EndContact();
                return;
            }

            var point = center - depth * hit.normal;
            var delta = point - _last;
            delta.y = 0f;
            // Do not connect separate contacts across a bounce, return or network snap.
            if (!_contact || delta.sqrMagnitude > .81f)
            {
                EndContact();
                _contact = true;
                _last = point;
                _side = Vector3.zero;
                return;
            }
            if (delta.sqrMagnitude < .04f)
            {
                // Close the impression once when parked. A later return or lift
                // must not resurrect the end of a long-faded groove.
                if (_side != Vector3.zero && Time.time - _rolledAt > .65f)
                {
                    Cap(_side);
                    _side = Vector3.zero;
                }
                return;
            }
            _rolledAt = Time.time;
            var side = Vector3.Cross(Vector3.up, delta.normalized) * (.5f * grooveWidth);
            if (_side == Vector3.zero) Cap(-side);
            if (Vector3.Dot(side, _side) < .82f * side.sqrMagnitude) _side = side;
            _marks.Stamp(_last, point, _side, side, 2, Time.time + lifetime);
            _side = side;
            _last = point;
        }

        ParticleSystem CreateDust()
        {
            var cloud = new GameObject("Landing dust");
            cloud.transform.SetParent(ground.transform.parent, true);
            var dust = cloud.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = dust.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = 64;
            main.gravityModifier = .14f;
            var emission = dust.emission;
            emission.enabled = false;
            var shape = dust.shape;
            shape.enabled = false;
            var size = dust.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, .38f, 1f, 1.3f));
            var fade = dust.colorOverLifetime;
            var tint = new Gradient();
            tint.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(.85f, 0), new GradientAlphaKey(.5f, .42f), new GradientAlphaKey(0, 1) });
            fade.enabled = true;
            fade.color = tint;
            cloud.GetComponent<ParticleSystemRenderer>().sharedMaterial = _material;
            dust.Play();
            return dust;
        }

        internal void Land(LocomotionBalance rig, float descent)
        {
            if (_marks == null || !ground || descent < dustDrop ||
                !SandBelow(rig.transform.position, .38f, out var hit)) return;
            Step(rig.FirstContact(AvatarIKGoal.LeftFoot), rig.transform.forward, -1);
            Step(rig.FirstContact(AvatarIKGoal.RightFoot), rig.transform.forward, 1);
            float weight = Mathf.InverseLerp(dustDrop, 3.5f, descent);
            int count = 6 + Mathf.RoundToInt(weight * 8f);
            for (int i = 0; i < count; ++i)
            {
                float angle = i * 2.4f;
                var radial = Vector3.ProjectOnPlane(new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)), hit.normal);
                _dust.Emit(new ParticleSystem.EmitParams
                {
                    position = hit.point + radial * .19f + hit.normal * .075f,
                    velocity = radial * (.75f + weight + .15f * (i % 3)) + hit.normal * (.48f + .55f * weight),
                    startSize = .39f + weight * .56f + (i % 3) * .075f,
                    startLifetime = .36f + weight * .27f + (i % 4) * .04f,
                    rotation = i * 47f
                }, 1);
            }
        }
    }
}
