using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SporeSlop.NetworkPlay
{
    // Geometry, physics and drawing use the same world-space cross sections.
    // The sea has no gameplay current. Only the shallow inlet is sampled here.
    [DisallowMultipleComponent]
    public sealed class IslandBrook : MonoBehaviour
    {
        public const float Sea = -1.32f;
        public const float Source = 10.85f, Mouth = 24.6f;
        [SerializeField] Renderer water;
        [SerializeField, Range(.5f, 4f)] float speed = 2.45f;
        [SerializeField, Range(0, .8f)] float wadeDrag = .32f;
        [SerializeField, Range(0, .75f)] float playerDrift = .43f;
        [SerializeField, Min(.1f)] float propResponse = 4.8f;
        [SerializeField, Range(0, 1)] float stoneResistance = .66f;

        public static float Blend(float a, float b, float t) => SmoothStep(0f, 1f, InverseLerp(a,b,t));
        public static float Centre(float z) => -5.13f + .38f * Sin((z - 10f) * .53f);
        public static float Fork(float z) => 2.23f * Blend(13.3f, 18.1f, z) + .66f * Blend(19f, 24f, z);
        public static float Level(float z) => -.105f - .43f * Blend(10.3f, 16.4f, z)
            - .34f * Blend(19f, 21.9f, z) + (Sea + .875f) * Blend(23.55f, Mouth, z);

        public static float Width(float z) => 1.34f + .21f * Cos((z - 11.6f) * 1.24f)
            - .34f * Blend(14.1f, 17.3f, z) + .52f * Blend(19f, 22f, z);

        // The outer bank opens gradually beside the right-hand pocket.
        // Share the extent with the shore bake so the beach meets the waterline.
        public static float Beach(float z) => Blend(15.15f,16.9f,z) * Blend(20.1f,18.3f,z);
        const float ShallowWidth = 1.53f;

        // Positive inside the channel. The raised bar between arms is dry land.
        public static float Margin(float x, float z)
        {
            float offset = x - Centre(z), fork = Fork(z);
            float across = Abs(offset) - fork;
            float cap = Max(0, Source - z);
            float width = Lerp(Width(z), ShallowWidth, Beach(z) * Blend(0,.35f,offset-fork));
            return width - Sqrt(across * across + cap * cap);
        }

        public static float Bed(float x, float z)
        {
            float margin = Margin(x, z);
            // A shallow pocket keeps the heavy stone where it is rolled.
            float pocket = Blend(16.1f, 17.6f, z) * (1f - Blend(18f, 19.4f, z));
            float depth = (.41f + .09f * pocket) * (1f - .80f * Blend(20.3f, 22.9f, z));
            // A sphere cannot roll up the steep lip of the ordinary channel.
            // Keep the deep seat, then let the sand rise evenly to the east.
            float ramp = Beach(z) * Blend(0, .39f, x - Centre(z) - Fork(z));
            float profile = Lerp(Blend(0, .86f, margin), Clamp01(margin / ShallowWidth), ramp);
            return Level(z) - depth * profile
                + .19f * Blend(0, -.77f, margin)
                + .055f * Blend(22.25f, 23.38f, z) * Blend(.22f,.77f,margin)
                - .38f * Blend(23.55f, Mouth, z);
        }

        RollingStone _stone;

        // A negative bias selects the left arm. Compute it from the real
        // replicated stone, including while a player rolls it back out.
        float Obstruction(int side)
        {
            if (!_stone || _stone.Returning || !_stone.isActiveAndEnabled) return 0f;
            Vector3 p = _stone.transform.position;
            if (p.z < 14.8f || p.z > 20.25f) return 0f;
            float offset = Abs(p.x - Centre(p.z) - side * Fork(p.z));
            float inWater = Level(p.z) - (p.y - _stone.Radius);
            return Blend(1.48f, .32f, offset) * Blend(0, .30f, inWater)
                * Blend(14.8f,16.3f,p.z) * Blend(20.25f,18.9f,p.z);
        }

        // The natural roll from the clearing ends in the right pocket. That
        // pocket must divert the first cone, even without precise steering.
        public float Split => Clamp(.38f + .62f * Obstruction(-1) - 1.38f * Obstruction(1), -1f, 1f);

        // Surface velocity at the queried point. Above the fork aim into
        // the wider opening, below it keep a body in its own channel.
        public Vector3 Current(Vector3 point)
        {
            float x = point.x, z = point.z;
            if (!isActiveAndEnabled || z < Source - 1.7f || z > Mouth || Abs(x+5f) > 5.2f) return Vector3.zero;
            float edge = Blend(0, .47f, Margin(x,z));
            if (edge <= 0f) return Vector3.zero;
            float split = Split;
            float side = x < Centre(z) ? -1f : 1f;
            float diverge = Blend(14.8f, 15.9f, z);
            float choice = Lerp(Clamp(split * 2.7f,-1,1), side, diverge);
            float look = z + 1.25f;
            float aim = Centre(look) + choice * Fork(look);
            float strength = Lerp(1f, 1f + .77f * side * split, Blend(15.1f, 17.1f, z));
            float run = Blend(Source-1.6f,Source,z) * Blend(22.65f,20.15f,z);
            return new Vector3(Clamp((aim - x) * 1.12f, -1.36f, 1.36f), 0, 1).normalized
                * (speed * edge * strength * run);
        }

        // Include the dry bar and feather out across the outer banks.
        internal float ForkProximity(Vector3 point)
        {
            float z = point.z;
            if (z < Source - 4.5f || z > Mouth + 1f || Abs(point.x+5f) > 7f) return 0f;
            float beyond = Abs(point.x - Centre(z)) - Fork(z) - Width(z);
            // The large lift is only needed when wading behind a floating prop.
            // From the bar and the shoals keep the far player in frame too.
            float approach = Blend(Source-4.5f,Source+.1f,z);
            float downstream = 1f - .62f * Blend(14f,22f,z);
            return approach * downstream * Blend(Mouth+1f,Mouth-1.6f,z) * Blend(2.4f,0f,beyond);
        }

        internal void Wade(Vector3 foot, ref Vector3 target, ref float acceleration)
        {
            if (foot.y > .05f || foot.y < Sea - .4f || foot.z < 9f || foot.z > Mouth) return;
            Vector3 flow = Current(foot);
            if (flow.sqrMagnitude < .001f) return;
            float weight = Blend(0, .34f, Level(foot.z) - foot.y);
            target = target * (1f - wadeDrag * weight) + flow * (playerDrift * weight);
            acceleration *= 1f - .52f * weight;
        }

        // Applied by the server only. No joints, parenting, gravity toggles
        // or remembered buoyancy on pickup, release, respawn or disconnect.
        internal void Float(Rigidbody body, Bounds hull)
        {
            Vector3 p = hull.center;
            if (p.z < 9 || p.z > Mouth || Abs(p.x + 5f) > 5.2f) return;
            float immersion = Level(p.z) - hull.min.y;
            if (!isActiveAndEnabled || immersion <= 0f || Margin(p.x,p.z) <= 0 || p.y < Bed(p.x,p.z) - .24f) return;
            Vector3 flow = Current(p);
            if (flow.sqrMagnitude < .002f && body.IsSleeping()) return;
            Vector3 v = body.linearVelocity;
            float draft = Clamp(hull.size.y * (.20f + .13f * body.mass), .075f, .26f);
            float submerged = Clamp01(immersion / draft);
            float lift = -Physics.gravity.y + (immersion - draft) * 72f - v.y * 11.5f;
            Vector3 pull = (flow - new Vector3(v.x, 0, v.z)) * (propResponse / Sqrt(Max(.45f, body.mass)));
            pull.y = Clamp(lift, -7, 42);
            body.AddForce(pull * submerged, ForceMode.Acceleration);
            body.AddTorque(-body.angularVelocity * (3.4f * submerged), ForceMode.Acceleration);
        }

        internal void Resist(Rigidbody body, float radius)
        {
            Vector3 p = body.position;
            if (!isActiveAndEnabled || p.z < 9 || p.z > Mouth) return;
            float wet = Blend(0,.35f,Level(p.z) - p.y + radius);
            if (wet <= 0f || Margin(p.x,p.z) <= 0f) return;
            Vector3 v = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
            body.AddForce((Current(p) * .13f - v) * (wet * stoneResistance), ForceMode.Acceleration);
            body.AddTorque(-body.angularVelocity * (wet * stoneResistance), ForceMode.Acceleration);
        }

        // Rendering uses local poses. NetworkTransform already sends all
        // moving bodies. The shader never drives simulation.
        readonly List<Transform> _waders = new(8);
        readonly Vector4[] _rings = new Vector4[8];
        static readonly int Rings = Shader.PropertyToID("_Rings");
        static readonly int Stream = Shader.PropertyToID("_Stream");
        MaterialPropertyBlock _block;
        Vector2 _phase;

        internal void Track(Transform actor)
        {
            if (actor.TryGetComponent<RollingStone>(out var stone)) _stone = stone;
            if (!_waders.Contains(actor)) _waders.Add(actor);
        }

        internal void Forget(Transform actor)
        {
            if (_stone && actor == _stone.transform) _stone = null;
            _waders.Remove(actor);
        }

        void LateUpdate()
        {
            if (!water || !water.isVisible) return;
            _block ??= new MaterialPropertyBlock();
            int count = 0;
            foreach (var actor in _waders)
            {
                if (!actor || count == _rings.Length) continue;
                Vector3 p = actor.position;
                if (p.z < 9 || p.z > Mouth || Margin(p.x,p.z) < -.5f) continue;
                bool rock = _stone && actor == _stone.transform;
                float r = rock ? .91f : actor.TryGetComponent<Player.PlayerMovement>(out _) ? 1f : .23f;
                if (p.y - r > Level(p.z) + .015f || p.y < Level(p.z) - .55f) continue;
                _rings[count++] = new Vector4(p.x,p.z,rock ? .74f : r == 1f ? .34f : .18f,1);
            }
            float split = Split;
            _phase += new Vector2(1f - .77f * split, 1f + .77f * split) * (Time.deltaTime * speed);
            _block.SetVector(Stream,new Vector4(_phase.x,_phase.y,split,count));
            _block.SetVectorArray(Rings,_rings);
            water.SetPropertyBlock(_block);
        }
    }
}
