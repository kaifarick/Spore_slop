#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        Component[] Residents(string type) => _network.SpawnManager.SpawnedObjects.Values
            .OrderBy(o => o.NetworkObjectId).Select(o => o.GetComponent(type)).Where(c => c).ToArray();

        Transform HabitatGroup => _scene.GetRootGameObjects().Single(r => r.name == "Animal habitats").transform;

        IEnumerator LeaveMap()
        {
            _network.Shutdown();
            yield return Until(() => !_network.IsListening && !_network.ShutdownInProgress, "Returned to lobby");
            yield return null;
        }

        IEnumerator HostMap()
        {
            Assert.That(_network.StartHost(), Is.True);
            yield return Until(() => _network.LocalClient?.PlayerObject != null, "Rejoin the populated map");
            _player = _network.LocalClient.PlayerObject.gameObject;
            yield return null;
        }

        [UnityTest]
        public IEnumerator HabitatTwoOfEachOnTheOriginalMap()
        {
            yield return LeaveMap();
            foreach (Transform marker in HabitatGroup)
            {
                using var settings = new SerializedObject(marker.GetComponent("AnimalHabitat"));
                settings.FindProperty("count").intValue = 2;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            yield return HostMap();
            var crabs = Residents("CollectorCrab");
            Assert.That(Residents("Bodun").Length, Is.EqualTo(2));
            Assert.That(crabs.Length, Is.EqualTo(2));
            foreach (var crab in crabs)
            {
                var grid = crab.GetType().GetField("_shore", NonPublic).GetValue(crab);
                Assert.That(grid.GetType().GetMethod("Contains", NonPublic).Invoke(grid, new object[] { crab.transform.position }),
                    Is.True, $"Home on dry ground at {crab.transform.position}");
            }
            yield return PickSnack();
            var target = crabs[1];
            var at = Field<Vector3>(target, "Position");
            PlacePlayer(at - target.transform.forward * 1.46f + Vector3.up * 1.04f, target.transform.forward);
            yield return PushTicks(8);
            Grab();
            Assert.That(Field<bool>(target, "Calm"), Is.True);
            Assert.That(Field<bool>(crabs[0], "Calm"), Is.False);
        }

        [UnityTest]
        public IEnumerator HabitatOvercrowdingDoesNotStackOrDuplicateAnimals()
        {
            yield return LeaveMap();
            HabitatGroup.Find("Crab").gameObject.SetActive(false);
            using (var settings = new SerializedObject(HabitatGroup.Find("Bodun").GetComponent("AnimalHabitat")))
            {
                settings.FindProperty("count").intValue = 3;
                settings.FindProperty("size").vector2Value = new Vector2(2, 2);
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            LogAssert.Expect(LogType.Warning, "Bodun: placed 1/3 Bodun. Check flat ground, spacing and area size.");
            yield return HostMap();
            Assert.That(Residents("CollectorCrab"), Is.Empty);
            Assert.That(Residents("Bodun").Length, Is.EqualTo(1));
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            Assert.That(Residents("Bodun").Length, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator HabitatMultipleZonesHaveIndependentCrabsAndGrazers()
        {
            yield return LeaveMap();
            var group = HabitatGroup;
            var floor = new GameObject("Habitat test ground").AddComponent<BoxCollider>();
            floor.transform.position = new Vector3(80, 3.5f, 60);
            floor.size = new Vector3(56, 1, 42);
            var beach = Object.Instantiate(group.Find("Crab"), group);
            beach.SetPositionAndRotation(new Vector3(68, 4, 60), Quaternion.Euler(0, 90, 0));
            using (var settings = new SerializedObject(beach.GetComponent("AnimalHabitat")))
            {
                settings.FindProperty("count").intValue = 2;
                settings.FindProperty("size").vector2Value = new Vector2(18, 19);
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            // Simulate a map builder creating a second pasture before the outing.
            var meadow = new GameObject("Second pasture").transform;
            meadow.SetParent(group, false);
            meadow.position = new Vector3(93, 4, 60);
            var zone = meadow.gameObject.AddComponent(beach.GetComponent("AnimalHabitat").GetType());
            var kind = System.Enum.Parse(zone.GetType().GetNestedType("Species"), "Bodun");
            zone.GetType().GetMethod("Configure").Invoke(zone, new object[] { kind, 2, new Vector2(16, 16), Vector2.zero });
            var spot = new GameObject("Manual home").transform;
            spot.SetParent(meadow, false);
            spot.localPosition = new Vector3(5, 0, 3);
            spot.localRotation = Quaternion.Euler(0, 50, 0);
            var disabled = Object.Instantiate(meadow, group);
            disabled.gameObject.SetActive(false);
            yield return HostMap();
            var crabs = Residents("CollectorCrab");
            var rams = Residents("Bodun");
            Assert.That(crabs.Length, Is.EqualTo(3));
            Assert.That(rams.Length, Is.EqualTo(3));
            var all = crabs.Concat(rams).ToArray();
            Assert.That(all.Select(c => Field<ulong>(c, "NetworkObjectId")).Distinct().Count(), Is.EqualTo(6));
            Assert.That(all.Select(c => c.transform.position).Distinct().Count(), Is.EqualTo(6));
            var visitors = crabs.Where(c => c.transform.position.y > 3).ToArray();
            var one = visitors.Single(c => c.transform.position == beach.position);
            var two = visitors.Single(c => c != one);
            var grids = one.GetType().GetField("_beach", NonPublic);
            Assert.That(grids.GetValue(one), Is.SameAs(grids.GetValue(two)));
            Assert.That(grids.GetValue(one), Is.Not.SameAs(grids.GetValue(crabs.Single(c => c.transform.position.y < 3))));
            foreach (var crab in visitors)
                Assert.That(crab.transform.Find("Den/Cave").GetComponents<BoxCollider>().Length, Is.EqualTo(4));
            string State(Component c) => Field<object>(c, "Phase").ToString();
            var ram = rams.Single(c => c.transform.position == spot.position);
            Assert.That(Vector3.Dot(ram.transform.forward, spot.forward), Is.GreaterThan(.999f));
            Assert.That(rams.Any(c => c.transform.position == meadow.position), Is.True);

            PlacePlayer(two.transform.position - beach.forward * 1.21f + Vector3.up * 1.04f, beach.forward);
            yield return PushTicks(8);
            Grab();
            yield return Until(() => State(two) == "Held", "Picked the second beach's roaming crab");
            var rock = one.transform.Find("Den/Sounding rock");
            var wildlife = Nest().GetComponent("ShoreReactions");
            var heard = wildlife.GetType().GetMethod("ShellLanded", NonPublic).Invoke(wildlife, new object[] { rock.position, true });
            Assert.That(heard, Is.True);
            Assert.That(State(one), Is.EqualTo("Listen"));
            Assert.That(State(two), Is.EqualTo("Held"));
            Assert.That(crabs.Count(c => State(c) == "Listen"), Is.EqualTo(1));
            var run = Nest().GetComponent("NetworkForage");
            void Restart() => run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            Restart();
            Assert.That(crabs.All(c => State(c) == "Home"), Is.True);
            foreach (var crab in crabs)
                Assert.That(Field<ulong>(crab.transform.Find("Crab grip").GetComponent("NetworkGrabbable"),
                    "HolderClientId"), Is.EqualTo(ulong.MaxValue));

            PlacePlayer(spot.position + spot.forward * 1.65f + Vector3.up * 1.08f, -spot.forward);
            yield return Until(() => State(ram) == "Warn", "Only the nearby grazer reacts");
            Assert.That(rams.Count(c => State(c) == "Warn"), Is.EqualTo(1));
            Restart();
            Assert.That(Residents("Bodun"), Is.EquivalentTo(rams));
            Assert.That(Residents("CollectorCrab"), Is.EquivalentTo(crabs));
            foreach (var animal in all)
                Assert.That(Vector3.Distance(Field<Vector3>(animal, "Position"), animal.transform.position), Is.LessThan(.01f));
        }

        [UnityTest]
        public IEnumerator HabitatMoveAndRotateBothHomesBeforeHosting()
        {
            // Re-open the session with a different layout in this test scene only.
            yield return LeaveMap();
            var group = HabitatGroup;
            var crabHome = group.Find("Crab");
            var ramHome = group.Find("Bodun");
            var floor = new GameObject("Habitat test ground").AddComponent<BoxCollider>();
            floor.transform.position = new Vector3(80, 3.5f, 60);
            floor.size = new Vector3(46, 1, 38);
            crabHome.SetPositionAndRotation(new Vector3(90, 4, 60), Quaternion.Euler(0, 90, 0));
            ramHome.SetPositionAndRotation(new Vector3(70, 4, 60), Quaternion.Euler(0, -35, 0));
            void Resize(Transform home, Vector2 size)
            {
                using var settings = new SerializedObject(home.GetComponent("AnimalHabitat"));
                settings.FindProperty("size").vector2Value = size;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            Resize(crabHome, new Vector2(14, 6));
            Resize(ramHome, new Vector2(4, 6));
            yield return HostMap();
            Assert.That(Vector3.Distance(CrabAt, crabHome.position), Is.LessThan(.01f));
            Assert.That(Vector3.Distance(RamAt, ramHome.position), Is.LessThan(.01f));
            var den = Crab.transform.Find("Den");
            foreach (string part in new[] { "Cave", "Sounding rock", "Cache0", "Cache5" })
            {
                var t = den.Find(part);
                Assert.That(Vector3.Distance(t.position, crabHome.TransformPoint(t.localPosition)), Is.LessThan(.01f), part);
            }

            var shore = Crab.GetType().GetField("_shore", NonPublic).GetValue(Crab);
            var contains = shore.GetType().GetMethod("Contains", NonPublic);
            bool Dry(Vector3 local) => (bool)contains.Invoke(shore, new object[] { crabHome.TransformPoint(local) });
            Assert.That(Dry(new Vector3(-7, 0, 0)), Is.True, "Long axis follows the den");
            Assert.That(Dry(new Vector3(0, 0, -6)), Is.False, "Short axis ends before the edge of the floor");
            var rock = den.Find("Sounding rock");
            Crab.GetType().GetMethod("Hear", NonPublic).Invoke(Crab, new object[] { rock.position });
            CheckQuiet();
            Assert.That(CrabState, Is.EqualTo("Home"), "A stone outside the resized beach cannot call the crab");

            PlacePlayer(ramHome.position + ramHome.forward * 1.65f + Vector3.up * 1.08f, -ramHome.forward);
            yield return Until(() => RamPhase == "Warn", "The moved grazer notices a visitor");
            PlacePlayer(ramHome.position + ramHome.right * 4f + Vector3.up * 1.08f, -ramHome.right);
            yield return Until(() => RamPhase == "Rush", "Charge across the short pasture");
            var end = ramHome.InverseTransformPoint(Field<Vector3>(Ram, "Destination"));
            Assert.That(end.z, Is.EqualTo(3f).Within(.02f));
            Assert.That(Mathf.Abs(end.x), Is.LessThan(.02f));
            yield return Until(() => RamPhase == "Graze", "Back to the new home");
            Assert.That(Vector3.Distance(RamAt, ramHome.position), Is.LessThan(.01f));
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            yield return PushTicks(2);
            Assert.That(Vector3.Distance(CrabAt, crabHome.position), Is.LessThan(.01f));
            Assert.That(Vector3.Distance(RamAt, ramHome.position), Is.LessThan(.01f));
        }

        [UnityTest]
        public IEnumerator BodunLethalContactUsesNormalRebirth()
        {
            var original = _network.LocalClient.PlayerObject;
            var vitals = _player.GetComponent("CreatureVitals");
            vitals.GetType().GetMethod("ApplyDamage", NonPublic).Invoke(vitals,
                new object[] { Value(vitals, "Health") - 5f });
            yield return Provoke();
            PlacePlayer(Lane(2.26f, 1.08f), Vector3.back);
            yield return Until(() => RamPhase == "Rush", "A warning cannot kill");
            Assert.That(Value(vitals, "Health"), Is.EqualTo(5f));
            yield return Until(() => _network.LocalClient.PlayerObject != null &&
                _network.LocalClient.PlayerObject != original, "The nest replaces the dead player");
            _player = _network.LocalClient.PlayerObject.gameObject;
            var next = _player.GetComponent("CreatureVitals");
            yield return PushTicks(8);
            Assert.That(Value(next, "Health"), Is.EqualTo(Value(next, "MaxHealth")));
        }

        [UnityTest]
        public IEnumerator BodunOnlyDamagesDuringRushEvenOnFlankContact()
        {
            var vitals = _player.GetComponent("CreatureVitals");
            float hp = Value(vitals, "Health");
            var dir = (OrchardLane - Pasture).normalized;
            var flank = Vector3.Cross(Vector3.up, dir) * .55f - dir * .18f;
            void Touch() => PlacePlayer(RamAt + flank + Vector3.up * 1.08f, -flank);
            Touch();
            yield return PushTicks(6);
            Assert.That(Value(vitals, "Health"), Is.EqualTo(hp), "Contact while grazing is safe");
            PlacePlayer(Lane(1.7f, 1.08f), -dir);
            yield return Until(() => RamPhase == "Warn", "Warning");
            Touch();
            yield return PushTicks(12);
            Assert.That(RamPhase, Is.EqualTo("Warn"));
            Assert.That(Value(vitals, "Health"), Is.EqualTo(hp), "Wind-up is safe");
            yield return Until(() => RamPhase == "Snort", "The body touches the player during the charge");
            Assert.That(Value(vitals, "Health"), Is.EqualTo(hp - 10f));
            Touch();
            yield return PushTicks(18);
            Assert.That(Value(vitals, "Health"), Is.EqualTo(hp - 10f), "No damage during recovery");
            var net = _player.GetComponent("NetworkPlayerVitals");
            var reserves = (Vector3)net.GetType().GetMethod("ReadReserves").Invoke(net, null);
            Assert.That(reserves.z, Is.EqualTo(hp - 10f), "Owner receives the new health");
        }
    }
}
#endif
