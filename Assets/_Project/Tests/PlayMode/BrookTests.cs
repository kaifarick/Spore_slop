#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using System.Linq;

namespace SporeSlop.Tests.PlayMode
{
    public partial class NetworkPlayerSceneTests
    {
        static void SetInBrook(Rigidbody body, Vector3 position)
        {
            body.position = position;
            body.rotation = Quaternion.identity;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.WakeUp();
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator BrookCameraShowsEitherTurnOverTheLocalHead()
        {
            using var axes = new UnityEditor.SerializedObject(ScriptedCamera());
            var cam = Camera.main;
            var cone = Cones()[0].GetComponent<Rigidbody>();
            var head = _player.GetComponentsInChildren<Transform>().First(t => t.name == "mixamorig:HeadTop_End");
            var stone = Boulder;
            for (int i=0; i<2; i++)
            {
                // In the water the player drifts behind the left-bound cone.
                // From the dry bar the opposite (right) turn crosses the head.
                bool bar = i == 1;
                float yaw = bar ? 180f : 0f;
                SetPan(axes,yaw);
                axes.FindProperty("TiltAxis.Value").floatValue = 21f;
                axes.ApplyModifiedPropertiesWithoutUndo();
                SetInBrook(stone, bar ? new Vector3(-.33f,.443f,17.65f) : new Vector3(-3.23f,-.11f,17.65f));
                PlacePlayer(bar ? new Vector3(-5.34f,1.08f,18.45f) : new Vector3(-4.8f,.59f,10.3f),
                    bar ? Vector3.back : Vector3.forward);
                yield return PushTicks(45);
                SetInBrook(cone,new Vector3(-4.8f,.26f,11.38f));
                yield return Until(() => cone.position.z > 14.2f,"Reach the bend");
                int samples = 0;
                while (cone.position.z < 15.65f && samples < 500)
                {
                    yield return null;
                    var item = cam.WorldToViewportPoint(cone.transform.position);
                    var crown = cam.WorldToViewportPoint(head.position);
                    Assert.That(item.z, Is.Positive);
                    Assert.That(item.x, Is.InRange(.04f,.96f));
                    Assert.That(item.y, Is.LessThan(.87f));
                    Assert.That(item.y-crown.y, Is.GreaterThan(.025f), $"Hidden turn, bar={bar}, z={cone.position.z:F2}");
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(yaw,cam.transform.eulerAngles.y)), Is.LessThan(.15f));
                    samples++;
                }
                Assert.That(samples, Is.Positive);
                Assert.That(cone.position.z, Is.GreaterThanOrEqualTo(15.65f));
            }
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BrookCameraLeavesManualPanAndRestoresDryView()
        {
            using var axes = new UnityEditor.SerializedObject(ScriptedCamera());
            var cam = Camera.main;
            PlacePlayer(new Vector3(-5.34f,1.08f,18.45f),Vector3.forward);
            SetPan(axes,0f);
            axes.FindProperty("TiltAxis.Value").floatValue = 21f;
            axes.ApplyModifiedPropertiesWithoutUndo();
            yield return new WaitForSeconds(.85f);
            float pitch = cam.transform.eulerAngles.x;
            Assert.That(pitch, Is.GreaterThan(25f));
            foreach (float yaw in new[] {90f,180f,270f,0f})
            {
                SetPan(axes,Mathf.DeltaAngle(0f,yaw));
                yield return new WaitForSeconds(.25f);
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(yaw,cam.transform.eulerAngles.y)), Is.LessThan(.15f));
                Assert.That(cam.transform.eulerAngles.x, Is.EqualTo(pitch).Within(.8f));
            }
            PlacePlayer(new Vector3(-4.8f,1.08f,4.7f),Vector3.forward);
            yield return new WaitForSeconds(.4f);
            Assert.That(cam.transform.eulerAngles.x, Is.EqualTo(21f).Within(.4f));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BrookWadeDriftJumpAndWalkBackToSand()
        {
            var move = _player.GetComponent("PlayerMovement");
            PlacePlayer(new Vector3(-4.83f,1.20f,7.85f), Vector3.forward);
            Drive(move,Vector2.up);
            yield return Until(() => Position().y>10.9f,"Walk down the clay ramp");
            Drive(move,Vector2.zero);
            yield return PushTicks(21);
            float start = Position().y;
            yield return PushTicks(42);
            float drift = Position().y-start;
            Debug.Log($"[Brook] idle {drift:F2} m from z={start:F2} in .84s, now {_player.transform.position:F2}");
            Assert.That(drift,Is.InRange(.48f,1.18f));
            Drive(move,Vector2.down);
            yield return Until(() => Position().y<start,"Can walk upstream");
            move.GetType().GetMethod("TryJump").Invoke(move,null);
            yield return Until(() => !Field<bool>(move,"IsGrounded"),"Leave the water");
            yield return Until(() => Position().y<8.1f,"Walk back out without a step barrier");
            var slip = move.GetType().GetProperty("FootSlip", NonPublic);
            yield return Until(() => Field<bool>(move, "IsGrounded") && (float)slip.GetValue(move) > .35f,
                "Land on the wet approach");
            var coast = Position();
            Drive(move,Vector2.zero);
            yield return PushTicks(45);
            Assert.That(coast.y - Position().y, Is.InRange(.50f, 1.65f), "Coast uphill on clay");
            Assert.That(Field<float>(move,"HorizontalSpeed"),Is.LessThan(.06f));

            Drive(move,Vector2.right);
            yield return Until(() => Position().x > -2.94f, "Walk off the clay onto dry sand");
            Assert.That((float)slip.GetValue(move), Is.Zero);
            float dry = Position().x;
            Drive(move,Vector2.zero);
            yield return PushTicks(30);
            Assert.That(Position().x - dry, Is.InRange(.15f,.48f), "Brake on dry sand");
            Assert.That(Field<float>(move,"HorizontalSpeed"),Is.LessThan(.06f));
            Assert.That(_player.transform.position.y,Is.InRange(.95f,1.15f));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BrookBoulderDivertsSameConeAndRestartClearsObstruction()
        {
            var stream = GameObject.Find("Island shore").GetComponent("IslandBrook");
            var cone = Cones()[0].GetComponent<Rigidbody>();
            var stone = Boulder;
            var inlet = new Vector3(-4.8f,.26f,11.38f);
            float split = Value(stream,"Split");
            Assert.That(split,Is.GreaterThan(0));
            SetInBrook(cone,inlet);
            yield return PushTicks(146);
            Debug.Log($"[Brook] natural {cone.position:F2} v={cone.linearVelocity:F2}");
            Assert.That(cone.position.z,Is.GreaterThan(15.65f));
            Assert.That(cone.position.x,Is.GreaterThan(-4.24f));
            Assert.That(cone.GetComponent<Collider>().bounds.max.y,Is.GreaterThan(-.52f));
            var seat = new Vector3(-3.23f,-.11f,17.65f);
            SetInBrook(stone,seat);
            SetInBrook(cone,inlet);
            yield return PushTicks(146);
            Debug.Log($"[Brook] diverted {cone.position:F2}, stone {stone.position:F2} split={Value(stream,"Split"):F2}");
            Assert.That(Value(stream,"Split"),Is.LessThan(-.5f));
            Assert.That(cone.position.x,Is.LessThan(-6.3f));
            Assert.That(cone.position.z,Is.GreaterThan(15.65f));
            yield return PushTicks(172);
            Debug.Log($"[Brook] shoal {cone.position:F2} v={cone.linearVelocity:F2}, stone {stone.position:F2}");
            Assert.That(cone.position.z,Is.InRange(20.3f,23.8f));
            Assert.That(cone.position.y,Is.GreaterThan(-1f));
            Assert.That(Vector3.Distance(stone.position,seat),Is.LessThan(.67f),"The stone stays on the bed");
            var run = Nest().GetComponent("NetworkForage");
            run.GetType().GetMethod("Restart",NonPublic).Invoke(run,null);
            yield return PushTicks(10);
            Assert.That(Value(stream,"Split"),Is.EqualTo(split).Within(.01f));
            Assert.That(cone.position.z,Is.LessThan(8f));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BrookPairCanBeachStoneAndOneCanRollItBack()
        {
            var stream = GameObject.Find("Island shore").GetComponent("IslandBrook");
            var cone = Cones()[0].GetComponent<Rigidbody>();
            var inlet = new Vector3(-4.8f,.26f,11.38f);
            var stone = Boulder;
            var peer = Object.Instantiate(_network.NetworkConfig.PlayerPrefab)
                .GetComponent<Unity.Netcode.NetworkObject>();
            peer.Spawn();
            yield return null;
            var one = _player.GetComponent("PlayerMovement");
            var two = peer.GetComponent("PlayerMovement");
            PlacePlayer(new Vector3(-5.34f,.9f,17.2f),Vector3.right);
            two.GetType().GetMethod("ResetState").Invoke(two, new object[]
                { new Vector3(-5.34f,1.05f,18.1f), Quaternion.LookRotation(Vector3.right), true, null });
            SetInBrook(stone,new Vector3(-3.23f,-.11f,17.65f));
            yield return PushTicks(230);
            Assert.That(Value(stream,"Split"),Is.LessThan(-.6f));

            Drive(one,Vector2.right);
            Drive(two,Vector2.right);
            yield return Until(() => Pushing(one) && Pushing(two),"Both reach the wet side");
            yield return Until(() => stone.position.x > -1f,"Roll over the sand lip");
            Drive(one,Vector2.zero);
            Drive(two,Vector2.zero);
            yield return PushTicks(60);
            peer.Despawn();
            SetInBrook(cone,inlet);
            yield return PushTicks(155);
            Assert.That(cone.position.x,Is.GreaterThan(-4.25f),"Open right arm");
            Assert.That(cone.position.z,Is.GreaterThan(16f));
            Assert.That(stone.position.x,Is.InRange(-.95f,.25f),"No pusher holding it in place");
            Assert.That(stone.position.y,Is.GreaterThan(.33f));
            Assert.That(stone.position.z,Is.InRange(16.7f,18.5f));
            Assert.That(Value(stream,"Split"),Is.GreaterThan(.35f));
            Assert.That(stone.isKinematic,Is.False);

            // Walk around the upstream side. A parking spot against a wall
            // would change the split but leave no room to push it back.
            foreach (var target in new[] { new Vector2(-1.75f,15.78f), new Vector2(1.13f,15.78f),
                                           new Vector2(1.1f,17.62f), new Vector2(-2f,17.65f) })
            {
                for (int i=0; i<130 && Vector2.Distance(Position(),target)>.37f; i++)
                {
                    Drive(one,(target-Position()).normalized);
                    yield return new WaitForFixedUpdate();
                }
                Assert.That(Vector2.Distance(Position(),target), Is.LessThan(.4f), $"Walk to {target}");
            }
            Assert.That(stone.position.x,Is.LessThan(-1.53f),"One player can roll it downhill");
            Drive(one,Vector2.zero);
            yield return PushTicks(130);
            SetInBrook(cone,inlet);
            yield return PushTicks(155);
            Assert.That(Value(stream,"Split"),Is.LessThan(-.6f));
            Assert.That(cone.position.x,Is.LessThan(-6.3f),"Diverted again");
            Assert.That(cone.position.z,Is.GreaterThan(16f));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BrookCatchFloatingFruitCarryAndRelease()
        {
            var body = Seed().GetComponent<Rigidbody>();
            PlacePlayer(new Vector3(-4.82f,.62f,10.94f),Vector3.forward);
            SetInBrook(body,new Vector3(-4.78f,.03f,11.69f));
            yield return PushTicks(13);
            Assert.That(body.linearVelocity.z,Is.GreaterThan(.5f));
            Debug.Log($"[Brook] reach {_player.transform.position:F2} fruit {body.position:F2}, v={body.linearVelocity:F2}");
            Grab();
            Assert.That(body.isKinematic,"Grab a moving fruit");
            yield return PushTicks(43);
            Assert.That(body.isKinematic);
            Assert.That(Vector3.Distance(body.position,_player.transform.position),Is.LessThan(1.7f));
            Grab();
            Assert.That(body.isKinematic,Is.False);
            float z = body.position.z;
            yield return PushTicks(51);
            Debug.Log($"[Brook] fruit released at z={z:F2} now {body.position:F2}");
            Assert.That(body.position.z-z,Is.GreaterThan(1.22f));
            Assert.That(body.useGravity);
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BrookRollStoneIntoWaterFromTheClearing()
        {
            var move = _player.GetComponent("PlayerMovement");
            var body = Boulder;
            SetInBrook(body,new Vector3(-4.87f,1.04f,7.8f));
            PlacePlayer(new Vector3(-4.87f,1.36f,6.42f),Vector3.forward);
            Drive(move,Vector2.up);
            yield return Until(() => Pushing(move),"Contact on the wet descent");
            yield return Until(() => body.position.z>11.2f,"Roll over the lip");
            Drive(move,Vector2.zero);
            yield return PushTicks(66);
            Debug.Log($"[Brook] pushed stone {body.position:F2}, player {_player.transform.position:F2}");
            Assert.That(body.position.y,Is.LessThan(.59f));
            Assert.That(body.position.y,Is.GreaterThan(-.32f));
            Assert.That(body.isKinematic,Is.False);
            Drive(move,Vector2.up);
            yield return Until(() => body.position.z>16f,"Reach a pocket by pushing along the stream");
            Drive(move,Vector2.zero);
            yield return PushTicks(83);
            var stream = GameObject.Find("Island shore").GetComponent("IslandBrook");
            Debug.Log($"[Brook] from the lip {body.position:F2}, split {Value(stream,"Split"):F2}");
            Assert.That(Value(stream,"Split"),Is.LessThan(-.3f));
            CheckQuiet();
        }

        [UnityTest]
        public IEnumerator BrookNutAndSameShellFloatAfterEating()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return WaitForHazel();
            var nut = Orchard().First();
            var body = nut.GetComponent<Rigidbody>();
            var inlet = new Vector3(-4.8f,.15f,11.1f);
            SetInBrook(body,inlet);
            yield return PushTicks(70);
            Assert.That(body.position.z,Is.GreaterThan(12.5f));
            Assert.That(body.GetComponent<Collider>().bounds.max.y,Is.GreaterThan(-.26f));
            // Face upstream, so the nut enters reach between physics steps.
            PlacePlayer(body.position + new Vector3(0,.49f,.93f),Vector3.back);
            var interaction = _player.GetComponent("PlayerInteraction");
            yield return Until(() => Field<Transform>(interaction,"CurrentTarget")==nut.transform &&
                _player.transform.position.z-body.position.z<.65f, "Nut within paw reach");
            yield return PressEggKey(Key.E);
            Assert.That(body.isKinematic,$"Catch from {_player.transform.position:F2} at {body.position:F2}");
            yield return PushTicks(10);
            yield return PressEggKey(Key.Q);
            Assert.That(Field<bool>(nut.GetComponent("SaltNut"),"IsShell"));
            yield return PressEggKey(Key.E);
            Assert.That(body.isKinematic,Is.False);
            SetInBrook(body,inlet);
            yield return PushTicks(70);
            Debug.Log($"[Brook] shell {body.position:F2}, v={body.linearVelocity:F2}");
            Assert.That(body.position.z,Is.GreaterThan(12.5f));
            Assert.That(body.GetComponent<Collider>().bounds.max.y,Is.GreaterThan(-.26f));
            CheckQuiet();
        }
    }
}
#endif
