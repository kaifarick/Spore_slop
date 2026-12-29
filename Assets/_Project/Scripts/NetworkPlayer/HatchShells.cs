using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SporeSlop.NetworkPlay
{
    // One local effect per newborn. No extra physics objects or network messages.
    internal sealed partial class NestShells
    {
        const int Pieces = 6;
        sealed class Hatchling
        {
            public NetworkGenes Child;
            public Transform Root;
            public readonly Transform[] Shards = new Transform[Pieces];
            public readonly Vector3[] Centres = new Vector3[Pieces];
            public AudioClip Crack, Debris;
            public float Gain;
            public bool Open, Breathed, Settled;
        }

        readonly List<Hatchling> _hatches = new(4);
        readonly Vector3[,] _centres = new Vector3[5, Pieces];
        readonly Mesh[,] _parts = new Mesh[5, Pieces];
        double _deadline;
        int _beat;

        public void Animate(FlockState state, double now, NetworkGenes local, Unity.Netcode.NetworkList<byte> shells, AudioClip tap, float volume)
        {
            if (state.EndsAt > 0)
            {
                if (_deadline != state.EndsAt) _beat = -1;
                _deadline = state.EndsAt;
                float left = Mathf.Max(0, (float)(_deadline - now));
                // Five measured knocks, then one short answering knock.
                float elapsed = Mathf.Max(0, state.Duration - left);
                int beat = Mathf.FloorToInt(elapsed);
                float since = elapsed - beat;
                if (left < .52f) { beat = 5; since = .52f - left; }
                float tension = 1 - Mathf.Clamp01(left / state.Duration);
                if (beat != _beat && local && local.Voice && since < .32f)
                    local.Voice.ShellCue(tap, volume * (.38f + .38f * tension), .8f + tension * .42f);
                _beat = beat;

                for (int i = 1; i < _bands.Length; ++i)
                {
                    var actor = _view.Clutches[i];
                    if (!actor || !actor.Gait) continue;
                    float pulse = Wobble(since, i);
                    actor.Gait.WatchNest(_nest.position, (.4f + .48f * tension + .17f * pulse) *
                        Mathf.SmoothStep(0, 1, elapsed / .5f));
                }
                // All live shells rock, so a bystander cannot infer the selected slots.
                for (int i = 0; i < _views.Count; i++)
                {
                    var view = _views[i];
                    if (!view || Mark(shells[i]) == 0) continue;
                    Transform tr = view.transform;
                    float wobble = Wobble(since, i);
                    float roll = (i % 2 == 0 ? 1 : -1) * (8f + 12f * tension) * wobble;
                    tr.localRotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(tr.localPosition, Vector3.up)) * Quaternion.Euler(0, 0, roll);
                    if (i == _selection) tr.localPosition += Vector3.up * (.09f * Mathf.Abs(wobble));
                }
            }
            else if (_deadline > 0)
            {
                _deadline = 0;
                foreach (var actor in _view.Clutches)
                    if (actor && actor.Gait) actor.Gait.WatchNest(default, 0);
                _dirty = true; // restore each authored tilt on cancellation
            }

            for (int i = _hatches.Count - 1; i >= 0; --i)
            {
                var h = _hatches[i];
                if (h.Child && h.Child.isActiveAndEnabled && UpdateHatch(h)) continue;
                Object.Destroy(h.Root.gameObject);
                _hatches.RemoveAt(i);
            }
        }

        static float Wobble(float elapsed, int index)
        {
            float t = Mathf.Max(0, elapsed - .037f * (index % 4));
            return Mathf.Sin(t * 27f) * Mathf.Exp(-6f * t);
        }

        public void Hatch(NetworkGenes child, double now, AudioClip crack, AudioClip debris, float volume)
        {
            if (!child.Gait || child.Clutch == 0) return;
            int mark = child.Clutch;
            float late = _deadline > 0 ? Mathf.Clamp((float)(now - _deadline), 0, .24f) : 0;
            child.CrackTime = Time.time + .46f + .235f * (mark - 1) - late;
            child.Gait.HatchAt(child.CrackTime, mark);
            var h = new Hatchling
            {
                Child = child, Root = new GameObject($"Hatch {mark}").transform,
                Crack = crack, Debris = debris, Gain = volume * (child.IsLocalPlayer ? 1f : .52f)
            };
            h.Root.position = child.Gait.transform.position;
            for (int i = 0; i < Pieces; i++)
            {
                var mesh = _parts[mark, i] ??= Shard(mark, i);
                var view = MakeView(h.Root, $"Shell {i}", mesh);
                Paint(view, mark, false);
                h.Shards[i] = view.transform;
                view.transform.localPosition = h.Centres[i] = _centres[mark, i];
            }
            _hatches.Add(h);
        }

        static bool UpdateHatch(Hatchling h)
        {
            float t = Time.time - h.Child.CrackTime;
            if (t > 1.8f) return false;
            var sound = h.Child.Voice;
            int mark = h.Child.Clutch;
            if (!h.Open && t < 0)
            {
                h.Root.position = h.Child.Gait.transform.position;
                return true;
            }
            if (!h.Open)
            {
                h.Open = true;
                if (sound) sound.ShellCue(h.Crack, h.Gain, 1.24f - .09f * mark);
            }
            if (!h.Breathed && t >= .29f + .11f * (mark - 1))
            {
                h.Breathed = true;
                if (sound) sound.FirstBreath(h.Child.IsLocalPlayer);
            }
            if (!h.Settled && t >= .49f)
            {
                h.Settled = true;
                if (sound) sound.ShellCue(h.Debris, h.Gain * .52f, 1.13f - .055f * mark);
            }
            for (int i = 0; i < Pieces; i++)
            {
                // A short ballistic arc, then a smaller bounce. Each curved shard
                // pivots around its centre, straightening to lie on the sand.
                float u = Mathf.Max(0, t - .019f * ((i * 5 + mark) % Pieces));
                float spin = (i * 23 + mark * 7) % 17 / 16f;
                float duration = .41f + .13f * spin;
                float flight = Mathf.Clamp01(u / duration);
                float bounce = Mathf.Clamp01((u - duration) / .16f);
                float size = Mathf.SmoothStep(1, .34f + .25f * spin, u / .33f) *
                    (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.82f + .31f * spin, 1.56f, u)));
                Vector3 centre = h.Centres[i];
                Vector3 dir = Vector3.ProjectOnPlane(centre, Vector3.up).normalized;
                float lift = 4.905f * duration * duration * flight * (1 - flight) + .13f * bounce * (1 - bounce);
                Vector3 pos = centre + dir * ((.47f + .34f * spin) * flight + .12f * bounce);
                pos.y = Mathf.Lerp(centre.y, .12f * size, flight) + lift;
                var axis = Vector3.Cross(Vector3.up, dir);
                float roll = (113f + (i % 3 == 0 ? 180f : 0f)) * flight - 13f * bounce;
                var piece = h.Shards[i];
                piece.SetLocalPositionAndRotation(pos, Quaternion.AngleAxis((spin - .5f) * 148 * flight, Vector3.up)
                    * Quaternion.AngleAxis(roll, axis));
                piece.localScale = Vector3.one * size;
            }
            return true;
        }

        // Cut the lower shell into interlocking strips. Duplicate the inside
        // with reversed winding so the lip stays visible from the player's camera.
        Mesh Shard(int mark, int part)
        {
            const int columns = 5, rows = 11, side = columns * rows;
            var points = new Vector3[side * 2];
            var surface = new List<int>();
            var markings = new List<int>();
            for (int x = 0; x < columns; x++)
            for (int y = 0; y < rows; y++)
            {
                int i = part * 4 + x;
                int v = x + columns * y;
                float top = 8.6f + (i % 2 == 0 ? .8f : -.6f) + .54f * Mathf.Cos(i * Mathf.PI / 3 + mark);
                var p = EggPoint(i, y * top / (rows - 1));
                points[v] = points[v + side] = Vector3.Scale(p, new Vector3(3.65f, 2.85f, 3.65f));
                if (y == rows - 1 || x == columns - 1) continue;
                var faces = Pattern(mark, i, y) ? markings : surface;
                faces.Add(v); faces.Add(v+1); faces.Add(v+columns);
                faces.Add(v+1); faces.Add(v+1+columns); faces.Add(v+columns);
                int b = v + side;
                surface.Add(b); surface.Add(b+columns); surface.Add(b+1);
                surface.Add(b+1); surface.Add(b+columns); surface.Add(b+columns+1);
            }
            var mesh = Finish($"Cracked shell {mark}.{part}", points, surface, markings);
            Vector3 center = _centres[mark, part] = mesh.bounds.center;
            for (int i = 0; i < points.Length; ++i) points[i] -= center;
            mesh.vertices = points;
            mesh.RecalculateBounds();
            return mesh;
        }

        void ClearHatches()
        {
            foreach (var h in _hatches) Object.Destroy(h.Root.gameObject);
            _hatches.Clear();
            foreach (var part in _parts) if (part) Object.Destroy(part);
        }
    }
}
