using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // Only the host samples a level patch, once on spawn or relocation.
    // Eroding the dry cells by one step leaves room for the legs at a drop.
    internal sealed class CrabShore
    {
        const float Step = .4f;
        readonly int _width, _height;
        readonly Vector3 _origin, _right, _forward;
        readonly bool[] _open;
        readonly int[] _parent, _queue;

        internal CrabShore(Vector3 center, Vector2 size, Quaternion heading)
        {
            _width = Mathf.Clamp(Mathf.RoundToInt(size.x / Step), 5, 96);
            _height = Mathf.Clamp(Mathf.RoundToInt(size.y / Step), 5, 96);
            _right = heading * Vector3.right;
            _forward = heading * Vector3.forward;
            _origin = center - (_right * (_width - 1) + _forward * (_height - 1)) * (Step / 2);
            int count = _width * _height;
            _open = new bool[count];
            _queue = new int[count];
            _parent = new int[count];
            var dry = new bool[count];
            var hits = new RaycastHit[8];
            for (int i = 0; i < count; ++i)
            {
                var point = Point(i);
                // Start above the tallest den wall. A ray starting inside a wall
                // misses it and would mark the sand inside the stone as walkable.
                const float surveyHeight = 5f;
                int n = Physics.RaycastNonAlloc(point + Vector3.up * surveyHeight, Vector3.down, hits, surveyHeight + .15f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float top = float.NegativeInfinity;
                for (int j = 0; j < n; ++j)
                {
                    var hit = hits[j];
                    if (hit.rigidbody != null || hit.collider is CharacterController) continue;
                    // The separate roof leaves clearance for the crab and its load.
                    if (hit.collider.bounds.min.y > point.y + 1.2f) continue;
                    top = Mathf.Max(top, hit.point.y);
                }
                dry[i] = Mathf.Abs(top - point.y) < .055f;
            }
            for (int z = 1; z < _height - 1; ++z)
            for (int x = 1; x < _width - 1; ++x)
            {
                int i = z * _width + x;
                bool clear = true;
                for (int row = i - _width; row <= i + _width; row += _width)
                    clear &= dry[row - 1] && dry[row] && dry[row + 1];
                _open[i] = clear;
            }
        }

        Vector3 Point(int i) => _origin + (_right * (i % _width) + _forward * (i / _width)) * Step;

        int Cell(Vector3 point)
        {
            var p = (point - _origin) / Step;
            int x = Mathf.RoundToInt(Vector3.Dot(p, _right));
            int z = Mathf.RoundToInt(Vector3.Dot(p, _forward));
            return x < 0 || z < 0 || x >= _width || z >= _height ? -1 : z * _width + x;
        }

        internal bool Contains(Vector3 point)
        {
            int i = Cell(point);
            return i >= 0 && _open[i];
        }

        internal bool Clear(Vector3 from, Vector3 to)
        {
            int steps = Mathf.CeilToInt(Vector3.Distance(from, to) / (Step * .4f));
            for (int k = 1; k <= steps; ++k)
                if (!Contains(Vector3.Lerp(from, to, k / (float)steps))) return false;
            return true;
        }

        // Find the nearest reachable point, then skip intermediate cells in sight.
        // Called at turns, never every frame. Blocked goals cannot pull the crab off land.
        internal Vector3 Next(Vector3 from, Vector3 goal)
        {
            if (Clear(from, goal)) return goal;
            int first = Cell(from);
            if (first < 0 || !_open[first]) return from;
            System.Array.Fill(_parent, -1);
            _parent[first] = first;
            _queue[0] = first;
            int best = first, tail = 1;
            float distance = (from - goal).sqrMagnitude;
            for (int k = 0; k < tail; k++)
            {
                int i = _queue[k];
                float d = (Point(i) - goal).sqrMagnitude;
                if (d < distance)
                {
                    distance = d;
                    best = i;
                    if (d < .001f) break;
                }
                Visit(i - 1, i);
                Visit(i + 1, i);
                Visit(i - _width, i);
                Visit(i + _width, i);
            }
            while (best != first && !Clear(from, Point(best))) best = _parent[best];
            return best == first ? from : Point(best);

            void Visit(int cell, int previous)
            {
                if (!_open[cell] || _parent[cell] != -1) return;
                _parent[cell] = previous;
                _queue[tail++] = cell;
            }
        }

        internal Vector3 Wander(Vector3 from, System.Random rng, float range)
        {
            // Prefer a new patch of sand. Search both sides of the channel as well.
            for (int n = 0; n < 36; n++)
            {
                var point = Point(rng.Next(_open.Length));
                float d = (point - from).sqrMagnitude;
                if (d > 3 && d < range * range && Clear(from, point)) return point;
            }
            return from;
        }

        internal Vector3 Dodge(Vector3 from, Vector3 away, float length)
        {
            away.y = 0;
            if (away.sqrMagnitude < .001f) away = Vector3.forward;
            var step = away.normalized * length;
            for (int i = 0; i < 7; ++i)
            {
                int turn = (i + 1) / 2 * (i % 2 == 0 ? 1 : -1);
                Vector3 target = from + Quaternion.Euler(0, turn * 30f, 0) * step;
                if (Clear(from, target)) return target;
            }
            return from;
        }
    }
}
