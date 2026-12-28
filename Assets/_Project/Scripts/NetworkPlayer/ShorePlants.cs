using System.Collections.Generic;
using SporeSlop.Genetics;
using SporeSlop.Player;
using UnityEngine;
using Plant = SporeSlop.NetworkPlay.PlantMesh.Plant;
using Kind = SporeSlop.NetworkPlay.PlantMesh.Kind;

namespace SporeSlop.NetworkPlay
{
    // Local presentation of already replicated motion. No extra colliders or network objects.
    [DisallowMultipleComponent]
    public sealed class ShorePlants : MonoBehaviour
    {
        [SerializeField] MeshFilter fronds, flowers, crown;
        [SerializeField] AudioClip rustle;
        [SerializeField] Shader breezeShader;
        [SerializeField, Range(0f, 5f)] float breezeDegrees = 2.4f;
        [SerializeField, Range(.25f, 1f)] float brushRadius = .52f;
        [SerializeField, Range(0, .5f)] float plateReach = .19f;
        [SerializeField, Range(.2f, 3f)] float stoneRecovery = 1.25f;
        [SerializeField, Range(.5f, 3f)] float tailRadius = 1.78f;
        [SerializeField, Range(5f, 80f)] float gustBend = 52f;

        sealed class Contact
        {
            internal Transform Body;
            internal Vector3 Previous;
            internal NetworkGenes Player;
            internal RollingStone Stone;
            internal bool Wildlife;
        }

        readonly List<Contact> _sources = new(5);
        readonly List<Plant> _plants = new();
        readonly List<PlantMesh> _meshes = new(3);
        PlantEffects _effects;
        Unity.Netcode.NetworkManager _network;
        float _nextSound;

        void OnEnable()
        {
            if (!fronds || !flowers || !crown) return;
            _network = GetComponent<Unity.Netcode.NetworkManager>();
            // Pollen shares the original palette, without the wind vertex streams.
            _effects = new PlantEffects(flowers, rustle);
            _meshes.Add(new PlantMesh(fronds, Kind.Fan, _plants, breezeShader));
            _meshes.Add(new PlantMesh(flowers, Kind.Flower, _plants, breezeShader));
            _meshes.Add(new PlantMesh(crown, Kind.Crown, _plants, breezeShader));
        }

        internal void Track(NetworkGenes actor) => _sources.Add(new Contact
        {
            Body = actor.transform, Previous = actor.transform.position, Player = actor
        });

        internal void TrackAnimal(Transform animal) => _sources.Add(new Contact
        {
            Body = animal, Previous = animal.position, Wildlife = true
        });

        internal void Track(RollingStone stone) => _sources.Add(new Contact
        {
            Body = stone.transform, Previous = stone.transform.position, Stone = stone
        });

        internal void Forget(Transform body)
        {
            for (int i = _sources.Count - 1; i >= 0; --i)
                if (_sources[i].Body == body) _sources.RemoveAt(i);
        }

        void OnDisable()
        {
            foreach (var mesh in _meshes) mesh.Release();
            _meshes.Clear();
            _plants.Clear();
            _effects?.Release();
            _effects = null;
        }

        internal void ResetPlants()
        {
            foreach (var contact in _sources)
                if (contact.Body) contact.Previous = contact.Body.position;
            foreach (var p in _plants)
            {
                p.Bend = p.Velocity = p.Pressure = Vector3.zero;
                p.NextPollen = p.Flattened = p.Delay = 0;
                p.Pulse = Vector3.zero;
                p.Shaken = false;
            }
            foreach (var mesh in _meshes) mesh.Render();
            _effects?.Clear();
            _nextSound = 0;
        }

        internal void Pulse(MutationActions actor, MutationAction action, Vector3 origin, Vector3 forward)
        {
            if (!isActiveAndEnabled) return;
            bool wind = action == MutationAction.Sneeze;
            foreach (var p in _plants)
            {
                Vector3 contact = p.Root + Vector3.up * Mathf.Min(1.2f, p.Height * .72f);
                Vector3 radial = p.Root - origin;
                float distance = radial.magnitude;
                if (wind)
                {
                    if (!actor.InGust(origin, forward, contact)) continue;
                }
                else if (distance > tailRadius ||
                    Physics.Linecast(origin + Vector3.up * .32f, contact, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore)) continue;

                radial.y = 0;
                var direction = wind ? forward : radial.sqrMagnitude > .001f ? radial.normalized : forward;
                float power = wind ? gustBend : 66f * (1f - .65f * distance / tailRadius);
                if (p.Pulse == Vector3.zero) p.Delay = distance / (wind ? 15f : 24f);
                p.Pulse += direction * power;
            }
        }

        void Disturb(Plant p, Vector3 heading, float strength)
        {
            if (p.Type == Kind.Flower && strength > .38f && Time.time >= p.NextPollen)
            {
                _effects.Scatter(p.Tip, heading, strength);
                p.NextPollen = Time.time + 1.15f;
            }
            if (Time.time < _nextSound || strength < .16f) return;
            _effects.Play(p.Root, strength);
            _nextSound = Time.time + .32f;
        }

        void Brush(Contact source, float dt)
        {
            var now = source.Body.position;
            var from = source.Previous;
            source.Previous = now;
            bool stone = source.Stone != null;
            if (!stone && !source.Player && !source.Wildlife) return;
            bool plates = source.Player && source.Player.HasReefPlates;
            float radius = stone ? source.Stone.Radius : brushRadius + (plates ? plateReach : 0f);
            float bottom = stone ? now.y - radius : source.Wildlife ? now.y : source.Player.Feet.y;
            var travel = now - from;
            if (travel.sqrMagnitude > 4f) travel = Vector3.zero; // Respawn or recovery from the sea.
            float fall = Mathf.Clamp01(-travel.y / (dt * 9f));
            travel.y = 0f;
            float lengthSq = travel.sqrMagnitude;
            float speed = Mathf.Clamp01(Mathf.Sqrt(lengthSq) / (dt * (stone ? 3f : 7f)));
            var heading = travel.normalized;
            // Most roots are on another part of the island. Bound the full
            // swept segment, including the largest possible plant radius.
            Vector3 start = now - travel;
            float reach = radius + .38f;
            float minX = Mathf.Min(now.x, start.x) - reach, maxX = Mathf.Max(now.x, start.x) + reach;
            float minZ = Mathf.Min(now.z, start.z) - reach, maxZ = Mathf.Max(now.z, start.z) + reach;
            foreach (var p in _plants)
            {
                if (p.Root.x < minX || p.Root.x > maxX || p.Root.z < minZ || p.Root.z > maxZ) continue;
                float dy = bottom - p.Root.y;
                if (dy < -.42f || dy > p.Height + .08f) continue;
                var offset = p.Root - now;
                offset.y = 0;
                float extent = radius + Mathf.Min(.38f, p.Height * .32f);
                if (lengthSq > .000001f)
                    offset += travel * Mathf.Clamp01(-Vector3.Dot(offset, travel) / lengthSq);
                if (offset.sqrMagnitude >= extent * extent) continue;
                float depth = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(radius * .52f, extent, offset.magnitude));
                var direction = offset.normalized;
                if (speed > .03f)
                {
                    var side = direction - Vector3.Dot(direction, heading) * heading;
                    direction = (side * (stone ? .42f : 1.45f) + heading).normalized;
                }
                else if (p.Bend.sqrMagnitude > .1f && stone) direction = p.Bend.normalized;
                if (direction == Vector3.zero) direction = Vector3.right;
                float pressure = stone ? 82f : (18f + 32f * speed + 18f * fall + (plates ? 10f : 0f));
                if (stone && depth > .36f) p.Flattened = stoneRecovery * depth;
                p.Pressure += direction * (depth * pressure);
                p.Active = true;
            }
        }

        static float Frequency(Plant p) => p.Type == Kind.Crown ? 6f : p.Type == Kind.Flower ? 13f : 19f;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _plants.Count == 0) return;
            foreach (var source in _sources)
                if (source.Body && source.Body.gameObject.activeInHierarchy) Brush(source, dt);

            foreach (var p in _plants)
            {
                if (p.Pulse != Vector3.zero && (p.Delay -= dt) <= 0f)
                {
                    p.Velocity += p.Pulse * (Frequency(p) * 1.9f);
                    Disturb(p, p.Pulse.normalized, 1f);
                    p.Pulse = Vector3.zero;
                    p.Active = true;
                }
                if (!p.Active) continue;
                bool touching = p.Pressure.sqrMagnitude > .01f;
                if (!touching) p.Shaken = false;
                Vector3 target = Vector3.ClampMagnitude(p.Pressure, 82f);
                p.Pressure = Vector3.zero;
                if (p.Flattened > 0f)
                {
                    p.Flattened = Mathf.Max(0f, p.Flattened - dt);
                    float hold = 67f * Mathf.SmoothStep(0, 1, p.Flattened / stoneRecovery);
                    if (target.sqrMagnitude < hold * hold) target = p.Bend.normalized * hold;
                }
                float frequency = Frequency(p);
                float limit = p.Type == Kind.Crown ? 8f : 84f;
                if (p.Type == Kind.Crown) target *= .09f;
                // Small integration steps keep fast blades stable through frame hitches.
                float remaining = Mathf.Min(.16f, dt);
                while (remaining > 0f)
                {
                    float step = Mathf.Min(1f / 100f, remaining);
                    p.Velocity += ((target - p.Bend) * frequency - p.Velocity * 1.15f) * (frequency * step);
                    p.Bend = Vector3.ClampMagnitude(p.Bend + p.Velocity * step, limit);
                    remaining -= step;
                }
                // The first sample of a remote contact can just graze a leaf.
                // Wait for a visible bend, then shed pollen only once per pass.
                if (touching && !p.Shaken && p.Bend.sqrMagnitude >= 14f * 14f)
                {
                    p.Shaken = true;
                    Disturb(p, p.Bend.normalized, Mathf.Lerp(.45f, 1f, target.magnitude / 82f));
                }
                if (target.sqrMagnitude < .01f && p.Bend.sqrMagnitude < .01f && p.Velocity.sqrMagnitude < 1f)
                    p.Bend = p.Velocity = Vector3.zero;
            }
            // Wrap in double precision before sending the same eight-second cycle to each batch.
            Vector4 wind = Vector4.zero;
            if (breezeDegrees > 0f && _network.IsListening)
                wind = new Vector4((float)((_network.ServerTime.Time + 2.0) % 8.0), breezeDegrees * Mathf.Deg2Rad, 0, 0);
            foreach (var mesh in _meshes)
            {
                mesh.SetWind(wind);
                mesh.Render();
            }
        }
    }
}
