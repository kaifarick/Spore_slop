#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SporeSlop.Tests.PlayMode
{
    public class RagdollCarrySizeTests
    {
        GameObject _root;
        GameObject _prefab;

        [SetUp]
        public void SetUp()
        {
            _prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            _root = new GameObject("Carry geometry test");
            _root.transform.position = Vector3.right * 100f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [TestCase(0.75f, 1f)]
        [TestCase(1.5f, 1f)]
        [TestCase(1f, 1.4f)]
        public void PelvisAndHandContactsFollowBodyDimensions(float scale, float breadth)
        {
            var baseline = Measure(1f, 1f);
            var changed = Measure(scale, breadth);
            Assert.That(changed.size.x, Is.EqualTo(baseline.size.x * scale * breadth).Within(0.001f));
            Assert.That(changed.size.y, Is.EqualTo(baseline.size.y * scale).Within(0.001f));
            Assert.That(changed.size.z, Is.EqualTo(baseline.size.z * scale * breadth).Within(0.001f));
            Assert.That(changed.backDepth, Is.EqualTo(baseline.backDepth * scale * breadth).Within(0.001f));
        }

        (Vector3 size, float backDepth) Measure(float scale, float breadth)
        {
            var mount = new GameObject("Body preset");
            mount.SetActive(false);
            mount.transform.SetParent(_root.transform, false);
            mount.transform.localScale = Vector3.one * scale;
            var actor = Object.Instantiate(_prefab, mount.transform, false);
            var animator = actor.GetComponentInChildren<Animator>(true);
            Transform Bone(HumanBodyBones id) => animator.GetBoneTransform(id);
            void SetBreadth(HumanBodyBones left, HumanBodyBones right)
            {
                var l = Bone(left);
                var r = Bone(right);
                Vector3 extra = (r.position - l.position) * ((breadth - 1f) * 0.5f);
                l.position -= extra;
                r.position += extra;
            }
            SetBreadth(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg);
            SetBreadth(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm);
            mount.SetActive(true);

            var ragdoll = actor.GetComponent("PlayerRagdoll");
            ragdoll.GetType().GetMethod("EnterRagdoll").Invoke(ragdoll, new object[] { null });
            var hips = Bone(HumanBodyBones.Hips);
            var box = hips.GetComponent<BoxCollider>();
            var grip = hips.GetComponent("Grabbable");
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var carry = grip.GetType().GetProperty("WaistCarry", flags).GetValue(grip);
            Vector3 Hand(string name) => (Vector3)carry.GetType().GetProperty(name, flags).GetValue(carry);

            Physics.SyncTransforms();
            Vector3 dorsal = -animator.transform.forward;
            Vector3 centre = hips.TransformPoint(box.center);
            Assert.That(box.Raycast(new Ray(centre + dorsal * 2f, -dorsal), out var hit, 3f), Is.True);
            Assert.That(Vector3.Distance(Hand("WaistHandPosition"), hit.point), Is.LessThan(0.001f),
                "The waist hand belongs on the dorsal surface of this pelvis.");
            Vector3 blades = Vector3.Lerp(Bone(HumanBodyBones.Chest).position, Bone(HumanBodyBones.Neck).position, 0.8f);
            Vector3 backOffset = Hand("BackHandPosition") - blades;
            Assert.That(Vector3.Angle(backOffset, dorsal), Is.LessThan(0.2f));
            return (Vector3.Scale(box.size, hips.lossyScale), backOffset.magnitude);
        }
    }
}
#endif
