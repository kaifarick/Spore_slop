using UnityEngine;
using UnityEngine.Rendering;

namespace SporeSlop.NetworkPlay
{
    // One authored bowl. Its mesh uses the island's origin, separate from the gameplay centre.
    [DisallowMultipleComponent]
    public sealed class NestSite : MonoBehaviour
    {
        [SerializeField] MeshCollider ground, shore;
        [SerializeField] MeshRenderer bowl;
        [SerializeField] Shader previewShader;
        [SerializeField, Min(.5f)] float footprint = 1.67f;
        [SerializeField, Min(.01f)] float relief = .105f;
        [SerializeField, Min(.1f)] float reach = 2.45f;
        [SerializeField, Min(0f)] float headroom = 2.15f;
        readonly Collider[] _overlaps = new Collider[48];
        readonly RaycastHit[] _path = new RaycastHit[16];
        ForageRoute _route;
        Vector3 _home, _meshOffset;
        Material _woven, _preview;
        ShadowCastingMode _shadow;

        public enum Reason { Clear, TooFar, Edge, Steep, Wet, Blocked }

        void Awake()
        {
            _route = GetComponent<ForageRoute>();
            _home = _route.NestPoint.position;
            _meshOffset = bowl.transform.position - _home;
            _woven = bowl.sharedMaterial;
            _shadow = bowl.shadowCastingMode;
            _preview = new Material(previewShader);
            Clear();
        }

        void OnDestroy()
        {
            if (_preview) Destroy(_preview);
        }

        internal Vector3 Home => _home;
        internal float Reach => reach;
        internal void Clear()
        {
            _route.NestPoint.position = _home;
            Show(_home, false, default);
            bowl.enabled = _route.isActiveAndEnabled;
        }

        void Show(Vector3 point, bool ghost, Color tint)
        {
            bowl.transform.position = point + _meshOffset;
            bowl.shadowCastingMode = ghost ? ShadowCastingMode.Off : _shadow;
            bowl.sharedMaterial = ghost ? _preview : _woven;
            if (ghost) _preview.color = tint;
            bowl.enabled = true;
        }

        internal void Apply(NestBuild.Plot plot)
        {
            if (plot.Stage == NestStage.Empty) { Clear(); return; }
            _route.NestPoint.position = plot.Point;
            Show(plot.Point, plot.Stage != NestStage.Ready, new Color(.93f, .62f, .23f, .38f));
        }

        internal void Preview(Vector3 point, bool clear) => Show(point, true, clear
            ? new Color(.26f, .98f, .66f, .56f) : new Color(1f, .19f, .09f, .57f));

        // Ignore players and movable items as ground. Sample only authored walking surfaces.
        internal bool Floor(Vector3 near, out RaycastHit hit)
        {
            var ray = new Ray(near + Vector3.up * .86f, Vector3.down);
            bool found = ground.Raycast(ray, out hit, 2.1f);
            if (shore.Raycast(ray, out var sand, 2.1f) && (!found || sand.distance < hit.distance))
            {
                hit = sand;
                return true;
            }
            return found;
        }

        Reason Surface(Vector3 p, float expected, out Vector3 actual)
        {
            actual = p;
            if (!Floor(p, out var hit)) return Reason.Edge;
            actual = hit.point;
            if (actual.y < IslandBrook.Sea + .04f ||
                (IslandBrook.Margin(actual.x, actual.z) > 0 && actual.y <= IslandBrook.Level(actual.z) + .04f))
                return Reason.Wet;
            if (hit.normal.y < .955f || Mathf.Abs(actual.y - expected) > relief) return Reason.Steep;
            return Reason.Clear;
        }

        internal Reason Check(Vector3 player, Vector3 target, out Vector3 point)
        {
            point = target;
            if (!float.IsFinite(target.x) || !float.IsFinite(target.y) || !float.IsFinite(target.z))
                return Reason.TooFar;
            Vector3 feet = player - Vector3.up;
            var delta = target - feet;
            if (delta.sqrMagnitude > (reach + .42f) * (reach + .42f) || Mathf.Abs(delta.y) > .62f)
                return Reason.TooFar;
            if (!Floor(target, out var centre)) return Reason.Edge;
            if (Mathf.Abs(centre.point.y - feet.y) > .62f) return Reason.Steep;
            var reason = Surface(target, centre.point.y, out point);
            if (reason != Reason.Clear) return reason;
            // Two staggered rings prevent a valid centre from bridging a ravine or a stream.
            for (int ring = 1; ring <= 2; ring++)
            {
                int count = 12 * ring;
                for (int i = 0; i < count; ++i)
                {
                    float angle = (i + .5f) * 2f * Mathf.PI / count;
                    var offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (footprint * ring * .5f);
                    reason = Surface(point + offset, point.y, out _);
                    if (reason != Reason.Clear) return reason;
                }
            }
            var eye = point + Vector3.up * .46f - player;
            int hits = Physics.RaycastNonAlloc(player, eye.normalized, _path, eye.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (hits == _path.Length) return Reason.Blocked;
            for (int i = 0; i < hits; i++)
            {
                var c = _path[i].collider;
                if (c == ground || c == shore || Obstacle(c)) return Reason.Blocked;
            }

            // Loose props can be carried away. Fixed props, tree branches and large bodies need room.
            int n = Physics.OverlapBoxNonAlloc(point + Vector3.up * (headroom * .5f + .12f),
                new Vector3(footprint, headroom * .5f, footprint), _overlaps, Quaternion.identity,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            if (n == _overlaps.Length) return Reason.Blocked;
            for (int i = 0; i < n; ++i)
                if (Obstacle(_overlaps[i])) return Reason.Blocked;
            return Reason.Clear;
        }

        bool Obstacle(Collider c)
        {
            if (c == ground || c == shore || c is CharacterController) return false;
            if (c.isTrigger) return c.TryGetComponent<HazelBranch>(out _);
            if (!c.attachedRigidbody) return true;
            var body = c.attachedRigidbody;
            return body.TryGetComponent<RollingStone>(out _) || body.TryGetComponent<SharedLog>(out _) ||
                body.TryGetComponent<SpringLeaf>(out _);
        }

        internal static string Explain(Reason reason) => reason switch
        {
            Reason.Edge => "Край слишком близко",
            Reason.Steep => "Нужна ровная площадка",
            Reason.Wet => "Слишком близко к воде",
            Reason.Blocked => "Здесь что-то мешает",
            Reason.TooFar => "Подойдите ближе",
            _ => "Место подходит"
        };
    }
}
