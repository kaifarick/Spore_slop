using System.Collections.Generic;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // Authored or built before the outing. Only the host needs the markers.
    [DisallowMultipleComponent]
    public sealed class AnimalHabitat : MonoBehaviour
    {
        public enum Species { Crab, Bodun }

        [SerializeField] Species species;
        [SerializeField, Min(1), Tooltip("Active child transforms are homes in order. Empty slots are filled automatically.")]
        int count = 1;
        [SerializeField, Tooltip("Width and depth in metres along the marker's local X and Z axes.")]
        Vector2 size = new(16f, 16f);
        [SerializeField, Tooltip("Centre of the roaming area relative to the home, in metres.")]
        Vector2 centerOffset;

        internal Species Kind => species;
        internal int Count => count;
        internal Vector2 Size => size;
        internal Quaternion Heading => Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        internal Vector3 Center => transform.position + Heading * new Vector3(centerOffset.x, 0f, centerOffset.y);

        public void Configure(Species kind, int population, Vector2 dimensions, Vector2 offset = default)
        {
            species = kind;
            count = population;
            size = dimensions;
            centerOffset = offset;
            ClampSettings();
        }

        void OnValidate() => ClampSettings();

        void ClampSettings()
        {
            count = Mathf.Max(1, count);
            // Reserve enough room for the crab grid's border around the home.
            size.x = Mathf.Clamp(size.x, 2f, 38.4f);
            size.y = Mathf.Clamp(size.y, 2f, 38.4f);
            var margin = size * .5f - Vector2.one * .8f;
            centerOffset = Vector2.Max(-margin, Vector2.Min(margin, centerOffset));
        }

        // The level designer controls the heading of each explicit home.
        internal IEnumerable<Pose> Anchors()
        {
            foreach (Transform point in transform)
                if (point.gameObject.activeSelf && !point.GetComponent<AnimalHabitat>())
                    yield return new Pose(point.position, Quaternion.Euler(0, point.eulerAngles.y, 0));

            yield return new Pose(transform.position, Heading);
        }

        internal IEnumerable<Pose> AutomaticHomes()
        {
            var origin = transform.position;
            var heading = Heading;
            // A den can fit sideways on a narrow beach. Search in multiples of the shore grid.
            float step = species == Species.Crab ? 1.6f : 4f;
            int columns = Mathf.CeilToInt(size.x / step);
            int rows = Mathf.CeilToInt(size.y / step);
            // Fill the row along the beach first, alternating left and right.
            static int Offset(int index) => index % 2 == 0 ? index / 2 : -(index + 1) / 2;
            for (int z = 0; z <= 2 * rows; ++z)
            for (int x = 0; x <= 2 * columns; ++x)
            {
                if (x == 0 && z == 0) continue;
                var at = origin + heading * new Vector3(step * Offset(x), 0, step * Offset(z));
                if (!ContainsHome(at)) continue;
                yield return new Pose(at, heading);
                if (species != Species.Crab) continue;
                for (int turn = 1; turn < 4; ++turn)
                    yield return new Pose(at, heading * Quaternion.Euler(0, turn * 90f, 0));
            }
        }

        internal bool ContainsHome(Vector3 at)
        {
            var local = Quaternion.Inverse(Heading) * (at - Center);
            var margin = size * .5f - Vector2.one * .8f;
            return Mathf.Abs(local.y) < .055f && Mathf.Abs(local.x) <= margin.x + .001f
                && Mathf.Abs(local.z) <= margin.y + .001f;
        }

        // Clip the stride along its original line so a charge never turns at a boundary.
        internal float LimitTravel(Vector3 from, Vector3 direction, float distance)
        {
            var inverse = Quaternion.Inverse(Heading);
            var p = inverse * (from - Center);
            var d = inverse * direction;
            float limit = Mathf.Min(ToEdge(p.x, d.x, size.x * .5f), ToEdge(p.z, d.z, size.y * .5f));
            return Mathf.Clamp(distance, 0f, Mathf.Max(0f, limit));
        }

        static float ToEdge(float start, float delta, float half)
        {
            if (Mathf.Abs(delta) < .00001f) return float.PositiveInfinity;
            return (Mathf.Sign(delta) * half - start) / delta;
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            if (Application.isPlaying) return;
            var saved = Gizmos.matrix;
            var color = Gizmos.color;
            Gizmos.color = new Color(.3f, 1f, .72f);
            Gizmos.matrix = Matrix4x4.TRS(Center, Heading, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(size.x, .08f, size.y));
            Gizmos.matrix = Matrix4x4.TRS(transform.position, Heading, Vector3.one);
            int drawn = 0;
            foreach (var home in Anchors())
            {
                if (!ContainsHome(home.position)) continue;
                Gizmos.matrix = Matrix4x4.TRS(home.position, home.rotation, Vector3.one);
                Gizmos.DrawSphere(Vector3.zero, .16f);
                Gizmos.DrawLine(Vector3.zero, Vector3.forward);
                if (++drawn == count) break;
            }
            Gizmos.matrix = saved;
            Gizmos.color = color;
            UnityEditor.Handles.Label(transform.position + Vector3.up * .45f, $"{name} · {species} × {count}");
        }
#endif
    }
}
