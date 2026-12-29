using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // Host-only interaction queries. A client never supplies the target, distance, or outcome.
    [DisallowMultipleComponent]
    public sealed class ShoreReactions : MonoBehaviour
    {
        [SerializeField] CollectorCrab crabPrefab;
        [SerializeField] Bodun bodunPrefab;
        readonly List<ShoreAnimal> _residents = new();
        internal IReadOnlyList<ShoreAnimal> Residents => _residents;

        internal void Populate(Transform habitats)
        {
            if (!habitats) return;
            Physics.SyncTransforms();
            var zones = habitats.GetComponentsInChildren<AnimalHabitat>();
            var placed = new int[zones.Length];
            var supports = crabPrefab.DenSupports();
            // Reserve authored homes across the whole map before filling gaps.
            for (int i = 0; i < zones.Length; ++i)
                if (zones[i].isActiveAndEnabled)
                    placed[i] = Place(zones[i], zones[i].Anchors(), zones[i].Count, null);
            for (int i = 0; i < zones.Length; ++i)
            {
                var zone = zones[i];
                if (!zone.isActiveAndEnabled || placed[i] == zone.Count) continue;
                placed[i] += Place(zone, zone.AutomaticHomes(), zone.Count - placed[i], supports);
                if (placed[i] < zone.Count)
                    Debug.LogWarning($"{zone.name}: placed {placed[i]}/{zone.Count} {zone.Kind}. Check flat ground, spacing and area size.", zone);
            }

            // All solid shelters must be present before sampling shore clearance.
            Physics.SyncTransforms();
            var beaches = new Dictionary<AnimalHabitat, CrabShore>();
            var orchard = GetComponent<SaltOrchard>();
            foreach (var animal in _residents)
            {
                if (animal is CollectorCrab crab)
                {
                    var zone = crab.Habitat;
                    if (!beaches.TryGetValue(zone, out var beach))
                    {
                        beach = new CrabShore(zone.Center, zone.Size, zone.Heading);
                        beaches.Add(zone, beach);
                    }
                    crab.SetBeach(orchard, beach);
                }
                animal.NetworkObject.Spawn();
            }
        }

        int Place(AnimalHabitat zone, IEnumerable<Pose> candidates, int remaining, Vector3[] supports)
        {
            ShoreAnimal prefab = zone.Kind == AnimalHabitat.Species.Crab ? crabPrefab : bodunPrefab;
            int placed = 0;
            foreach (var home in candidates)
            {
                if (!zone.ContainsHome(home.position) || !RoomFor(prefab, home)) continue;
                // Explicit homes may intentionally put the sounding rock outside the walking area.
                if (supports != null && prefab == crabPrefab && !FitsDen(zone, home, supports)) continue;
                var animal = Instantiate(prefab, home.position, home.rotation);
                animal.Habitat = zone;
                _residents.Add(animal);
                if (++placed == remaining) break;
            }
            return placed;
        }

        bool FitsDen(AnimalHabitat zone, Pose home, Vector3[] supports)
        {
            var rock = home.position + home.rotation * crabPrefab.StoneOffset;
            if (!zone.ContainsHome(rock) || !OnGround(rock)) return false;
            foreach (var support in supports)
                if (!OnGround(home.position + home.rotation * support)) return false;
            return true;
        }

        bool RoomFor(ShoreAnimal prefab, Pose home)
        {
            foreach (var other in _residents)
            {
                var delta = home.position - other.transform.position;
                if (Mathf.Abs(delta.y) > 4f) continue;
                float spacing = prefab is CollectorCrab || other is CollectorCrab ? 6f : 2f;
                if (delta.sqrMagnitude < spacing * spacing) return false;
            }
            return OnGround(home.position);
        }

        static bool OnGround(Vector3 at)
        {
            return Physics.Raycast(at + Vector3.up * 5f, Vector3.down, out var ground,
                       5.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                   && !ground.rigidbody && ground.collider is not CharacterController
                   && ground.normal.y > .7f && Mathf.Abs(ground.point.y - at.y) < .055f;
        }

        internal void Clear()
        {
            foreach (var animal in _residents)
                if (animal && animal.IsSpawned) animal.NetworkObject.Despawn();
            _residents.Clear();
        }

        internal void Restart()
        {
            foreach (var animal in _residents)
                if (animal && animal.IsSpawned) animal.RestartAnimal();
        }

        internal ShoreAnimal Find(NetworkObject player, Vector3 forward, bool feeding)
        {
            ShoreAnimal best = null;
            float distance = float.PositiveInfinity;
            foreach (var animal in _residents)
            {
                if (!animal || !animal.IsSpawned) continue;
                var grip = animal.Catchable;
                if (feeding ? !animal.AcceptsFood : !grip) continue;
                if (!animal.InReach(player, forward, feeding ? animal.FeedingReach : grip.Reach)) continue;
                float d = (animal.Position - player.transform.position).sqrMagnitude;
                if (d >= distance) continue;
                best = animal;
                distance = d;
            }
            return best;
        }

        internal bool ShellLanded(Vector3 point, bool first)
        {
            foreach (var animal in _residents)
            {
                if (animal is not CollectorCrab crab || !crab || !crab.IsSpawned || !crab.OnStone(point)) continue;
                if (first) crab.Hear(point);
                return true;
            }
            return false;
        }
    }
}
