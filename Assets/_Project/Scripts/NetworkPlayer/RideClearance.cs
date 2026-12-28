using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // Same physical envelope for all three founders. The swept upper volume covers
    // both the head over the shoulders and a full capsule at the release point.
    internal sealed class RideClearance
    {
        readonly Transform _root;
        readonly float _end, _radius;
        readonly RaycastHit[] _hits = new RaycastHit[16];
        readonly Collider[] _overlaps = new Collider[16];
        const int Mask = Physics.DefaultRaycastLayers;
        const QueryTriggerInteraction Solid = QueryTriggerInteraction.Ignore;

        public RideClearance(CharacterController body)
        {
            _root = body.transform;
            _radius = body.radius + .035f;
            _end = body.height * .5f - body.radius;
        }

        public bool Visible(Transform other)
        {
            Vector3 a = _root.position, d = other.position - a;
            int n = Physics.RaycastNonAlloc(a, d.normalized, _hits, d.magnitude, Mask, Solid);
            return Unblocked(n, other);
        }

        bool Unblocked(int n, Transform other)
        {
            if (n == _hits.Length) return false;
            for (int i = 0; i < n; ++i)
            {
                var t = _hits[i].collider.transform;
                if (!t.IsChildOf(_root) && (!other || !t.IsChildOf(other))) return false;
            }
            return true;
        }

        bool Clear(Vector3 from, Vector3 to, Transform other = null)
        {
            Vector3 up = Vector3.up * _end;
            int n = Physics.OverlapCapsuleNonAlloc(to - up, to + up, _radius, _overlaps, Mask, Solid);
            if (n == _overlaps.Length) return false;
            for (int i = 0; i < n; i++)
            {
                var t = _overlaps[i].transform;
                if (!t.IsChildOf(_root) && (!other || !t.IsChildOf(other))) return false;
            }
            var d = to - from;
            if (d.sqrMagnitude < .000001f) return true;
            return Unblocked(Physics.CapsuleCastNonAlloc(from - up, from + up, _radius, d.normalized,
                _hits, d.magnitude, Mask, Solid), other);
        }

        public bool CanBoard(Transform other, Vector3 seat) =>
            Clear(other.position, seat, other) && Clear(seat, Above(seat), other);

        Vector3 Above(Vector3 seat) => new(_root.position.x, seat.y, _root.position.z);

        public bool CanFollow(Vector3 last, Vector3 seat) =>
            Clear(last, seat) && Clear(seat, Above(seat));

        // The unseated player has straight legs again. For a forward jump, clear
        // the lower capsule on one shoulder instead of running into its back.
        public Vector3 JumpStart(Vector3 from, Quaternion facing, Vector3 intent)
        {
            var local = Quaternion.Inverse(facing) * intent;
            if (local.z <= .1f) return from;
            var pivot = Above(from);
            var side = facing * Vector3.right * (local.x < 0f ? -.72f : .72f);
            var behind = facing * Vector3.back * .24f;
            var start = pivot + behind + side;
            if (Clear(from, start)) return start;
            start = pivot + behind - side;
            return Mathf.Abs(local.x) < .25f && Clear(from, start) ? start : from;
        }

        public Vector3 Dismount(Vector3 from, Quaternion facing)
        {
            // Prefer a supported spot next to the carrier. If surrounded, release
            // from the last clear position. Never require a platform to get off.
            for (int i = 0; i < 3; i++)
            {
                var dir = i == 0 ? Vector3.back : i == 1 ? Vector3.right : Vector3.left;
                var point = _root.position + facing * dir * .84f;
                if (!Physics.Raycast(point, Vector3.down, out var hit, 1.45f, Mask, Solid) ||
                    hit.normal.y < .72f || hit.collider is CharacterController || hit.rigidbody) continue;
                var goal = hit.point + Vector3.up * (_end + _radius + .055f);
                if (Clear(from, goal)) return goal;
            }
            return from;
        }
    }
}
