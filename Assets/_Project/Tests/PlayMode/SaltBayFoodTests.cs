#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SporeSlop.Genetics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        NetworkObject[] Orchard() => _network.SpawnManager.SpawnedObjects.Values
            .Where(item => item.GetComponent("SaltNut") != null).ToArray();

        static T Field<T>(Component c, string property) =>
            (T)c.GetType().GetProperty(property).GetValue(c);

        Component Crab => Residents("CollectorCrab").Single();
        string CrabState => Field<object>(Crab, "Phase").ToString();
        Vector3 CrabAt => Field<Vector3>(Crab, "Position");

        void CheckQuiet()
        {
            Assert.That((bool)Crab.GetType().GetField("_pursuing", NonPublic).GetValue(Crab), Is.False,
                "Only a shell hitting the stone should initiate collection");
        }

        void GiveAction(MutationAction action)
        {
            var genes = _player.GetComponent("NetworkGenes");
            var rules = (DiploidGenome)genes.GetType().GetMethod("CreateRules", NonPublic).Invoke(genes, null);
            var trait = rules.Loci.Single(l => l.Action == action);
            Assert.That(genes.GetType().GetMethod("TryAbsorb", NonPublic).Invoke(genes,
                new object[] { trait, System.Array.Empty<LocusDefinition>() }), Is.True);
        }

        void FireAction(MutationAction action)
        {
            var genes = _player.GetComponent("NetworkGenes");
            genes.GetType().GetMethod("UseMutationRpc", NonPublic).Invoke(genes, new object[] { action });
        }

        IEnumerator PickSnack()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            var nuts = Orchard();
            Assert.That(nuts, Has.Length.EqualTo(2));
            yield return Until(() => nuts.All(n => Field<bool>(n.GetComponent("SaltNut"), "Ripe")), "Fruit ripens");
            yield return new WaitForSeconds(.65f);
            var snack = nuts.OrderBy(n => n.transform.position.x).First();
            var point = snack.transform.position;
            Assert.That(point.x, Is.EqualTo(-3.9f).Within(.35f));
            PlacePlayer(new Vector3(point.x, 1.05f, point.z + .7f), Vector3.back);
            var hint = _hud.Find("LedgeHint/Label").GetComponent<Text>();
            yield return Until(() => hint.text.Contains("Взять солёный орех"), "Approach prompt");
            Grab();
            yield return Until(() => hint.text.Contains("Съесть орех"), "Held nut prompt");
            Assert.That(snack.GetComponent<Rigidbody>().isKinematic, Is.True);
        }

        // Inspect the visible shell and the deformed palms. The disabled hull
        // and the hold point both keep the original position after eating.
        void CheckPawContact(NetworkObject item, string form)
        {
            var rig = _player.GetComponentInChildren<Animator>();
            var skin = rig.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled);
            var view = item.GetComponentInChildren<MeshFilter>();
            Assert.That(view.name, Is.EqualTo(form));
            var surface = view.sharedMesh.vertices;
            var baked = new Mesh();
            try
            {
                skin.BakeMesh(baked, true);
                var vertices = baked.vertices;
                foreach (var hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
                {
                    Vector3 wrist = rig.GetBoneTransform(hand).position;
                    float nearest = float.PositiveInfinity;
                    foreach (var vertex in vertices)
                    {
                        Vector3 point = skin.transform.TransformPoint(vertex);
                        if ((point - wrist).sqrMagnitude > .215f * .215f) continue;
                        Vector3 local = view.transform.InverseTransformPoint(point);
                        foreach (var p in surface)
                            nearest = Mathf.Min(nearest, (local - p).sqrMagnitude);
                        if (nearest < .0001f) break;
                    }
                    Assert.That(Mathf.Sqrt(nearest), Is.LessThan(.03f), $"{hand} near {form}");
                }
            }
            finally
            {
                Object.Destroy(baked);
            }
        }

        [UnityTest]
        public IEnumerator SaltBayBothPawsFollowNutShellAndSecondPickup()
        {
            yield return PickSnack();
            var nut = Orchard().Single(o => o.GetComponent<Rigidbody>().isKinematic);
            yield return new WaitForSeconds(.65f);
            CheckPawContact(nut, "Ripe");
            yield return PressEggKey(Key.Q);
            yield return new WaitForSeconds(.26f);
            CheckPawContact(nut, "Half");
            PlacePlayer(new Vector3(1f, 1.08f, -.75f), Vector3.right);
            var mover = _player.GetComponent("PlayerMovement");
            Drive(mover, Vector2.right);
            yield return Until(() => _player.transform.position.x > 2f, "Walk with the shell");
            CheckPawContact(nut, "Half");
            Drive(mover, Vector2.zero);
            yield return new WaitForSeconds(.4f);
            Grab();
            var body = nut.GetComponent<Rigidbody>();
            yield return new WaitForSeconds(.9f);
            Assert.That(body.isKinematic, Is.False);
            PlacePlayer(new Vector3(body.position.x, 1.08f, body.position.z - .65f), Vector3.forward);
            yield return new WaitForSeconds(.15f);
            Grab();
            yield return Until(() => body.isKinematic, "Pick the same shell up");
            yield return new WaitForSeconds(.65f);
            CheckPawContact(nut, "Half");
            Grab(true);
            yield return new WaitForFixedUpdate();
            Assert.That(nut.GetComponent<Collider>().enabled && !body.isKinematic);
        }

        [UnityTest]
        public IEnumerator SaltBayEatOnceAndRegrow()
        {
            var vitals = _player.GetComponent("CreatureVitals");
            vitals.GetType().GetMethod("AdjustSatiety").Invoke(vitals, new object[] { -75f });
            SetRate(Nest().GetComponent("SaltOrchard"), "growDelay", .4f);
            yield return PickSnack();
            var nut = Orchard().Single(o => o.GetComponent<Rigidbody>().isKinematic);
            var id = nut.NetworkObjectId;
            var whole = nut.GetComponent<MeshCollider>().sharedMesh;
            yield return PressEggKey(Key.Q);
            yield return PressEggKey(Key.Q);
            Assert.That(Value(vitals, "Satiety"), Is.EqualTo(60));
            Assert.That(Field<bool>(nut.GetComponent("SaltNut"), "IsShell"), Is.True);
            Assert.That(nut.NetworkObjectId, Is.EqualTo(id));
            Assert.That(nut.GetComponent<MeshCollider>().sharedMesh, Is.Not.SameAs(whole));
            Assert.That(nut.GetComponent<MeshCollider>().enabled, Is.False);
            Assert.That(nut.transform.Find("GripVisual/Half").gameObject.activeInHierarchy);
            Assert.That(Field<bool>(Nest().GetComponent("NetworkForage"), "JuiceTaken"), Is.False);
            Grab(true);
            yield return new WaitForFixedUpdate();
            Assert.That(nut.GetComponent<Rigidbody>().linearVelocity.magnitude, Is.GreaterThan(4));
            Assert.That(nut.GetComponent<MeshCollider>().enabled);
            yield return Until(() => Orchard().Count(n => Field<bool>(n.GetComponent("SaltNut"), "Ripe")) == 2,
                "Bush produces another edible nut without consuming the shell");
            Assert.That(Orchard(), Has.Length.EqualTo(3));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator SaltBayOnlyHolderCanEatAndWholeNutDoesNotCallCrab()
        {
            yield return PickSnack();
            var nut = Orchard().Single(o => o.GetComponent<Rigidbody>().isKinematic);
            var snack = nut.GetComponent("SaltNut");
            var partner = Object.Instantiate(_network.NetworkConfig.PlayerPrefab).GetComponent<NetworkObject>();
            partner.Spawn();
            var ate = snack.GetType().GetMethod("TryEat", NonPublic).Invoke(snack,
                new object[] { partner.GetComponent("PlayerGrab"), partner.GetComponent("CreatureVitals") });
            Assert.That(ate, Is.False);
            Assert.That(Field<bool>(snack, "Ripe"));
            partner.Despawn();

            var grab = (Behaviour)_player.GetComponent("PlayerGrab");
            grab.enabled = false;
            var body = nut.GetComponent<Rigidbody>();
            Assert.That(body.isKinematic, Is.False);
            Assert.That(nut.GetComponent<MeshCollider>().enabled);
            Assert.That(Field<ulong>(nut.GetComponent("NetworkGrabbable"), "HolderClientId"), Is.EqualTo(ulong.MaxValue));
            grab.enabled = true;
            body.position = new Vector3(17.3f, 1.8f, -.75f);
            body.linearVelocity = Vector3.down;
            yield return PressEggKey(Key.Q);
            yield return new WaitForSeconds(.85f);
            Assert.That(body.position.y, Is.LessThan(.95f));
            Assert.That(Field<bool>(snack, "Ripe"));
            CheckQuiet();
            var ridge = Orchard().Single(o => o != nut).transform.position;
            Assert.That(Vector3.Distance(ridge, new Vector3(22.35f, 2.2f, -1.15f)), Is.LessThan(.85f));
        }

        [UnityTest, Category("ActiveMutations")]
        public IEnumerator SaltBayMissCallsCrabAndShellCanBeReclaimed()
        {
            GiveAction(MutationAction.Sneeze);
            yield return PickSnack();
            var nut = Orchard().Single(o => o.GetComponent<Rigidbody>().isKinematic);
            var body = nut.GetComponent<Rigidbody>();
            var shell = nut.GetComponent("SaltNut");
            yield return PressEggKey(Key.Q);
            PlacePlayer(new Vector3(20.95f, 3.04f, -1.6f), Vector3.left);
            yield return new WaitForSeconds(.22f);
            Grab(true);
            yield return Until(() => CrabState == "Listen", "A missed throw from the east bank draws a reply");
            yield return Until(() => Field<bool>(shell, "InClaws"), "Crab takes the free shell");
            Assert.That(body.isKinematic && !nut.GetComponent<Collider>().enabled);
            PlacePlayer(CrabAt + new Vector3(0, 1.04f, -1.8f), Vector3.forward);
            yield return new WaitForSeconds(.1f);
            FireAction(MutationAction.Sneeze);
            Assert.That(CrabState, Is.EqualTo("Lift").Or.EqualTo("Retreat"));
            Assert.That(Field<bool>(shell, "InClaws"), "Defends its catch during a gust");
            yield return Until(() => CrabState == "Home", "Crab returns to the den");
            yield return new WaitForSeconds(.5f);
            Assert.That(Field<bool>(shell, "InClaws"), Is.False);
            Assert.That(body.isKinematic, Is.False);
            Assert.That(Vector3.Distance(body.position, new Vector3(18.47f, .65f, 4.93f)), Is.LessThan(.68f));
            PlacePlayer(body.position + new Vector3(0, .92f, -.65f), Vector3.forward);
            yield return new WaitForSeconds(.1f);
            Grab();
            Assert.That(Field<ulong>(nut.GetComponent("NetworkGrabbable"), "HolderClientId"), Is.EqualTo(_network.LocalClientId));
        }

        [UnityTest]
        public IEnumerator SaltBaySandIsQuietAndPlayersCanIntercept()
        {
            yield return PickSnack();
            var nut = Orchard().Single(o => o.GetComponent<Rigidbody>().isKinematic);
            var body = nut.GetComponent<Rigidbody>();
            yield return PressEggKey(Key.Q);
            PlacePlayer(new Vector3(17.3f, 1.53f, 2.1f), Vector3.forward);
            yield return new WaitForSeconds(.18f);
            Grab();
            yield return new WaitForSeconds(.86f);
            Assert.That(body.position.y, Is.LessThan(.9f));
            CheckQuiet();
            body.position = new Vector3(17.3f, 1.8f, -.75f);
            body.linearVelocity = Vector3.down;
            body.angularVelocity = Vector3.zero;
            yield return Until(() => CrabState == "Listen", "Two clicks at impact");
            PlacePlayer(new Vector3(17.3f, 1.54f, -1.37f), Vector3.forward);
            yield return new WaitForSeconds(.11f);
            Grab();
            Assert.That(body.isKinematic, Is.True);
            yield return Until(() => CrabState == "Puzzled", "Claws close on air");
            yield return Until(() => CrabState == "Home", "Empty-handed recovery");
            Assert.That(Field<ulong>(nut.GetComponent("NetworkGrabbable"), "HolderClientId"), Is.EqualTo(_network.LocalClientId));
            Grab();
            body.position = Vector3.down * 8;
            yield return Until(() => body.position.y > 0, "Sea recovery");
            Assert.That(Field<bool>(nut.GetComponent("SaltNut"), "IsShell"));
            Assert.That(Orchard(), Does.Contain(nut));
        }

        [UnityTest]
        public IEnumerator SaltBayWalksOnDrySandAndCanRouteAroundDen()
        {
            var start = CrabAt;
            var shore = Crab.GetType().GetField("_shore", NonPublic).GetValue(Crab);
            var contains = shore.GetType().GetMethod("Contains", NonPublic);
            Assert.That(contains.Invoke(shore, new object[] { start }), Is.True);
            Assert.That(contains.Invoke(shore, new object[] { start + Vector3.left * 30f }), Is.False,
                "A distant drop at beach height must not send the collector across the island");
            var next = shore.GetType().GetMethod("Next", NonPublic);
            Vector3 Step(Vector3 from, Vector3 to) =>
                (Vector3)next.Invoke(shore, new object[] { from, to });
            var point = start;
            var goal = start + Vector3.forward * 3;
            var cave = Crab.GetComponentInChildren<BoxCollider>();
            for (int i = 0; i < 10 && Vector3.Distance(point, goal) > .05f; i++)
            {
                var target = Step(point, goal);
                Assert.That(cave.Raycast(new Ray(point + Vector3.up * .25f, target - point), out _,
                    Vector3.Distance(target, point)), Is.False, "Cannot cut through the den");
                point = target;
            }
            Assert.That(Vector3.Distance(point, goal), Is.LessThan(.05f));
            yield return Until(() => CrabState == "Roam", "Starts exploring without a shell or player");
            yield return Until(() => Vector3.Distance(CrabAt, start) > .8f, "Leaves the den");
            Assert.That(Physics.Raycast(CrabAt + Vector3.up, Vector3.down, out var sand, 1.1f));
            Assert.That(sand.point.y, Is.EqualTo(start.y).Within(.055f));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator SaltBayWatchesCalmPlayerAndFleesWhenCrowded()
        {
            var start = CrabAt;
            PlacePlayer(start + new Vector3(0, 1.04f, -2.05f), Vector3.forward);
            yield return Until(() => CrabState == "Watch", "Watches from a distance");
            PlacePlayer(start + new Vector3(0, 1.04f, -.8f), Vector3.forward);
            yield return Until(() => CrabState == "Flee", "Backs away from nearby feet");
            yield return Until(() => CrabState != "Flee", "Stops after one escape");
            Assert.That(Vector3.Distance(CrabAt, start), Is.GreaterThan(1.3f));
            Assert.That(Vector3.Distance(CrabAt, _player.transform.position), Is.GreaterThan(1.75f));
        }

        [UnityTest]
        public IEnumerator SaltBayComesToInspectAHeldShellWithoutTakingIt()
        {
            yield return PickSnack();
            yield return PressEggKey(Key.Q);
            var shell = Orchard().Single(o => Field<bool>(o.GetComponent("SaltNut"), "IsShell"));
            var start = CrabAt;
            PlacePlayer(start + new Vector3(-2.8f, 1.04f, -.6f), Vector3.right);
            yield return Until(() => CrabState == "Beg", "Notices shell in hands");
            yield return Until(() => Vector3.Distance(start, CrabAt) > .7f, "Approaches the shell");
            Assert.That(Field<ulong>(shell.GetComponent("NetworkGrabbable"), "HolderClientId"),
                Is.EqualTo(_network.LocalClientId));
            CheckQuiet();
            Grab();
            yield return Until(() => CrabState != "Beg", "Stops following the now empty hands");
            Assert.That(shell.GetComponent<Collider>().enabled);
        }

        [UnityTest, Category("ActiveMutations")]
        public IEnumerator SaltBayMutationAndActionsDoNotInterruptTheCrab()
        {
            PlacePlayer(CrabAt + new Vector3(0, 1.04f, -1.35f), Vector3.forward);
            yield return Until(() => CrabState == "Watch", "Watching a visitor");
            var at = CrabAt;
            GiveAction(MutationAction.SpringTail);
            GiveAction(MutationAction.Sneeze);
            Assert.That(CrabState, Is.EqualTo("Watch"));
            FireAction(MutationAction.SpringTail);
            FireAction(MutationAction.Sneeze);
            Assert.That(CrabState, Is.EqualTo("Watch"));
            Assert.That(Vector3.Distance(CrabAt, at), Is.LessThan(.01f));
        }

        IEnumerator CatchCollector()
        {
            PlacePlayer(CrabAt + new Vector3(0, 1.04f, -1.21f), Vector3.forward);
            yield return PushTicks(8);
            Grab();
            yield return Until(() => CrabState == "Held", "E at arm's length catches the collector");
            Assert.That(Field<ulong>(Crab.transform.Find("Crab grip").GetComponent("NetworkGrabbable"),
                "HolderClientId"), Is.EqualTo(_network.LocalClientId));
        }

        [UnityTest]
        public IEnumerator SaltBayCarryCollectorToNestAndRelease()
        {
            var den = CrabAt;
            yield return CatchCollector();
            PlacePlayer(new Vector3(-2, 1.08f, -3.8f), Vector3.right);
            yield return PushTicks(32);
            Assert.That(Vector3.Distance(CrabAt, _player.transform.position), Is.LessThan(1.7f));
            Grab();
            yield return Until(() => CrabState != "Held" && CrabState != "Flight", "Landed at the nest");
            var drop = CrabAt;
            Assert.That(Crab.GetType().GetField("_shore", NonPublic).GetValue(Crab),
                Is.Not.SameAs(Crab.GetType().GetField("_beach", NonPublic).GetValue(Crab)));
            Assert.That(Vector3.Distance(drop, _player.transform.position), Is.LessThan(2.5f));
            yield return Until(() => CrabState == "Watch" || CrabState == "Flee" || CrabState == "Roam",
                "Resumes life where it landed");
            Assert.That(Vector3.Distance(CrabAt, den), Is.GreaterThan(10f));
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart", NonPublic).Invoke(run, null);
            yield return PushTicks(3);
            Assert.That(Vector3.Distance(CrabAt, den), Is.LessThan(.05f));
        }

        [UnityTest]
        public IEnumerator SaltBayThrowCollectorAndRecoverFromSea()
        {
            var den = CrabAt;
            yield return CatchCollector();
            PlacePlayer(new Vector3(17.3f, 1.55f, 3f), Vector3.back);
            yield return PushTicks(12);
            Grab(true);
            Assert.That(CrabState, Is.EqualTo("Flight"));
            var body = Crab.transform.Find("Crab grip").GetComponent<Rigidbody>();
            yield return new WaitForFixedUpdate();
            Assert.That(body.linearVelocity.z, Is.LessThan(-3f));
            body.position = Vector3.down * 8f;
            yield return Until(() => CrabState == "Home", "Crab returns to the den");
            yield return PushTicks(3);
            Assert.That(Vector3.Distance(CrabAt, den), Is.LessThan(.05f));
            Assert.That(body.isKinematic);
            Assert.That(body.GetComponent<Collider>().enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator SaltBayInterruptedGripFreesCollector()
        {
            yield return CatchCollector();
            var grab = (Behaviour)_player.GetComponent("PlayerGrab");
            grab.enabled = false;
            yield return Until(() => CrabState != "Held" && CrabState != "Flight", "Lands on interruption");
            Assert.That(Field<ulong>(Crab.transform.Find("Crab grip").GetComponent("NetworkGrabbable"),
                "HolderClientId"), Is.EqualTo(ulong.MaxValue));
            grab.enabled = true;
        }

        [UnityTest]
        public IEnumerator SaltBayFeedCollectorKeepsShellAndPlayerHunger()
        {
            yield return PickSnack();
            var snack = Orchard().Single(o => o.GetComponent<Rigidbody>().isKinematic);
            var vitals = _player.GetComponent("CreatureVitals");
            vitals.GetType().GetMethod("AdjustSatiety").Invoke(vitals, new object[] { -75f });
            float hunger = Value(vitals, "Satiety");
            PlacePlayer(CrabAt + new Vector3(0, 1.04f, -1.46f), Vector3.forward);
            yield return PushTicks(8);
            Grab();
            Assert.That(CrabState, Is.EqualTo("Eat"));
            Assert.That(Field<bool>(Crab, "Calm"));
            Assert.That(Value(vitals, "Satiety"), Is.EqualTo(hunger));
            Assert.That(Field<bool>(snack.GetComponent("SaltNut"), "IsShell"));
            Assert.That(snack.GetComponent<Rigidbody>().isKinematic);
            yield return PressEggKey(Key.Q);
            Assert.That(Value(vitals, "Satiety"), Is.EqualTo(hunger));
            Grab();
            Assert.That(snack.GetComponent<Rigidbody>().isKinematic, Is.False);
            yield return Until(() => CrabState != "Eat", "Finished chewing");
            PlacePlayer(CrabAt + new Vector3(-.84f, 1.04f, 0), Vector3.right);
            yield return PushTicks(18);
            Assert.That(CrabState, Is.Not.EqualTo("Flee"));
            Grab();
            Assert.That(CrabState, Is.EqualTo("Held"));
        }
    }
}
#endif
